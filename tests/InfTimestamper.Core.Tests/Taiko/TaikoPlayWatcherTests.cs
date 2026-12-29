using InfTimestamper.Core.Games;
using InfTimestamper.Core.Taiko;
using InfTimestamper.Core.Tests.TestHelpers;

namespace InfTimestamper.Core.Tests.Taiko;

public class TaikoPlayWatcherTests
{
    private static TaikoResultJson MakeResult(string? time = null, int score = 676500) => new()
    {
        Time = time,
        Music = new TaikoMusicJson { Title = "激運！七福ハッピークルー", Star = 7 },
        Course = 2,
        Play = new TaikoPlayJson { Course = 2, Score = score, Good = 277, Ok = 186, Bad = 63, Crown = 2 },
    };

    [Fact]
    public void EnterPlaying_FiresPlayStartedWithEmptyFields()
    {
        var watcher = new TaikoPlayWatcher();
        PlayStartedEventArgs? started = null;
        watcher.PlayStarted += (_, e) => started = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();

        Assert.NotNull(started);
        // 曲情報は result.json が来るまで判らない
        Assert.Empty(started!.Fields);
    }

    [Fact]
    public void SameState_RepeatedNotifications_AreNoOp()
    {
        // 読み込み中は state.txt が書き換えられない（直前の状態を保つ）ので、同じ値の通知は何もしない
        var watcher = new TaikoPlayWatcher();
        var startedCount = 0;
        watcher.PlayStarted += (_, _) => startedCount++;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.SetState(TaikoPlayWatcher.StatePlaying);
        harness.SetState(TaikoPlayWatcher.StatePlaying);

        Assert.Equal(1, startedCount);
    }

    [Fact]
    public void NonPlayingTransitions_DoNotFirePlayStarted()
    {
        var watcher = new TaikoPlayWatcher();
        var startedCount = 0;
        watcher.PlayStarted += (_, _) => startedCount++;

        using var harness = new TaikoTestHarness(watcher);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.SetState(TaikoPlayWatcher.StatePlayEnded);
        harness.SetState(TaikoPlayWatcher.StateIdle);

        Assert.Equal(0, startedCount);
    }

    [Fact]
    public void ResultBeforePlayEnded_IsAccepted()
    {
        // Donderfolio の通常の順序：result.json は「プレイ中」のうちに書かれ、約 5 秒後に「プレイ終了」になる
        var watcher = new TaikoPlayWatcher();
        var results = new List<PlayResultEventArgs>();
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.WriteResult(MakeResult(time: Now()));

        Assert.Single(results);
        Assert.Equal("激運！七福ハッピークルー", results[0].Fields["title"]);
        Assert.Equal("676500", results[0].Fields["score"]);
        Assert.Equal("クリア", results[0].Fields["crown"]);
        Assert.Equal("63", results[0].Fields["bad"]);

        // そのあと「プレイ終了」になっても二重には発火しない
        harness.LeavePlay();
        harness.WriteResult(MakeResult(time: Now()));
        Assert.Single(results);
    }

    [Fact]
    public void ResultAfterPlayEnded_IsAccepted()
    {
        // 「プレイ中」を離れてもリザルト待ちは解除しない（後から来ても採用する）
        var watcher = new TaikoPlayWatcher();
        PlayResultEventArgs? result = null;
        watcher.PlayResultDetected += (_, e) => result = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.LeavePlay();
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.WriteResult(MakeResult(time: Now()));

        Assert.NotNull(result);
        Assert.Equal("676500", result!.Fields["score"]);
    }

    [Fact]
    public void ResultWithPlayNull_FiresWithSongInfoOnly()
    {
        // Donderfolio がこのプレイの成績を取得できなかった（play: null）ときも、曲・難易度だけで記録する
        var watcher = new TaikoPlayWatcher();
        PlayResultEventArgs? result = null;
        watcher.PlayResultDetected += (_, e) => result = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.WriteRawResult($$"""
            {
              "time": "{{Now()}}",
              "music": {"uid": 28, "id": "7fuku", "title": "激運！七福ハッピークルー", "star": 7},
              "course": 2,
              "course_name": "むずかしい",
              "play": null,
              "score": 927480,
              "crown": null,
              "best_after": {"score": 927480, "crown": 2, "bad": 2}
            }
            """);

        Assert.NotNull(result);
        Assert.Equal("激運！七福ハッピークルー", result!.Fields["title"]);
        Assert.Equal("むずかしい", result.Fields["diff_l"]);
        Assert.False(result.Fields.ContainsKey("score"));
        Assert.False(result.Fields.ContainsKey("crown"));
        Assert.False(result.Fields.ContainsKey("bad"));
    }

