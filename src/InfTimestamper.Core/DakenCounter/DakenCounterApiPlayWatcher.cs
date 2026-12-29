using System.Text;
using System.Text.Json;
using InfTimestamper.Core.Games;
using InfTimestamper.Core.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace InfTimestamper.Core.DakenCounter;

/// <summary>
/// 打鍵カウンタ（v3.10.1 以降）の開発者向けローカル API v1
/// （既定 <c>ws://127.0.0.1:8769/api/v1</c>）を購読し、INFINITAS のプレイ開始 / プレイリザルトを検知する。
///
/// データ配信 WebSocket（<see cref="DakenCounterPlayWatcher"/>）と違い、
/// <list type="bullet">
/// <item><description>プレイ画面に入った時点で <c>play</c>（<c>active: true</c>）が届くので、さかのぼらずに開始を記録できる。</description></item>
/// <item><description>プレイごとの <c>play_id</c> が <c>result</c> にも付くので、リザルトの紐づけを推測しなくてよい。</description></item>
/// <item><description>打鍵カウンタ側で API を有効にする必要があり、同じ PC（IPv4 ループバック）からしか繋がらない。</description></item>
/// </list>
///
/// <b><c>play_id</c> の変化をそのままプレイ開始にはしない。</b> 打鍵カウンタは画面判定がプレイ中に一瞬外れて
/// 戻ったとき（<c>play → init → play</c>）や映像が 2 秒以上途切れたときにも新しい <c>play_id</c> を振る。
/// そこで最初の有効な判定数を待ち、直前のプレイの判定数から続いていれば同じプレイとして扱う
/// （<see cref="IsContinuationLocked"/>）。待つのは認識 1 周期ぶん（約 0.1 秒）で、記録する時刻は
/// プレイ画面に入った時刻のまま。
/// </summary>
public sealed class DakenCounterApiPlayWatcher : IPlayWatcher
{
    private const int SupportedVersion = 1;

    /// <summary>1 メッセージは 1KB 程度。</summary>
    private const int MaxMessageBytes = 256 * 1024;

    private static readonly string[] JudgeNames = { "pg", "gr", "gd", "bd", "pr", "cb" };

    /// <summary>判定数が続いているとき、同じプレイの続きとみなす途切れの上限。</summary>
    private static readonly TimeSpan ContinuationWindow = TimeSpan.FromSeconds(30);

    /// <summary>
    /// 1 ノーツも判定されないまま途切れたとき、同じプレイの続きとみなす途切れの上限。
    /// 判定数では見分けられないので短くする（プレイ画面に入った直後の暗転・演出を想定）。
    /// </summary>
    private static readonly TimeSpan NoJudgeContinuationWindow = TimeSpan.FromSeconds(3);

    /// <summary>
    /// 曲情報の無いプレイを、直前のプレイのクイックリトライ（＝同じ譜面）とみなす間隔の上限。
    /// </summary>
    private static readonly TimeSpan QuickRetryWindow = TimeSpan.FromSeconds(10);

    private readonly ILogger<DakenCounterApiPlayWatcher> _logger;
    private readonly object _gate = new();

    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    /// <summary>プレイ開始を発火済みの、最後のプレイ。</summary>
    private Play? _current;

    /// <summary>新しい <c>play_id</c> は届いたが、有効な判定数がまだ無く発火を保留しているプレイ。</summary>
    private Play? _candidate;

    private bool _versionWarned;
    private bool _disposed;

    public DakenCounterApiPlayWatcher()
        : this(NullLogger<DakenCounterApiPlayWatcher>.Instance) { }

    public DakenCounterApiPlayWatcher(ILogger<DakenCounterApiPlayWatcher> logger)
    {
        _logger = logger ?? NullLogger<DakenCounterApiPlayWatcher>.Instance;
    }

    /// <summary>プレイ開始検知。Fields は開始時点の暫定の曲情報（リザルトで上書きされる）。</summary>
    public event EventHandler<PlayStartedEventArgs>? PlayStarted;

