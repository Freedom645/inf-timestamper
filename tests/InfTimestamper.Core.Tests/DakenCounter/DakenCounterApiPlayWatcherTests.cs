using System.Text.Json;
using InfTimestamper.Core.DakenCounter;
using InfTimestamper.Core.Games;
using InfTimestamper.Core.Tests.TestHelpers;

namespace InfTimestamper.Core.Tests.DakenCounter;

/// <summary>打鍵カウンタのローカル API v1 のメッセージを <c>HandleMessage</c> へ直接流して検知ロジックを検証する。</summary>
public class DakenCounterApiPlayWatcherTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 29, 21, 0, 0, TimeSpan.FromHours(9));

    private readonly DakenCounterApiPlayWatcher _watcher = new();
    private readonly List<PlayStartedEventArgs> _started = new();
    private readonly List<PlayResultEventArgs> _results = new();

    public DakenCounterApiPlayWatcherTests()
    {
        _watcher.PlayStarted += (_, e) => _started.Add(e);
        _watcher.PlayResultDetected += (_, e) => _results.Add(e);
    }

    private static DateTimeOffset At(double seconds) => T0.AddSeconds(seconds);

    private static string Music(string title)
        => $$"""{"title":"{{title}}","style":"SP","difficulty":"ANOTHER","level":12,"notes":1000,"source":"select"}""";

    private static string Envelope(string type, string? id, string data, int version = 1)
        => $$"""{"version":{{version}},"type":"{{type}}","session_id":"s","play_id":{{(id is null ? "null" : $"\"{id}\"")}},"sequence":1,"timestamp_ms":1,"data":{{data}}}""";

    private void Play(double at, string id, int? pg, bool active = true, string? title = "Song A", int version = 1)
    {
        var judge = pg is null ? "null" : $$"""{"pg":{{pg}},"gr":0,"gd":0,"bd":0,"pr":0,"cb":0}""";
        _watcher.HandleMessage(Envelope("play", id,
            $$"""{"active":{{(active ? "true" : "false")}},"valid":{{(pg is null ? "false" : "true")}},"music":{{(title is null ? "null" : Music(title))}},"judge":{{judge}}}""",
            version), At(at));
    }

    private void Screen(double at, string mode)
        => _watcher.HandleMessage(Envelope("screen", null, $$"""{"mode":"{{mode}}","capture_ready":true,"layout":null}"""), At(at));

    private void Result(double at, string? id, int score = 1800, string status = "confirmed")
        => _watcher.HandleMessage(Envelope("result", id,
            $$"""{"status":"{{status}}","music":{{Music("Song A")}},"ex_score":{{score}},"bp":5,"lamp":"hard","option":null,"dead":false}"""), At(at));

    [Fact]
    public void PlayStart_FiresOnFirstValidJudgeWithScreenEntryTime()
    {
        Play(10, "p1", null);
        Assert.Empty(_started);

        Play(10.1, "p1", 0);
        Play(12, "p1", 50);

        var started = Assert.Single(_started);
        Assert.Equal(At(10), started.CapturedAt);
        Assert.Equal("Song A", started.Fields[FieldKeys.Title]);
        Assert.Equal("SPA", started.Fields[FieldKeys.DiffShort]);
    }

    [Fact]
    public void ConfirmedResult_IsTakenOnceForMatchingPlay()
    {
        Play(10, "p1", 0);
        Play(100, "p1", 900, active: false);
        Result(103, "p1", status: "pending");
        Assert.Empty(_results);

        Result(104, "p1");
        Result(105, "p1");

        Assert.Equal("1800", Assert.Single(_results).Fields[FieldKeys.ExScore]);
    }

    [Fact]
    public void QuickRetry_IsRecordedAsSeparatePlay()
    {
        Play(10, "p1", 0);
        Play(30, "p1", 200, active: false);
        Play(32, "p2", 0);

        Assert.Equal(new[] { At(10), At(32) }, _started.Select(s => s.CapturedAt));
    }

    [Theory]
    [InlineData(2, false, "Song A")] // 上流は 2 回目以降のクイックリトライで曲を null にする
    [InlineData(2, true, null)]      // 選曲へ戻ったなら同じ曲とは限らない
    [InlineData(20, false, null)]    // 間が空いていればクイックリトライとは言えない
    public void PlayWithoutSong_InheritsPreviousSongOnlyOnQuickRetry(double gap, bool viaSelect, string? expected)
    {
        Play(10, "p1", 0);
        Play(30, "p1", 200, active: false);
        if (viaSelect) Screen(31, "select");
        Play(30 + gap, "p2", 0, title: null);

        Assert.Equal(2, _started.Count);
        Assert.Equal(expected, _started[1].Fields.GetValueOrDefault(FieldKeys.Title));
    }

    [Fact]
    public void ScreenFlickerDuringPlay_IsNotRecordedTwice_AndResultIsStillTaken()
    {
        Play(10, "p1", 0);
        Play(30, "p1", 200, active: false);
        Play(30.2, "p2", null);
        Play(30.3, "p2", 203);
        Play(90, "p2", 900, active: false);
        Result(95, "p2");

        Assert.Single(_started);
        Assert.Single(_results);
    }

    [Theory]
    [InlineData(1, 1)]  // 開始直後の暗転などで一瞬外れた
    [InlineData(10, 2)] // 1 ノーツも叩かずにやり直した
    public void PlayWithoutAnyJudge_IsMergedOnlyWhenGapIsShort(double gap, int expected)
    {
        Play(10, "p1", 0);
        Play(12, "p1", 0, active: false);
        Play(12 + gap, "p2", 0);

        Assert.Equal(expected, _started.Count);
    }

    [Fact]
    public void ShortGapWithDifferentSong_IsSeparatePlay()
    {
        Play(10, "p1", 0);
        Play(12, "p1", 0, active: false);
        Play(13, "p2", 0, title: "Song B");

        Assert.Equal(2, _started.Count);
    }

    [Fact]
    public void MisdetectedPlayScreen_WithoutJudge_IsNotRecorded()
    {
        Play(10, "p1", null);
        Play(10.1, "p1", null, active: false);
        Screen(11, "select");

        Assert.Empty(_started);
    }

    [Fact]
    public void PlayWhoseJudgeWasNeverRead_IsRecordedWhenResultArrives()
    {
        Play(10, "p1", null);
        Play(100, "p1", null, active: false);
        Result(104, "p1");

        Assert.Equal(At(10), Assert.Single(_started).CapturedAt);
        Assert.Single(_results);
    }

    [Fact]
    public void LateResultOfPreviousPlay_IsNotMergedIntoCurrentPlay()
    {
        Play(10, "p1", 0);
        Play(100, "p1", 900, active: false);
        Play(120, "p2", 0);
        Result(121, "p1");

        Assert.Empty(_results);
    }

    [Fact]
    public void ResultWithoutPlayId_IsTakenOnlyRightAfterThePlay()
    {
        Play(10, "p1", 0);
        Result(50, null); // まだプレイ中
        Assert.Empty(_results);

        Play(100, "p1", 900, active: false);
        Result(115, null);
        Assert.Single(_results);
    }

    [Fact]
    public void ResultWithoutPlayId_AfterReturningToSelect_IsIgnored()
    {
        Play(10, "p1", 0);
        Play(30, "p1", 100, active: false);
        Screen(35, "select");
        Result(200, null);

        Assert.Empty(_results);
    }

    [Fact]
    public void SnapshotOfFinishedPlayOnConnect_IsIgnored()
    {
        Play(0, "p1", 900, active: false);
        Result(0, "p1");

        Assert.Empty(_started);
        Assert.Empty(_results);
    }

    [Fact]
    public void Reconnect_DoesNotRecordSamePlayAgain_AndTakesResultConfirmedMeanwhile()
    {
        Play(10, "p1", 0);
        Play(40, "p1", 300);
        Play(100, "p1", 900, active: false);
        Result(100, "p1");

        Assert.Single(_started);
        Assert.Single(_results);
    }

    [Fact]
    public void UnsupportedVersionAndBrokenMessages_AreIgnored()
    {
        Play(10, "p1", 0, version: 2);
        foreach (var json in new[] { "{", "[]", "{}", """{"version":1,"type":"play","play_id":"x","data":null}""" })
            _watcher.HandleMessage(json, At(11));

        Assert.Empty(_started);
    }

    [Theory]
    [InlineData("")]
    [InlineData("http://127.0.0.1:8769/api/v1")]
    public void Start_InvalidEndpoint_Throws(string endpoint)
        => Assert.Throws<ArgumentException>(() => _watcher.Start(WatchTarget.ForEndpoint(endpoint)));

    /// <summary>
    /// 打鍵カウンタ v3.10.1 の <c>DeveloperApiState</c> を実際に動かして作ったメッセージ列（実機の記録ではない）。
    /// 通常 / リザルトからのリトライ / クイックリトライ / プレイ中の判定の揺れ / リザルトが遅く play_id が null、の順。
    /// </summary>
    [Fact]
    public void UpstreamGeneratedSequence_IsRecordedOncePerPlay()
    {
        var log = new List<string>();
        _watcher.PlayStarted += (_, e) => log.Add($"start {e.Fields.GetValueOrDefault(FieldKeys.Title)}");
        _watcher.PlayResultDetected += (_, e) => log.Add(
            $"result {e.Fields[FieldKeys.Title]} {e.Fields[FieldKeys.DiffShort]} {e.Fields[FieldKeys.ExScore]} {e.Fields[FieldKeys.Lamp]} bp={e.Fields.GetValueOrDefault(FieldKeys.MissCount)}");

        foreach (var line in File.ReadLines(TestPaths.RepositoryFile("docs", "sample", "daken-counter", "api-simulated.jsonl")))
        {
            using var doc = JsonDocument.Parse(line);
            _watcher.HandleMessage(
                doc.RootElement.GetProperty("message").GetRawText(), At(doc.RootElement.GetProperty("at").GetDouble()));
        }

        Assert.Equal(new[]
        {
            "start Song A", "result Song A SPA 1800 HARD bp=5",
            "start Song A",
            "start Song A", "result Song A SPA 1000 FAILED bp=",
            "start Song B", "result Song B DBH 1800 HARD bp=5",
            "start Song C", "result Song C SPA 1800 HARD bp=5",
        }, log);
    }
}