    [Fact]
    public void StaleResultJson_FromPreviousPlay_IsIgnored()
    {
        var watcher = new TaikoPlayWatcher();
        PlayResultEventArgs? result = null;
        watcher.PlayResultDetected += (_, e) => result = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.WriteResult(MakeResult(time: Now(TimeSpan.FromMinutes(-10))));

        Assert.Null(result);
    }

    [Fact]
    public void StaleResult_ThenFreshResult_TakesTheFreshOne()
    {
        // 古いリザルトを棄却してもリザルト待ちは続く
        var watcher = new TaikoPlayWatcher();
        var results = new List<PlayResultEventArgs>();
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.WriteResult(MakeResult(time: Now(TimeSpan.FromMinutes(-10)), score: 11111));
        harness.WriteResult(MakeResult(time: Now(), score: 22222));

        Assert.Single(results);
        Assert.Equal("22222", results[0].Fields["score"]);
    }

    [Fact]
    public void ResultJson_WithoutPlayStart_IsIgnored()
    {
        // 起動直後に残っている result.json を拾わない
        var watcher = new TaikoPlayWatcher();
        PlayResultEventArgs? result = null;
        watcher.PlayResultDetected += (_, e) => result = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.WriteResult(MakeResult(time: Now()));

        Assert.Null(result);
    }

    [Fact]
    public void TwoConsecutivePlays_EachGetTheirOwnResult()
    {
        var watcher = new TaikoPlayWatcher();
        var starts = 0;
        var results = new List<PlayResultEventArgs>();
        watcher.PlayStarted += (_, _) => starts++;
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);

        // 1 曲目：リザルトが「プレイ終了」より先
        harness.EnterPlay();
        harness.WriteResult(MakeResult(time: Now(), score: 11111));
        harness.LeavePlay();

        // 2 曲目：リザルトが「プレイ終了」より後
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.SetState(TaikoPlayWatcher.StatePlaying);
        harness.LeavePlay();
        harness.WriteResult(MakeResult(time: Now(), score: 22222));