    /// <summary>プレイリザルト検知。Fields は保存が確定した <c>result</c> から展開した各識別子。</summary>
    public event EventHandler<PlayResultEventArgs>? PlayResultDetected;

    public bool IsRunning
    {
        get { lock (_gate) return _cts is not null; }
    }

    /// <summary><see cref="WatchTarget.Endpoint"/> は API の接続先（必須。<c>AppSettings.DakenCounterApiEndpoint</c>）。</summary>
    public void Start(WatchTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!WebSocketSubscription.TryParseEndpoint(target.Endpoint, out var endpoint))
            throw new ArgumentException($"打鍵カウンタのローカル API の接続先が不正です: {target.Endpoint}", nameof(target));

        lock (_gate)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DakenCounterApiPlayWatcher));
            if (_cts is not null)
                throw new InvalidOperationException("既に監視が動作中です。");

            ResetState();
            _cts = new CancellationTokenSource();

            var token = _cts.Token;
            // 再接続時のスナップショットは play_id で照合できるので、接続時にすることは無い
            var subscription = new WebSocketSubscription(
                "打鍵カウンタ（ローカル API）", MaxMessageBytes, _logger,
                onConnected: () => { },
                onMessage: message => HandleMessage(message, DateTimeOffset.Now));
            _loopTask = Task.Run(() => subscription.RunAsync(endpoint, token), token);

            _logger.LogInformation("打鍵カウンタのローカル API への接続を開始します: {Endpoint}", endpoint);
        }
    }

    public async Task StopAsync()
    {
        CancellationTokenSource? cts;
        Task? loopTask;

        lock (_gate)
        {
            if (_cts is null) return;
            cts = _cts;
            loopTask = _loopTask;
            _cts = null;
            _loopTask = null;
            ResetState();
        }

        try { cts.Cancel(); } catch (ObjectDisposedException) { /* ignore */ }

        if (loopTask is not null)
        {
            try { await loopTask.ConfigureAwait(false); }
            catch (OperationCanceledException) { /* 想定内 */ }
            catch (Exception ex) { _logger.LogDebug(ex, "打鍵カウンタ API の受信ループの終了時に例外が発生しました。"); }
        }

        cts.Dispose();
        _logger.LogInformation("打鍵カウンタのローカル API への接続を停止しました。");
    }

    private void ResetState()
    {
        _current = null;
        _candidate = null;
        _versionWarned = false;
    }

    /// <summary>受信した 1 メッセージ（UTF-8 の JSON）を処理する。テストからも直接呼ぶ。</summary>
    internal void HandleMessage(ReadOnlyMemory<byte> utf8Json, DateTimeOffset receivedAt)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(utf8Json);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "打鍵カウンタ API からのメッセージを解析できませんでした。");
            return;
        }

        using (document)
        {
            var root = document.RootElement;
            if (!DakenCounterApiFieldMapper.TryGetObject(root, "data", out var data)) return;

            if (DakenCounterApiFieldMapper.ReadNonNegativeInt(root, "version") != SupportedVersion)
            {
                if (!_versionWarned)
                    _logger.LogWarning("打鍵カウンタ API のバージョンが想定（{Version}）と違うため、メッセージを無視します。", SupportedVersion);
                _versionWarned = true;
                return;
            }

            var playId = DakenCounterApiFieldMapper.ReadText(root, "play_id");
            switch (DakenCounterApiFieldMapper.ReadText(root, "type"))
            {
                case "screen":
                    ProcessScreen(data);
                    break;
                case "play" when playId is not null:
                    ProcessPlay(playId, data, receivedAt);
                    break;
                case "result":
                    ProcessResult(playId, data, receivedAt);
                    break;
            }
        }
    }

    /// <summary>テスト用: 文字列で渡す。</summary>
    internal void HandleMessage(string json, DateTimeOffset receivedAt)
        => HandleMessage(Encoding.UTF8.GetBytes(json), receivedAt);

    /// <summary><c>screen</c>: 選曲へ戻ったら、対応の分からないリザルト（<c>play_id: null</c>）を前のプレイに結び付けない。</summary>
    private void ProcessScreen(JsonElement data)
    {
        if (DakenCounterApiFieldMapper.ReadText(data, "mode") is not ("select" or "option")) return;

        lock (_gate)
        {
            if (_current is not null) _current.ReturnedToSelect = true;
            _candidate = null;
        }
    }

    /// <summary><c>play</c>: 新しいプレイなら、最初の有効な判定数が届いた時点でプレイ開始を発火する。</summary>
    private void ProcessPlay(string playId, JsonElement data, DateTimeOffset receivedAt)
    {
        var active = DakenCounterApiFieldMapper.IsTrue(data, "active");
        var counts = DakenCounterApiFieldMapper.IsTrue(data, "valid") ? ReadCounts(data) : null;

        Play started;
        lock (_gate)
        {
            if (_current is not null && _current.Ids.Contains(playId))
            {
                _current.Update(active, counts, receivedAt);
                return;
            }

            if (_candidate is null || !_candidate.Ids.Contains(playId))
            {
                // 始まりを見ていないプレイの終了通知（接続直後のスナップショットなど）は記録しない
                if (!active) return;
                _candidate = new Play(playId, receivedAt, ResolveSongLocked(data, receivedAt));
            }

            var candidate = _candidate;
            candidate.Update(active, counts, receivedAt);
            if (counts is null) return;

            _candidate = null;
            if (IsContinuationLocked(candidate, counts))
            {
                _logger.LogInformation("打鍵カウンタ API: 判定数が続いているため、直前のプレイの続きとして扱います。");
                _current!.Ids.Add(playId);
                _current.Update(active, counts, receivedAt);
                return;
            }

            _current = started = candidate;
        }

        RaiseStarted(started);
    }

    /// <summary>
    /// 開始時点の曲情報。打鍵カウンタは選曲画面か直前の確定リザルトからしか曲を埋めないので、
    /// リザルトまで行かないクイックリトライが続くと 2 回目以降は null になる。そのときは直前のプレイから引き継ぐ。
    /// </summary>
    private IReadOnlyDictionary<string, string> ResolveSongLocked(JsonElement data, DateTimeOffset startedAt)
    {
        var song = DakenCounterApiFieldMapper.MapSong(data);
        return song.Count == 0
               && _current is { ResultReceived: false, ReturnedToSelect: false }
               && startedAt - _current.LastSeenAt <= QuickRetryWindow
            ? _current.Song
            : song;
    }

    /// <summary><c>result</c>: 保存が確定した成績を、対応するプレイにだけ採る。</summary>
    private void ProcessResult(string? playId, JsonElement data, DateTimeOffset receivedAt)
    {
        if (DakenCounterApiFieldMapper.ReadText(data, "status") != "confirmed") return;

        Play? started = null;
        lock (_gate)
        {
            if (playId is not null && _candidate is not null && _candidate.Ids.Contains(playId))
            {
                // 判定数を一度も読めないままリザルトまで来たプレイ。ここで開始を確定させる
                var candidate = _candidate;
                _candidate = null;
                if (_current is { ResultReceived: false }
                    && candidate.StartedAt - _current.LastSeenAt <= NoJudgeContinuationWindow)
                {
                    _current.Ids.Add(playId); // プレイの終わり際に画面判定が揺れただけ
                }
                else
                {
                    _current = started = candidate;
                }
            }

            if (_current is null || _current.ResultReceived || !IsResultOfCurrentLocked(playId))
            {
                // 再接続時のスナップショット、同じ結果の再表示、保存の再試行で遅れて確定した以前のプレイなど
                _logger.LogDebug("打鍵カウンタ API: 記録中のプレイに対応しないリザルトのため無視します。");
                return;
            }

            _current.ResultReceived = true;
        }

        if (started is not null) RaiseStarted(started);

        var fields = DakenCounterApiFieldMapper.MapResult(data);
        _logger.LogInformation(
            "打鍵カウンタ API: プレイリザルトを記録します（{Title} / {Diff}、EX スコア {ExScore}、{Lamp}）。",
            Describe(fields, FieldKeys.Title), Describe(fields, FieldKeys.DiffShort),
            Describe(fields, FieldKeys.ExScore), Describe(fields, FieldKeys.Lamp));
        PlayResultDetected?.Invoke(this, new PlayResultEventArgs(receivedAt, fields));
    }

    /// <summary>
    /// <c>play_id</c> が一致するか。映像の途切れなどで <c>null</c> のときは、直前のプレイが終わったまま
    /// 選曲へ戻らず、次のプレイも始まっていない場合だけ、そのプレイのリザルトとみなす。
    /// </summary>
    private bool IsResultOfCurrentLocked(string? playId)
        => playId is not null
            ? _current!.Ids.Contains(playId)
            : _candidate is null && _current is { Active: false, ReturnedToSelect: false };

    /// <summary>
    /// <paramref name="next"/> が直前のプレイの続き（画面判定の揺れ・映像の途切れで <c>play_id</c> だけ変わったもの）か。
    /// 判定数は累積値で、新しいプレイでは 0 から始まるので、全て直前の値以上なら続きとみなす。
    /// </summary>
    private bool IsContinuationLocked(Play next, int[] counts)
    {
        if (_current is not { ResultReceived: false, ReturnedToSelect: false, Counts: { } previous }) return false;
        if (!_current.MayBeSameChart(next)) return false;

        var gap = next.StartedAt - _current.LastSeenAt;
        if (previous.Sum() == 0) return gap <= NoJudgeContinuationWindow;
        return gap <= ContinuationWindow && counts.Zip(previous).All(pair => pair.First >= pair.Second);
    }

    private void RaiseStarted(Play play)
    {
        _logger.LogInformation("打鍵カウンタ API: プレイ開始を検知しました（{At:HH:mm:ss}、曲: {Title}）。",
            play.StartedAt, Describe(play.Song, FieldKeys.Title));
        PlayStarted?.Invoke(this, new PlayStartedEventArgs(play.StartedAt, play.Song));
    }

    private static int[]? ReadCounts(JsonElement data)
    {
        if (!DakenCounterApiFieldMapper.TryGetObject(data, "judge", out var judge)) return null;

        var counts = new int[JudgeNames.Length];
        for (var i = 0; i < counts.Length; i++)
        {
            if (DakenCounterApiFieldMapper.ReadNonNegativeInt(judge, JudgeNames[i]) is not int value) return null;
            counts[i] = value;
        }
        return counts;
    }

    private static string Describe(IReadOnlyDictionary<string, string> fields, string key)
        => fields.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value) ? value : "-";

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await StopAsync().ConfigureAwait(false);
    }

    private sealed class Play
    {
        public Play(string id, DateTimeOffset startedAt, IReadOnlyDictionary<string, string> song)
        {
            Ids = new HashSet<string>(StringComparer.Ordinal) { id };
            StartedAt = startedAt;
            LastSeenAt = startedAt;
            Song = song;
        }

        /// <summary>このプレイに振られた <c>play_id</c>。途中で振り直されると増える。</summary>
        public HashSet<string> Ids { get; }
        public DateTimeOffset StartedAt { get; }
        public IReadOnlyDictionary<string, string> Song { get; }

        public DateTimeOffset LastSeenAt { get; private set; }
        public bool Active { get; private set; } = true;

        /// <summary>最後に読めた累積の判定数。</summary>
        public int[]? Counts { get; private set; }

        public bool ResultReceived { get; set; }
        public bool ReturnedToSelect { get; set; }

        public void Update(bool active, int[]? counts, DateTimeOffset at)
        {
            Active = active;
            LastSeenAt = at;
            if (counts is not null) Counts = counts;
        }

        /// <summary>曲情報が両方あって食い違うときだけ false。</summary>
        public bool MayBeSameChart(Play other)
            => new[] { FieldKeys.Title, FieldKeys.DiffShort }.All(key =>
                !Song.TryGetValue(key, out var mine)
                || !other.Song.TryGetValue(key, out var theirs)
                || mine == theirs);
    }
}
