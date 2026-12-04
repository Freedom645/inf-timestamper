using InfTimestamper.Core.Games;
using InfTimestamper.Core.Models;

namespace InfTimestamper.Core.Tests.Games;

public class FieldLabelsTests
{
    [Theory]
    [InlineData(GameId.Infinitas)]
    [InlineData(GameId.Popn)]
    [InlineData(GameId.Sdvx)]
    [InlineData(GameId.Taiko)]
    public void EveryIdentifier_HasALogicalName(GameId game)
    {
        foreach (var key in GameCatalog.Identifiers(game))
        {
            var label = FieldLabels.Of(key);
            Assert.False(string.IsNullOrWhiteSpace(label), $"{key} に論理名がありません。");
            Assert.NotEqual(key, label);
        }
    }

    [Fact]
    public void TaikoBad_IsShownAsFukaWhileOtherGamesKeepBad()
    {
        // 太鼓の「不可」は $bad を流用するが、呼び名だけ太鼓のものにする
        Assert.Equal("不可数", FieldLabels.Of(FieldKeys.Bad, GameId.Taiko));
        Assert.Equal("BAD 数", FieldLabels.Of(FieldKeys.Bad, GameId.Popn));

        var taikoBad = GameCatalog.IdentifierChoices(GameId.Taiko).Single(c => c.Key == FieldKeys.Bad);
        Assert.Equal("不可数 ($bad)", taikoBad.Display);
        var popnBad = GameCatalog.IdentifierChoices(GameId.Popn).Single(c => c.Key == FieldKeys.Bad);
        Assert.Equal("BAD 数 ($bad)", popnBad.Display);
    }

    [Fact]
    public void Of_UnknownKey_FallsBackToTheKeyItself()
    {
        Assert.Equal("unknown_key", FieldLabels.Of("unknown_key"));
    }

    [Fact]
    public void Choice_ShowsTheLogicalNameWithTheKey()
    {
        var choice = new IdentifierChoice(FieldKeys.DjLevel);

        Assert.Equal("dj_level", choice.Key);
        Assert.Equal("$dj_level", choice.Token);
        Assert.Equal("DJ レベル", choice.Label);
        Assert.Equal("DJ レベル ($dj_level)", choice.Display);
    }

    [Theory]
    [InlineData(GameId.Infinitas)]
    [InlineData(GameId.Popn)]
    [InlineData(GameId.Sdvx)]
    [InlineData(GameId.Taiko)]
    public void IdentifierChoices_MatchIdentifiersInOrder(GameId game)
    {
        Assert.Equal(
            GameCatalog.Identifiers(game),
            GameCatalog.IdentifierChoices(game).Select(c => c.Key));
    }
}
