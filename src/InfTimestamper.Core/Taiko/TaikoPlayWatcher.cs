using System.Text;
using System.Text.Json;
using InfTimestamper.Core.Games;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace InfTimestamper.Core.Taiko;

/// <summary>
/// Donderfolio（太鼓の達人 ドンダフルフェスティバル用の外部ツール）が出力するファイル群を監視し、
/// プレイ開始 / プレイリザルトを検知する。
///
/// <c>state.txt</c> の 4 語は pop'n と同じなので、構造は <c>PopnPlayWatcher</c> と同じ
/// （「プレイ中」突入でプレイ開始を発火してリザルト待ちに入り、<c>result.json</c> 自身の書き換えで
/// <see cref="PlayResultDetected"/> を発火する）。
///
/// **pop'n と順序が逆になる点に注意**：Donderfolio はプレイの終わりを演奏の終わり際に検知するため、
/// <c>result.json</c> は演奏の終わり際（<c>state.txt</c> がまだ「プレイ中」の間）に書かれ、
/// その約 5 秒後に「プレイ終了」になる。そのため「プレイ中」を離れてもリザルト待ちは解除しない
/// （リザルトはそのエッジの前にも後にも来うる）。リザルト待ちを打ち切るのは、リザルトを採用したときと
/// 次の「プレイ中」突入（新しい待ちで置き換える）のときだけ。
/// 読み込み中は <c>state.txt</c> が書き換えられない（直前の状態を保つ）ので、ロードを挟んでも誤検知しない。
///
/// **曲情報はプレイ開始の時点でも取れる。** Donderfolio は演奏の始めに <c>playing.json</c>
/// （遊び始めた曲。難易度は分かる場合だけ。<c>result.json</c> と同じ形で成績だけ無い）を、<c>state.txt</c> が
/// 「プレイ中」になるより先に書く。「プレイ中」突入でこれを読み、<see cref="PlayStarted"/> の Fields に
/// 載せる。途中でやめたプレイ（「曲を最初から」「選曲にもどる」）は <c>result.json</c> が書かれないので、
/// 曲名を残す手段はこれしかない。まれに <c>playing.json</c> が「プレイ中」より後に書かれたときは、
/// その書き換えを <see cref="PlayResultDetected"/> として直近のエントリへマージする。
/// <c>playing.json</c> を書かないツールでは従来どおり Fields は空。
/// 書き出しは <c>.tmp</c> → 置き換えのアトミック方式なので中途半端な内容は読まれない。
/// </summary>
public sealed class TaikoPlayWatcher : IPlayWatcher
{
    public const string StateFileName = "state.txt";
    public const string ResultFileName = "result.json";
    public const string PlayingFileName = "playing.json";

    public const string StateMusicSelect = "選曲画面";
    public const string StatePlaying = "プレイ中";
    public const string StatePlayEnded = "プレイ終了";
    public const string StateIdle = "待機";

    private const int ReadRetries = 3;
    private const int ReadRetryDelayMs = 50;

    /// <summary>
    /// <c>result.json</c> の <c>time</c> がプレイ開始より前なら前回のリザルトとみなして捨てる。
    /// time は秒精度なので、丸めで 1 秒手前に出るぶんだけ猶予を持たせる。
    /// Donderfolio の time はプレイの終わりの検知時刻なので、正常ならプレイ開始より十分後になる。
    /// </summary>
    private static readonly TimeSpan ResultTimeSlack = TimeSpan.FromSeconds(1);

    /// <summary>
    /// <c>playing.json</c> の <c>time</c> がプレイ開始よりこれ以上前なら前回の残りとみなす。
    /// Donderfolio は <c>playing.json</c> を <c>state.txt</c> より先に書くので、正常でも time は
    /// プレイ開始（こちらが「プレイ中」を見た時刻）の少し前になる。秒の切り捨てと監視の遅れのぶんの猶予。
    /// 前回のプレイの <c>playing.json</c> は少なくとも選曲と読み込みのぶん古い。
    /// </summary>
    private static readonly TimeSpan PlayingTimeSlack = TimeSpan.FromSeconds(5);

