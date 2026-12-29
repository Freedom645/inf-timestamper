using InfTimestamper.Core.Formatting;
using InfTimestamper.Core.Games;
using InfTimestamper.Core.Models;

namespace InfTimestamper.Core.Tests.Games;

public class GameCatalogTests
{
    [Fact]
    public void AllGames_CoversEveryGameId()
    {
        Assert.Equal(Enum.GetValues<GameId>().Length, GameCatalog.AllGames.Count);
        foreach (var game in Enum.GetValues<GameId>())
            Assert.Contains(game, GameCatalog.AllGames);
    }

    [Fact]
    public void PopnIdentifiers_MatchTheHybridDecision()
    {
        var keys = GameCatalog.Identifiers(GameId.Popn);

        // 共通で流用するもの
        Assert.Contains(FieldKeys.Timestamp, keys);
        Assert.Contains(FieldKeys.Title, keys);
        Assert.Contains(FieldKeys.Level, keys);
        Assert.Contains(FieldKeys.DiffLong, keys);
        Assert.Contains(FieldKeys.DiffShort, keys);

        // pop'n 固有に新設したもの
        Assert.Contains(FieldKeys.Rank, keys);
        Assert.Contains(FieldKeys.Medal, keys);
        Assert.Contains(FieldKeys.Bad, keys);

        // 複数ゲームで流用する成績系
        Assert.Contains(FieldKeys.Score, keys);

        // INFINITAS 固有の識別子は含まない
        Assert.DoesNotContain(FieldKeys.DjLevel, keys);
        Assert.DoesNotContain(FieldKeys.Lamp, keys);
        Assert.DoesNotContain(FieldKeys.ExScore, keys);
        Assert.DoesNotContain(FieldKeys.MissCount, keys);
    }

    [Fact]
    public void SdvxIdentifiers_MatchTheHybridDecision()
    {
        var keys = GameCatalog.Identifiers(GameId.Sdvx);

        // 共通で流用するもの
        Assert.Contains(FieldKeys.Timestamp, keys);
        Assert.Contains(FieldKeys.Title, keys);
        Assert.Contains(FieldKeys.Level, keys);
        Assert.Contains(FieldKeys.DiffLong, keys);
        Assert.Contains(FieldKeys.DiffShort, keys);

        // 複数ゲームで流用する成績系
        Assert.Contains(FieldKeys.Score, keys);
        Assert.Contains(FieldKeys.ExScore, keys);

        // SDVX 固有に新設したもの
        Assert.Contains(FieldKeys.Grade, keys);
        Assert.Contains(FieldKeys.ClearLamp, keys);
        Assert.Contains(FieldKeys.ScoreShort, keys);

        // 他ゲーム固有の識別子は含まない
        Assert.DoesNotContain(FieldKeys.DjLevel, keys);
        Assert.DoesNotContain(FieldKeys.Lamp, keys);
        Assert.DoesNotContain(FieldKeys.MissCount, keys);
        Assert.DoesNotContain(FieldKeys.Rank, keys);
        Assert.DoesNotContain(FieldKeys.Medal, keys);
        Assert.DoesNotContain(FieldKeys.Bad, keys);
    }

    [Fact]
    public void TaikoIdentifiers_MatchTheHybridDecision()
    {
        var keys = GameCatalog.Identifiers(GameId.Taiko);

        // 共通で流用するもの
        Assert.Contains(FieldKeys.Timestamp, keys);
        Assert.Contains(FieldKeys.Title, keys);
        Assert.Contains(FieldKeys.Level, keys);
        Assert.Contains(FieldKeys.DiffLong, keys);
        Assert.Contains(FieldKeys.DiffShort, keys);

        // 複数ゲームで流用する成績系（不可は pop'n の BAD と同じ意味なので $bad を流用）
        Assert.Contains(FieldKeys.Score, keys);
        Assert.Contains(FieldKeys.Bad, keys);

        // 太鼓固有に新設したもの
        Assert.Contains(FieldKeys.Crown, keys);

        // 他ゲーム固有の識別子は含まない
        Assert.DoesNotContain(FieldKeys.DjLevel, keys);
        Assert.DoesNotContain(FieldKeys.Lamp, keys);
        Assert.DoesNotContain(FieldKeys.MissCount, keys);
        Assert.DoesNotContain(FieldKeys.ExScore, keys);
        Assert.DoesNotContain(FieldKeys.Rank, keys);
        Assert.DoesNotContain(FieldKeys.Medal, keys);
        Assert.DoesNotContain(FieldKeys.Grade, keys);
        Assert.DoesNotContain(FieldKeys.ClearLamp, keys);
        Assert.DoesNotContain(FieldKeys.ScoreShort, keys);
    }

