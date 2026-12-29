using System.Text.Json;
using InfTimestamper.Core.DakenCounter;
using InfTimestamper.Core.Games;

namespace InfTimestamper.Core.Tests.DakenCounter;

public class DakenCounterApiFieldMapperTests
{
    private static IReadOnlyDictionary<string, string> Map(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return DakenCounterApiFieldMapper.MapResult(doc.RootElement);
    }

    /// <summary>打鍵カウンタの docs/developer-api.md にある result の例。</summary>
    [Fact]
    public void MapResult_DocumentedExample()
    {
        var fields = Map("""
            {"status":"confirmed","music":{"title":"サンプル曲","style":"SP","difficulty":"ANOTHER","level":12,"notes":2000,"source":"result"},
             "judge":{"pg":1440,"gr":390,"gd":158,"bd":10,"pr":8,"cb":12},"ex_score":3270,"bp":18,"lamp":"hard",
             "option":{"arrange":"RANDOM","battle":false},"dead":false,"previous":{"ex_score":3200,"bp":22,"lamp":"clear"}}
            """);

        Assert.Equal(new Dictionary<string, string>
        {
            [FieldKeys.Title] = "サンプル曲",
            [FieldKeys.Level] = "12",
            [FieldKeys.DiffLong] = "ANOTHER",
            [FieldKeys.DiffShort] = "SPA",
            [FieldKeys.ExScore] = "3270",
            [FieldKeys.MissCount] = "18",
            [FieldKeys.Lamp] = "HARD",
            [FieldKeys.DjLevel] = "AA",
        }, fields);
    }

    [Theory]
    [InlineData("failed", "FAILED")]
    [InlineData("assist", "A-EASY")]
    [InlineData("easy", "EASY")]
    [InlineData("clear", "NORMAL")]
    [InlineData("hard", "HARD")]
    [InlineData("exh", "EX-HARD")]
    [InlineData("fc", "FC")]
    [InlineData("noplay", null)]
    [InlineData("unknown", null)]
    public void MapResult_Lamp(string raw, string? expected)
        => Assert.Equal(expected, Map($$"""{"lamp":"{{raw}}"}""").GetValueOrDefault(FieldKeys.Lamp));

    [Fact]
    public void MapResult_DeadPlay_OmitsMissCount()
        => Assert.False(Map("""{"bp":700,"dead":true}""").ContainsKey(FieldKeys.MissCount));

    [Fact]
    public void MapResult_UnknownValues_AreOmitted()
        => Assert.Empty(Map("""{"music":null,"judge":null,"ex_score":null,"bp":null,"lamp":null,"option":null,"dead":null}"""));
}