    private readonly ILogger<TaikoPlayWatcher> _logger;
    private readonly object _gate = new();

    private FileSystemWatcher? _watcher;
    private string _directory = string.Empty;
    private string _lastState = StateIdle;
    private DateTimeOffset? _awaitingResultSince;
    private DateTimeOffset? _playStartedAt;
    private bool _playingApplied;
    private bool _disposed;

    public TaikoPlayWatcher()
        : this(NullLogger<TaikoPlayWatcher>.Instance) { }

    public TaikoPlayWatcher(ILogger<TaikoPlayWatcher> logger)
    {
        _logger = logger ?? NullLogger<TaikoPlayWatcher>.Instance;
    }

    /// <summary>
    /// プレイ開始検知。CapturedAt はエッジ検知時刻。Fields は <c>playing.json</c> から展開した曲・難易度
    /// （読めなければ空。成績はリザルトまで判らない）。
    /// </summary>
    public event EventHandler<PlayStartedEventArgs>? PlayStarted;

    /// <summary>プレイリザルト検知。Fields は result.json から展開した各識別子。</summary>
    public event EventHandler<PlayResultEventArgs>? PlayResultDetected;

    public bool IsRunning
    {
        get { lock (_gate) return _watcher is not null; }
    }

    public void Start(WatchTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        Start(target.Directory ?? string.Empty);
    }

    /// <summary>
    /// 設定で選んだフォルダを指定して監視を開始する。Donderfolio のアプリのフォルダなら中の <c>data</c> を監視する。
    /// </summary>
    public void Start(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Donderfolio の出力ディレクトリが指定されていません。", nameof(directory));

        var resolved = DonderfolioDirectory.Resolve(directory);
        directory = resolved.Path;

        lock (_gate)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(TaikoPlayWatcher));
            if (_watcher is not null)
                throw new InvalidOperationException("既に監視が動作中です。");

            if (!Directory.Exists(directory))
            {
                _logger.LogWarning("Donderfolio の出力ディレクトリが存在しません: {Directory}", directory);
                throw new DirectoryNotFoundException($"Donderfolio の出力ディレクトリが存在しません: {directory}");
            }

            _directory = directory;
            _lastState = StateIdle;
            _awaitingResultSince = null;
            _playStartedAt = null;
            _playingApplied = false;

