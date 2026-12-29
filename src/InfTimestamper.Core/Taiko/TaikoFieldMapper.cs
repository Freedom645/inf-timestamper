using System.Globalization;
using InfTimestamper.Core.Games;

namespace InfTimestamper.Core.Taiko;

/// <summary>
/// Donderfolio の <c>result.json</c>（<see cref="TaikoResultJson"/>）を、
/// 太鼓の達人の識別子（<see cref="GameCatalog.Identifiers"/>）のマップへ変換する。
///
/// マッピング調整はこのクラスだけで完結させる（<c>PopnFieldMapper</c> と同じ方針）。
/// 欠損・未知値のキーは出力に含めない（要件: 検知できなかったキーは省略、展開時は空文字列）。
/// </summary>
public static class TaikoFieldMapper
{
    /// <summary>★の上限。</summary>
    public const int MaxStar = 10;

    // 難易度（Donderfolio の course）→ (略式表記, 正式名)。
    // 略式は他ゲームと同じく英字。
    private static readonly IReadOnlyDictionary<int, (string Short, string Long)> CourseMap =
        new Dictionary<int, (string, string)>
        {
            [0] = ("EASY", "かんたん"),
            [1] = ("NORMAL", "ふつう"),
            [2] = ("HARD", "むずかしい"),
            [3] = ("ONI", "おに"),
            [4] = ("URA", "おに(裏)"),
        };

    // このプレイの王冠。1（銅）は実際に出るかは未確認。
    // Donderfolio の表記（crown_name）に合わせて持っておく。-1（未プレイ）はこのプレイの値としては出ない。
    private static readonly IReadOnlyDictionary<int, string> CrownMap =
        new Dictionary<int, string>
        {
            [0] = "未クリア",
            [1] = "銅",
            [2] = "クリア",
            [3] = "フルコンボ",
            [4] = "ドンダフル",
        };

    public static IReadOnlyDictionary<string, string> Map(TaikoResultJson json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var fields = new Dictionary<string, string>();

        // 曲マスタに無い曲は title / star が null。曲情報だけを欠損扱いにする。
        var music = json.Music;
        if (music is not null)
        {
            var title = Clean(music.Title);
            if (title is not null)
                fields[FieldKeys.Title] = title;

            if (music.Star is int star && star > 0 && star <= MaxStar)
                fields[FieldKeys.Level] = star.ToString(CultureInfo.InvariantCulture);
        }

        var course = json.Course ?? json.Play?.Course;
        if (course is int c && CourseMap.TryGetValue(c, out var mappedCourse))
        {
            fields[FieldKeys.DiffLong] = mappedCourse.Long;
            fields[FieldKeys.DiffShort] = mappedCourse.Short;
        }

        // play が null（成績を取得できなかった）ときは成績を欠損扱いにする。
        // トップレベルの score / crown や best_* は自己ベスト側の値なので代わりに使わない。
        var play = json.Play;
        if (play is not null)
        {
            if (play.Score is int score && score >= 0)
                fields[FieldKeys.Score] = score.ToString(CultureInfo.InvariantCulture);

            if (play.Crown is int crown && CrownMap.TryGetValue(crown, out var crownName))
                fields[FieldKeys.Crown] = crownName;

            if (play.Bad is int bad && bad >= 0)
                fields[FieldKeys.Bad] = bad.ToString(CultureInfo.InvariantCulture);
        }

        return fields;
    }

    /// <summary>
    /// <c>result.json</c> の <c>time</c>（<c>yyyy-MM-dd HH:mm:ss</c>、ローカル時刻）を解釈する。
    /// 前回プレイの残りを取り違えない判定に使う。
    /// </summary>
    public static bool TryParseTime(string? raw, out DateTimeOffset value)
    {
        value = default;
        var cleaned = Clean(raw);
        if (cleaned is null) return false;
        if (!DateTime.TryParseExact(cleaned, "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return false;

        value = new DateTimeOffset(DateTime.SpecifyKind(parsed, DateTimeKind.Local));
        return true;
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
