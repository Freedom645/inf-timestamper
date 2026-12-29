using System.Globalization;
using System.Text.Json;
using InfTimestamper.Core.Games;

namespace InfTimestamper.Core.DakenCounter;

/// <summary>
/// 打鍵カウンタの開発者向けローカル API v1 のメッセージを、INFINITAS の識別子
/// （<see cref="GameCatalog.Identifiers"/>）のマップへ変換する。
/// 識別子の集合と表記は Reflux / データ配信 WebSocket（<see cref="DakenCounterFieldMapper"/>）と同じ。
///
/// 欠損・未知値のキーは出力に含めない。<c>previous</c> は自己ベスト側の値なので取り込まない。
/// </summary>
public static class DakenCounterApiFieldMapper
{
    private static readonly IReadOnlySet<string> Difficulties = new HashSet<string>(StringComparer.Ordinal)
    {
        "BEGINNER", "NORMAL", "HYPER", "ANOTHER", "LEGGENDARIA",
    };

    /// <summary>打鍵カウンタの <c>clear_lamp</c> の名前 → Reflux 側に揃えた表記。noplay は欠損扱い。</summary>
    private static readonly IReadOnlyDictionary<string, string> LampNames = new Dictionary<string, string>
    {
        ["failed"] = "FAILED",
        ["assist"] = "A-EASY",
        ["easy"] = "EASY",
        ["clear"] = "NORMAL",
        ["hard"] = "HARD",
        ["exh"] = "EX-HARD",
        ["fc"] = "FC",
    };

    /// <summary><c>play</c> の <c>data</c> から、開始時点の暫定の曲情報を取り出す（分からなければ空）。</summary>
    public static IReadOnlyDictionary<string, string> MapSong(JsonElement data)
    {
        var fields = new Dictionary<string, string>();
        AddMusic(fields, data, battle: false);
        return fields;
    }

    /// <summary><c>status</c> が <c>confirmed</c> の <c>result</c> の <c>data</c>（このプレイの成績）を変換する。</summary>
    public static IReadOnlyDictionary<string, string> MapResult(JsonElement data)
    {
        var fields = new Dictionary<string, string>();
        var battle = TryGetObject(data, "option", out var option) && IsTrue(option, "battle");
        AddMusic(fields, data, battle);

        var score = ReadNonNegativeInt(data, "ex_score");
        if (score is not null)
            fields[FieldKeys.ExScore] = score.Value.ToString(CultureInfo.InvariantCulture);

        // 途中落ち・途中終了では残りノーツが POOR に足し込まれるため、データ配信側と同じく欠損扱いにする
        var bp = ReadNonNegativeInt(data, "bp");
        if (bp is not null && !IsTrue(data, "dead"))
            fields[FieldKeys.MissCount] = bp.Value.ToString(CultureInfo.InvariantCulture);

        if (ReadText(data, "lamp") is { } lamp && LampNames.TryGetValue(lamp, out var lampName))
            fields[FieldKeys.Lamp] = lampName;

        if (score is not null
            && TryGetObject(data, "music", out var music)
            && ReadNonNegativeInt(music, "notes") is int notes
            && DakenCounterFieldMapper.ResolveDjLevel(score.Value, notes) is { } djLevel)
        {
            fields[FieldKeys.DjLevel] = djLevel;
        }

        return fields;
    }

    private static void AddMusic(Dictionary<string, string> fields, JsonElement data, bool battle)
    {
        if (!TryGetObject(data, "music", out var music)) return;

        if (ReadText(music, "title") is { } title)
            fields[FieldKeys.Title] = title;

        if (ReadNonNegativeInt(music, "level") is int level and > 0)
            fields[FieldKeys.Level] = level.ToString(CultureInfo.InvariantCulture);

        if (ReadText(music, "difficulty") is { } difficulty && Difficulties.Contains(difficulty))
        {
            fields[FieldKeys.DiffLong] = difficulty;
            // DOUBLE BATTLE は打鍵カウンタ自身の表記（DBA など）に合わせる
            if (ReadText(music, "style") is "SP" or "DP")
                fields[FieldKeys.DiffShort] = (battle ? "DB" : ReadText(music, "style")) + difficulty[0];
        }
    }

    internal static bool TryGetObject(JsonElement element, string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object
               && element.TryGetProperty(name, out value)
               && value.ValueKind == JsonValueKind.Object;
    }

    internal static bool IsTrue(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object
           && element.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.True;

    internal static string? ReadText(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }
        var text = value.GetString()?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    internal static int? ReadNonNegativeInt(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object
           && element.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.Number
           && value.TryGetInt32(out var parsed)
           && parsed >= 0
            ? parsed
            : null;
}
