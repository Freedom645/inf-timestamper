using System.Text.Json;
using InfTimestamper.Core.Games;
using InfTimestamper.Core.Taiko;
using InfTimestamper.Core.Tests.TestHelpers;

namespace InfTimestamper.Core.Tests.Taiko;

public class TaikoFieldMapperTests
{
    private static TaikoResultJson MakeFull() => new()
    {
        Time = "2026-12-04 20:46:04",
        Music = new TaikoMusicJson { Id = "7fuku", Title = "激運！七福ハッピークルー", Star = 7 },
        Course = 2,
        Play = new TaikoPlayJson { Course = 2, Score = 676500, Good = 277, Ok = 186, Bad = 63, Crown = 2 },
    };

    [Fact]
    public void Map_FullResult_MapsAllIdentifiers()
    {
        var fields = TaikoFieldMapper.Map(MakeFull());

        Assert.Equal("激運！七福ハッピークルー", fields["title"]);
        Assert.Equal("7", fields["level"]);
        Assert.Equal("むずかしい", fields["diff_l"]);
        Assert.Equal("HARD", fields["diff_s"]);
        Assert.Equal("676500", fields["score"]);
        Assert.Equal("クリア", fields["crown"]);
        Assert.Equal("63", fields["bad"]);
    }

    [Fact]
    public void Map_DoesNotEmitOtherGamesIdentifiers()
    {
        var fields = TaikoFieldMapper.Map(MakeFull());

        Assert.False(fields.ContainsKey("dj_level"));
        Assert.False(fields.ContainsKey("lamp"));
        Assert.False(fields.ContainsKey("ex_score"));
        Assert.False(fields.ContainsKey("miss_count"));
        Assert.False(fields.ContainsKey("rank"));
        Assert.False(fields.ContainsKey("medal"));
        Assert.False(fields.ContainsKey("clear_lamp"));
    }