    [Fact]
    public void CrownIdentifier_IsOnlyForTaiko()
    {
        Assert.DoesNotContain(FieldKeys.Crown, GameCatalog.Identifiers(GameId.Infinitas));
        Assert.DoesNotContain(FieldKeys.Crown, GameCatalog.Identifiers(GameId.Popn));
        Assert.DoesNotContain(FieldKeys.Crown, GameCatalog.Identifiers(GameId.Sdvx));
    }

    [Fact]
    public void InfinitasIdentifiers_DoNotIncludePopnOnlyKeys()
    {
        var keys = GameCatalog.Identifiers(GameId.Infinitas);

        Assert.DoesNotContain(FieldKeys.Rank, keys);
        Assert.DoesNotContain(FieldKeys.Medal, keys);
        Assert.DoesNotContain(FieldKeys.Score, keys);
        Assert.DoesNotContain(FieldKeys.Bad, keys);
    }

    [Theory]
    [InlineData(GameId.Infinitas)]
    [InlineData(GameId.Popn)]
    [InlineData(GameId.Sdvx)]
    [InlineData(GameId.Taiko)]
    public void PreviewFields_CoverEveryIdentifier(GameId game)
    {
        var preview = GameCatalog.PreviewFields(game);
        foreach (var key in GameCatalog.Identifiers(game))
            Assert.True(preview.ContainsKey(key), $"{game} のプレビューに {key} がありません。");
    }

    [Theory]
    [InlineData(GameId.Infinitas)]
    [InlineData(GameId.Popn)]
    [InlineData(GameId.Sdvx)]
    [InlineData(GameId.Taiko)]
    public void PreviewFields_ExpandEveryIdentifierToNonEmpty(GameId game)
    {
        foreach (var key in GameCatalog.Identifiers(game))
        {
            var expanded = FormatExpander.Expand("$" + key, GameCatalog.PreviewFields(game));
            Assert.False(string.IsNullOrEmpty(expanded), $"{game} の ${key} が空に展開されました。");
        }
    }

    [Theory]
    [InlineData(GameId.Infinitas)]
    [InlineData(GameId.Popn)]
    [InlineData(GameId.Sdvx)]
    [InlineData(GameId.Taiko)]
    public void DisplayNameAndToolName_AreNotEmpty(GameId game)
    {
        Assert.False(string.IsNullOrWhiteSpace(GameCatalog.DisplayName(game)));
        Assert.NotEmpty(GameCatalog.PlaySources(game));
        foreach (var source in GameCatalog.PlaySources(game))
            Assert.False(string.IsNullOrWhiteSpace(GameCatalog.WatcherToolName(source)));
    }

    [Fact]
    public void PlaySources_InfinitasDefaultsToReflux()
    {
        // 既定は従来どおり Reflux。打鍵カウンタは設定で選んだときだけ使う（issue #13）
        Assert.Equal(new[] { PlaySourceId.Reflux, PlaySourceId.DakenCounter, PlaySourceId.DakenCounterApi },
            GameCatalog.PlaySources(GameId.Infinitas));
        Assert.Equal(new[] { PlaySourceId.PopnTracker }, GameCatalog.PlaySources(GameId.Popn));
        Assert.Equal(new[] { PlaySourceId.SdvxHelper }, GameCatalog.PlaySources(GameId.Sdvx));
        Assert.Equal(new[] { PlaySourceId.Donderfolio }, GameCatalog.PlaySources(GameId.Taiko));
    }
}
