using InfTimestamper.Core.Models;

namespace InfTimestamper.Core.Games;

/// <summary>
/// 識別子キー（<see cref="FieldKeys"/>）に対応する日本語の論理名。
/// 設定画面の識別子セレクトボックスとサジェストで「論理名 ($key)」の形で見せるために持つ
/// （キーだけだとユーザに意味が伝わらないため）。
/// </summary>
public static class FieldLabels
{
    private static readonly IReadOnlyDictionary<string, string> Labels =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [FieldKeys.Timestamp] = "タイムスタンプ",
            [FieldKeys.Title] = "楽曲名",
            [FieldKeys.Level] = "レベル",
            [FieldKeys.DiffLong] = "難易度",
            [FieldKeys.DiffShort] = "難易度（略式表記）",
            [FieldKeys.ExScore] = "EX スコア",
            [FieldKeys.Score] = "スコア",
            [FieldKeys.MissCount] = "ミスカウント",
            [FieldKeys.DjLevel] = "DJ レベル",
            [FieldKeys.Lamp] = "クリアランプ",
            [FieldKeys.Rank] = "クリアランク",
            [FieldKeys.Medal] = "クリアメダル",
            [FieldKeys.Bad] = "BAD 数",
            [FieldKeys.Grade] = "グレード",
            [FieldKeys.ClearLamp] = "クリアランプ",
            [FieldKeys.ScoreShort] = "スコア（千点表記）",
            [FieldKeys.Crown] = "王冠",
        };

    /// <summary>
    /// 識別子を流用しているがゲームによって呼び名が違うものの論理名。
    /// 太鼓の達人の「不可」は pop'n の BAD と同じ <see cref="FieldKeys.Bad"/> を使うが、
    /// 太鼓のプレイヤーには「不可」の方が通じるため呼び名だけを変える。
    /// </summary>
    private static readonly IReadOnlyDictionary<(GameId Game, string Key), string> GameLabels =
        new Dictionary<(GameId, string), string>
        {
            [(GameId.Taiko, FieldKeys.Bad)] = "不可数",
        };

    /// <summary>論理名。未知のキーはキーそのものを返す（前方互換で増えた識別子でも表示が壊れないように）。</summary>
    public static string Of(string key)
        => key is not null && Labels.TryGetValue(key, out var label) ? label : key ?? string.Empty;

    /// <summary>そのゲームでの論理名。ゲーム別の呼び名が無ければ <see cref="Of(string)"/> と同じ。</summary>
    public static string Of(string key, GameId game)
        => key is not null && GameLabels.TryGetValue((game, key), out var label) ? label : Of(key!);
}

/// <summary>設定画面で識別子を選ばせるときの 1 項目。</summary>
public sealed record IdentifierChoice(string Key, string Label)
{
    /// <summary>ゲームに依らない論理名で項目を作る。</summary>
    public IdentifierChoice(string key)
        : this(key, FieldLabels.Of(key)) { }

    /// <summary>フォーマット文字列に挿入される文字列。</summary>
    public string Token => "$" + Key;

    /// <summary>セレクトボックスに出す「論理名 ($key)」表記。</summary>
    public string Display => $"{Label} ({Token})";
}