        Assert.Equal(2, starts);
        Assert.Equal(2, results.Count);
        Assert.Equal("11111", results[0].Fields["score"]);
        Assert.Equal("22222", results[1].Fields["score"]);
    }

    [Fact]
    public void NewPlayStart_ReplacesUnfinishedAwait()
    {
        // 前のプレイのリザルトが来ないまま次のプレイに入った場合、待ちは新しいプレイで置き換わる。
        // 新しいプレイの開始より前の time を持つリザルト（前のプレイのもの）は採用しない。
        var watcher = new TaikoPlayWatcher();
        var results = new List<PlayResultEventArgs>();
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.LeavePlay();
        harness.SetState(TaikoPlayWatcher.StatePlaying);
        harness.WriteResult(MakeResult(time: Now(TimeSpan.FromMinutes(-3)), score: 11111));

        Assert.Empty(results);

        harness.WriteResult(MakeResult(time: Now(), score: 22222));
        Assert.Single(results);
        Assert.Equal("22222", results[0].Fields["score"]);
    }

    [Fact]
    public void ResultJson_WithoutTime_IsAccepted()
    {
        var watcher = new TaikoPlayWatcher();
        PlayResultEventArgs? result = null;
        watcher.PlayResultDetected += (_, e) => result = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.WriteResult(MakeResult(time: null));

        Assert.NotNull(result);
    }

    [Fact]
    public void BrokenResultJson_IsIgnoredWithoutThrowing()
    {
        var watcher = new TaikoPlayWatcher();
        PlayResultEventArgs? result = null;
        watcher.PlayResultDetected += (_, e) => result = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        harness.WriteRawResult("{ this is not json");

        Assert.Null(result);
    }

    [Fact]
    public void Start_MissingDirectory_Throws()
    {
        var watcher = new TaikoPlayWatcher();
        Assert.Throws<DirectoryNotFoundException>(
            () => watcher.Start(Path.Combine(Path.GetTempPath(), "taiko-missing-" + Guid.NewGuid().ToString("N"))));
        Assert.False(watcher.IsRunning);
    }

    [Fact]
    public async Task StartAndStop_TogglesIsRunning()
    {
        using var dir = new TempDirectory();
        var watcher = new TaikoPlayWatcher();
        await using (watcher)
        {
            watcher.Start(WatchTarget.ForDirectory(dir.Path));
            Assert.True(watcher.IsRunning);

            await watcher.StopAsync();
            Assert.False(watcher.IsRunning);
        }
    }

    private static string Playing(string time, string title = "激運！七福ハッピークルー") => $$"""
        {
          "stamp": "20261207-204604",
          "time": "{{time}}",
          "uid": 28,
          "music": {"uid": 28, "id": "7fuku", "title": "{{title}}", "subtitle": "", "star": 7},
          "course": 3,
          "course_name": "おに"
        }
        """;

    [Fact]
    public void EnterPlaying_WithPlayingJson_FiresPlayStartedWithSongInfo()
    {
        // Donderfolio は state.txt を「プレイ中」にする前に playing.json を書く
        var watcher = new TaikoPlayWatcher();
        PlayStartedEventArgs? started = null;
        watcher.PlayStarted += (_, e) => started = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.PutPlaying(Playing(Now()));
        harness.SetState(TaikoPlayWatcher.StatePlaying);

        Assert.NotNull(started);
        Assert.Equal("激運！七福ハッピークルー", started!.Fields[FieldKeys.Title]);
        Assert.Equal("7", started.Fields[FieldKeys.Level]);
        Assert.Equal("おに", started.Fields[FieldKeys.DiffLong]);
        Assert.False(started.Fields.ContainsKey("score"));
    }

    [Fact]
    public void AbortedPlay_KeepsSongInfoFromPlayingJson()
    {
        // 途中でやめたプレイ（result.json が書かれない）でも、プレイ開始の時点で曲名が付いている
        var watcher = new TaikoPlayWatcher();
        var started = new List<PlayStartedEventArgs>();
        var results = new List<PlayResultEventArgs>();
        watcher.PlayStarted += (_, e) => started.Add(e);
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.PutPlaying(Playing(Now(), "一曲目"));
        harness.SetState(TaikoPlayWatcher.StatePlaying);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);   // 選曲にもどる
        harness.PutPlaying(Playing(Now(), "二曲目"));
        harness.SetState(TaikoPlayWatcher.StatePlaying);

        Assert.Equal(2, started.Count);
        Assert.Equal("一曲目", started[0].Fields["title"]);
        Assert.Equal("二曲目", started[1].Fields["title"]);
        Assert.Empty(results);
    }

    [Fact]
    public void StalePlayingJson_IsIgnoredAtStart()
    {
        // 前回のプレイの playing.json（古い time）は使わない
        var watcher = new TaikoPlayWatcher();
        PlayStartedEventArgs? started = null;
        watcher.PlayStarted += (_, e) => started = e;

        using var harness = new TaikoTestHarness(watcher);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.PutPlaying(Playing(Now(TimeSpan.FromMinutes(-3))));
        harness.SetState(TaikoPlayWatcher.StatePlaying);

        Assert.NotNull(started);
        Assert.Empty(started!.Fields);
    }

    [Fact]
    public void PlayingJsonAfterPlayStarted_IsMergedOnce()
    {
        // まれに playing.json が「プレイ中」より後に書かれたら、リザルトと同じく直近のエントリへマージする
        var watcher = new TaikoPlayWatcher();
        PlayStartedEventArgs? started = null;
        var results = new List<PlayResultEventArgs>();
        watcher.PlayStarted += (_, e) => started = e;
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);
        harness.EnterPlay();
        Assert.Empty(started!.Fields);

        harness.WritePlaying(Playing(Now()));
        harness.WritePlaying(Playing(Now()));

        Assert.Single(results);
        Assert.Equal("激運！七福ハッピークルー", results[0].Fields["title"]);

        // リザルトは別に受け付ける
        harness.WriteResult(MakeResult(time: Now()));
        Assert.Equal(2, results.Count);
        Assert.Equal("676500", results[1].Fields["score"]);
    }

    [Fact]
    public void PlayingJsonOutsidePlay_IsIgnored()
    {
        var watcher = new TaikoPlayWatcher();
        var results = new List<PlayResultEventArgs>();
        watcher.PlayResultDetected += (_, e) => results.Add(e);

        using var harness = new TaikoTestHarness(watcher);
        harness.SetState(TaikoPlayWatcher.StateMusicSelect);
        harness.WritePlaying(Playing(Now()));

        Assert.Empty(results);
    }

    private static string Now(TimeSpan? offset = null)
        => DateTimeOffset.Now.Add(offset ?? TimeSpan.Zero).ToString("yyyy-MM-dd HH:mm:ss");
}