            var watcher = new FileSystemWatcher(directory)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            };
            watcher.Filters.Add(StateFileName);
            watcher.Filters.Add(ResultFileName);
            watcher.Filters.Add(PlayingFileName);
            watcher.Changed += OnFileChanged;
            watcher.Created += OnFileChanged;
            watcher.Renamed += OnFileRenamed;
            watcher.EnableRaisingEvents = true;
            _watcher = watcher;

            _logger.LogInformation("Donderfolio のファイル監視を開始します: {Directory}", directory);
            if (!resolved.IsRecognized)
                _logger.LogWarning("監視するフォルダに state.txt / result.json がまだありません。Donderfolio の保存先フォルダか確認してください: {Directory}", directory);
        }
    }

    public Task StopAsync()
    {
        lock (_gate)
        {
            if (_watcher is null) return Task.CompletedTask;
            _watcher.EnableRaisingEvents = false;
            _watcher.Changed -= OnFileChanged;
            _watcher.Created -= OnFileChanged;
            _watcher.Renamed -= OnFileRenamed;
            _watcher.Dispose();
            _watcher = null;
            _lastState = StateIdle;
            _awaitingResultSince = null;
            _playStartedAt = null;
            _playingApplied = false;
            _logger.LogInformation("Donderfolio のファイル監視を停止しました。");
        }
        return Task.CompletedTask;
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e) => Dispatch(e.Name);

    // .tmp からの置き換えは、環境によっては Renamed として飛んでくる
    private void OnFileRenamed(object sender, RenamedEventArgs e) => Dispatch(e.Name);

    private void Dispatch(string? name)
    {
        if (string.Equals(name, StateFileName, StringComparison.OrdinalIgnoreCase))
            ProcessState();
        else if (string.Equals(name, ResultFileName, StringComparison.OrdinalIgnoreCase))
            ProcessResult();
        else if (string.Equals(name, PlayingFileName, StringComparison.OrdinalIgnoreCase))
            ProcessPlaying();
    }

    /// <summary>
    /// state.txt を読み、直前状態との差分でプレイ開始を判定する。
    /// 同一状態の連続通知はノーオペ（要件: エントリ操作は状態遷移エッジでのみ行う）。
    /// 「プレイ中」を離れるエッジではリザルト待ちを解除しない（リザルトが先に来ることがあるため）。
    /// </summary>
    internal void ProcessState()
    {
        lock (_gate)
        {
            var state = _lastState;
            try
            {
                var dir = _directory;
                if (string.IsNullOrEmpty(dir)) return;

                state = ReadText(Path.Combine(dir, StateFileName), _lastState);
                if (state == _lastState) return;

                if (state == StatePlaying)
                {
                    // リザルトはこの時点では出ていない。曲・難易度は playing.json から取る（無ければ空）。
                    // 前のプレイのリザルト待ちが残っていても、新しい待ちで置き換える
                    var startedAt = DateTimeOffset.Now;
                    _awaitingResultSince = startedAt;
                    _playStartedAt = startedAt;
                    _playingApplied = false;

                    var fields = ReadPlayingFields(dir, startedAt);
                    _playingApplied = fields is not null;

                    _logger.LogDebug("太鼓: プレイ開始を検知しました（曲情報 {Count} フィールド）。", fields?.Count ?? 0);
                    PlayStarted?.Invoke(this, new PlayStartedEventArgs(
                        startedAt, fields ?? new Dictionary<string, string>()));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Donderfolio の状態ファイル処理に失敗しました。");
            }
            finally
            {
                _lastState = state;
            }
        }
    }

    /// <summary>
    /// result.json の書き換えを検知したときの処理。プレイ開始後に書かれたものだけを採用する。
    /// state.txt がまだ「プレイ中」か、もう「プレイ終了」かは問わない（Donderfolio は先に result.json を書く）。
    /// </summary>
    internal void ProcessResult()
    {
        lock (_gate)
        {
            try
            {
                var dir = _directory;
                if (string.IsNullOrEmpty(dir)) return;

                var awaitingSince = _awaitingResultSince;
                if (awaitingSince is null)
                {
                    // プレイを検知していない状態での書き換え（起動直後の残骸など）は無視する
                    _logger.LogDebug("太鼓: リザルト待ちでないため result.json の変化を無視します。");
                    return;
                }

                var json = ReadResultJson(Path.Combine(dir, ResultFileName));
                if (json is null) return;

                // time が読めた場合はプレイ開始より後のものだけを採用（直前プレイの取り違え防止）。
                // 読めない場合は判定材料が無いので採用する。
                if (TaikoFieldMapper.TryParseTime(json.Time, out var resultTime)
                    && resultTime < awaitingSince.Value - ResultTimeSlack)
                {
                    _logger.LogDebug(
                        "太鼓: プレイ開始 {Started} より前の result.json ({ResultTime}) のため無視します。",
                        awaitingSince.Value, resultTime);
                    return;
                }

                _awaitingResultSince = null;

                var fields = TaikoFieldMapper.Map(json);
                if (json.Play is null)
                {
                    _logger.LogInformation(
                        "太鼓: Donderfolio がこのプレイの成績を取得できなかったリザルトです。スコア・王冠・不可数は空にします。");
                }

                _logger.LogDebug("太鼓: プレイリザルトを検知 ({Count} フィールド)", fields.Count);
                PlayResultDetected?.Invoke(this, new PlayResultEventArgs(DateTimeOffset.Now, fields));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Donderfolio のリザルトファイル処理に失敗しました。");
            }
        }
    }

    /// <summary>
    /// playing.json の書き換えを検知したときの処理。プレイ開始時に読めなかった（「プレイ中」より後に
    /// 書かれた）ときだけ、曲・難易度を直近のエントリへマージする（<see cref="PlayResultDetected"/>）。
    /// </summary>
    internal void ProcessPlaying()
    {
        lock (_gate)
        {
            try
            {
                var dir = _directory;
                if (string.IsNullOrEmpty(dir)) return;
                if (_playingApplied || _lastState != StatePlaying || _playStartedAt is not DateTimeOffset startedAt)
                    return;

                var fields = ReadPlayingFields(dir, startedAt);
                if (fields is null) return;
                _playingApplied = true;

                _logger.LogDebug("太鼓: プレイ開始後に曲情報を検知しました ({Count} フィールド)", fields.Count);
                PlayResultDetected?.Invoke(this, new PlayResultEventArgs(DateTimeOffset.Now, fields));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Donderfolio の演奏開始ファイル処理に失敗しました。");
            }
        }
    }

    /// <summary>
    /// playing.json を読んで曲・難易度のフィールドにする。無い・読めない・前回の残り・曲情報が空なら null。
    /// time が読めないものは採用しない（前回の残りと見分けられないため。result.json と違い、無くても困らない）。
    /// </summary>
    private IReadOnlyDictionary<string, string>? ReadPlayingFields(string dir, DateTimeOffset startedAt)
    {
        var json = ReadResultJson(Path.Combine(dir, PlayingFileName));
        if (json is null) return null;

        if (!TaikoFieldMapper.TryParseTime(json.Time, out var playingTime)
            || playingTime < startedAt - PlayingTimeSlack)
        {
            _logger.LogDebug("太鼓: playing.json ({Time}) はこのプレイのものではないため使いません。", json.Time);
            return null;
        }

        // 成績は playing.json には無い（あっても使わない）
        json.Play = null;
        var fields = TaikoFieldMapper.Map(json);
        return fields.Count > 0 ? fields : null;
    }

    private TaikoResultJson? ReadResultJson(string path)
    {
        for (var attempt = 0; attempt < ReadRetries; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                return JsonSerializer.Deserialize<TaikoResultJson>(stream);
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "{File} の解析に失敗しました: {Path}", Path.GetFileName(path), path);
                return null;
            }
            catch (IOException) when (attempt < ReadRetries - 1)
            {
                Thread.Sleep(ReadRetryDelayMs);
            }
        }
        _logger.LogWarning("{File} の読込に失敗しました（ロック継続）: {Path}", Path.GetFileName(path), path);
        return null;
    }

    private static string ReadText(string path, string defaultValue)
    {
        for (var attempt = 0; attempt < ReadRetries; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream, Encoding.UTF8);
                return reader.ReadToEnd().Trim();
            }
            catch (FileNotFoundException) { return defaultValue; }
            catch (DirectoryNotFoundException) { return defaultValue; }
            catch (IOException) when (attempt < ReadRetries - 1)
            {
                Thread.Sleep(ReadRetryDelayMs);
            }
            catch (UnauthorizedAccessException) when (attempt < ReadRetries - 1)
            {
                Thread.Sleep(ReadRetryDelayMs);
            }
        }
        return defaultValue;
    }

    /// <summary>テスト用: FileSystemWatcher を介さずに監視対象ディレクトリを設定する。</summary>
    internal void ConfigureForTest(string directory)
    {
        _directory = directory;
        _lastState = StateIdle;
        _awaitingResultSince = null;
        _playStartedAt = null;
        _playingApplied = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await StopAsync().ConfigureAwait(false);
    }
}