    [Theory]
    [InlineData(0, "EASY", "かんたん")]
    [InlineData(1, "NORMAL", "ふつう")]
    [InlineData(2, "HARD", "むずかしい")]
    [InlineData(3, "ONI", "おに")]
    [InlineData(4, "URA", "おに(裏)")]
    public void Map_Course_ResolvesShortAndLong(int course, string expectedShort, string expectedLong)
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Course = course });

        Assert.Equal(expectedShort, fields["diff_s"]);
        Assert.Equal(expectedLong, fields["diff_l"]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void Map_UnknownCourse_OmitsDifficulty(int course)
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Course = course });

        Assert.False(fields.ContainsKey("diff_s"));
        Assert.False(fields.ContainsKey("diff_l"));
    }

    [Fact]
    public void Map_MissingTopLevelCourse_FallsBackToPlayCourse()
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Play = new TaikoPlayJson { Course = 3 } });

        Assert.Equal("おに", fields["diff_l"]);
    }

    [Theory]
    [InlineData(0, "未クリア")]
    [InlineData(2, "クリア")]
    [InlineData(3, "フルコンボ")]
    [InlineData(4, "ドンダフル")]
    public void Map_Crown_ResolvesName(int crown, string expected)
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Play = new TaikoPlayJson { Crown = crown } });

        Assert.Equal(expected, fields["crown"]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(9)]
    public void Map_UnknownCrown_IsOmitted(int crown)
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Play = new TaikoPlayJson { Crown = crown } });

        Assert.False(fields.ContainsKey("crown"));
    }

    [Fact]
    public void Map_PlayNull_KeepsSongInfoButOmitsPlayResult()
    {
        // Donderfolio が成績を取得できなかったプレイは play が null。
        // トップレベルの score は自己ベスト側の値で埋められることがあるので使わない。
        var json = JsonSerializer.Deserialize<TaikoResultJson>("""
            {
              "time": "2026-12-04 20:46:04",
              "music": {"uid": 28, "id": "7fuku", "title": "激運！七福ハッピークルー", "star": 7},
              "course": 3,
              "course_name": "おに",
              "play": null,
              "score": 927480,
              "crown": null,
              "best_after": {"score": 927480, "crown": 2, "bad": 2}
            }
            """)!;

        var fields = TaikoFieldMapper.Map(json);

        Assert.Equal("激運！七福ハッピークルー", fields["title"]);
        Assert.Equal("7", fields["level"]);
        Assert.Equal("おに", fields["diff_l"]);
        Assert.Equal("ONI", fields["diff_s"]);

        Assert.False(fields.ContainsKey("score"));
        Assert.False(fields.ContainsKey("crown"));
        Assert.False(fields.ContainsKey("bad"));
    }

    [Fact]
    public void Map_UnknownSong_OmitsTitleAndLevel()
    {
        // 曲マスタに無い曲は music.title / star が null
        var fields = TaikoFieldMapper.Map(new TaikoResultJson
        {
            Music = new TaikoMusicJson { Title = null, Star = null },
            Course = 3,
            Play = new TaikoPlayJson { Score = 500000, Crown = 0, Bad = 120 },
        });

        Assert.False(fields.ContainsKey("title"));
        Assert.False(fields.ContainsKey("level"));
        Assert.Equal("ONI", fields["diff_s"]);
        Assert.Equal("500000", fields["score"]);
        Assert.Equal("未クリア", fields["crown"]);
        Assert.Equal("120", fields["bad"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Map_OutOfRangeStar_IsOmitted(int star)
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Music = new TaikoMusicJson { Title = "X", Star = star } });

        Assert.Equal("X", fields["title"]);
        Assert.False(fields.ContainsKey("level"));
    }

    [Fact]
    public void Map_ZeroValues_AreKept()
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Play = new TaikoPlayJson { Score = 0, Bad = 0 } });

        Assert.Equal("0", fields["score"]);
        Assert.Equal("0", fields["bad"]);
    }

    [Fact]
    public void Map_NegativeScore_IsOmitted()
    {
        var fields = TaikoFieldMapper.Map(new TaikoResultJson { Play = new TaikoPlayJson { Score = -1 } });
        Assert.False(fields.ContainsKey("score"));
    }

    [Fact]
    public void Map_EmptyResult_ReturnsEmpty()
    {
        Assert.Empty(TaikoFieldMapper.Map(new TaikoResultJson()));
    }

    [Fact]
    public void TryParseTime_ParsesTrackerFormatAsLocalTime()
    {
        Assert.True(TaikoFieldMapper.TryParseTime("2026-12-04 20:46:04", out var value));
        Assert.Equal(new DateTime(2026, 12, 4, 20, 46, 4), value.LocalDateTime);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("20261204-204604")]
    public void TryParseTime_InvalidInput_ReturnsFalse(string? raw)
    {
        Assert.False(TaikoFieldMapper.TryParseTime(raw, out _));
    }

    /// <summary>Donderfolio の docs/file-output.md にある result.json の例（uid は常に null）。</summary>
    [Fact]
    public void Map_DonderfolioDocumentedExample()
    {
        var json = JsonSerializer.Deserialize<TaikoResultJson>("""
            {
              "stamp": "20260102-030405", "time": "2026-01-02 03:04:05", "uid": null,
              "music": {"uid": null, "id": null, "title": "曲名", "subtitle": null, "star": null},
              "course": 2, "course_name": "むずかしい",
              "play": {"score": 700000, "good": 200, "ok": 50, "bad": 10, "combo": 120, "renda": 60, "crown": 2},
              "score": 700000, "crown": 2, "crown_name": "クリア", "new_best": true, "new_crown": true,
              "score_type": "通常", "support": false, "auto": false
            }
            """)!;

        Assert.Equal(new Dictionary<string, string>
        {
            [FieldKeys.Title] = "曲名",
            [FieldKeys.DiffLong] = "むずかしい",
            [FieldKeys.DiffShort] = "HARD",
            [FieldKeys.Score] = "700000",
            [FieldKeys.Crown] = "クリア",
            [FieldKeys.Bad] = "10",
        }, TaikoFieldMapper.Map(json));
    }

    /// <summary>
    /// 実機の出力サンプル（現行の Donderfolio とは uid などの欄が違う版。docs/sample/taiko-tracker/result.json）をそのまま通し、
    /// 全識別子が期待どおり展開されることを確認する。
    /// </summary>
    [Fact]
    public void Map_RealSampleFile_ExpandsAllIdentifiers()
    {
        var path = TestPaths.RepositoryFile("docs", "sample", "taiko-tracker", "result.json");
        Assert.True(File.Exists(path), $"サンプルが見つかりません: {path}");

        var json = JsonSerializer.Deserialize<TaikoResultJson>(File.ReadAllText(path));
        Assert.NotNull(json);

        var fields = TaikoFieldMapper.Map(json!);

        Assert.Equal("激運！七福ハッピークルー", fields["title"]);
        Assert.Equal("7", fields["level"]);
        Assert.Equal("むずかしい", fields["diff_l"]);
        Assert.Equal("HARD", fields["diff_s"]);
        Assert.Equal("676500", fields["score"]);
        Assert.Equal("クリア", fields["crown"]);
        Assert.Equal("63", fields["bad"]);

        // best_before / best_after（自己ベスト）を取り違えていないこと。
        // サンプルでは自己ベストが score=927480 / bad=2 で、このプレイの値とは別。
        Assert.DoesNotContain("927480", fields.Values);
        Assert.DoesNotContain("2", fields.Values);
    }

    [Fact]
    public void SampleStateFile_IsOneOfTheKnownStates()
    {
        var path = TestPaths.RepositoryFile("docs", "sample", "taiko-tracker", "state.txt");
        Assert.Equal(TaikoPlayWatcher.StatePlayEnded, File.ReadAllText(path));
    }
}
