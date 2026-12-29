using InfTimestamper.Core.Models;

namespace InfTimestamper.Core.Games;

/// <summary>
/// ゲームごとに異なる「表示名・有効な識別子・プレビュー用ダミーデータ・既定フォーマット」を集約する。
/// ゲームを増やすときに触る箇所をここ 1 つに閉じるのが狙い（Phase 9 で INFINITAS 専用設計から抽出）。
/// </summary>
public static class GameCatalog
{
    /// <summary>UI のゲーム選択に並べる順序。</summary>
    public static IReadOnlyList<GameId> AllGames { get; } = new[]
    {
        GameId.Infinitas,
        GameId.Popn,
        GameId.Sdvx,
        GameId.Taiko,
    };

    private static readonly IReadOnlyList<string> InfinitasIdentifiers = new[]
    {
        FieldKeys.Timestamp,
        FieldKeys.Title,
        FieldKeys.DiffLong,
        FieldKeys.DiffShort,
        FieldKeys.Level,
        FieldKeys.MissCount,
        FieldKeys.ExScore,
        FieldKeys.DjLevel,
        FieldKeys.Lamp,
    };

    private static readonly IReadOnlyList<string> PopnIdentifiers = new[]
    {
        FieldKeys.Timestamp,
        FieldKeys.Title,
        FieldKeys.DiffLong,
        FieldKeys.DiffShort,
        FieldKeys.Level,
        FieldKeys.Rank,
        FieldKeys.Medal,
        FieldKeys.Score,
        FieldKeys.Bad,
    };

    private static readonly IReadOnlyList<string> SdvxIdentifiers = new[]
    {
        FieldKeys.Timestamp,
        FieldKeys.Title,
        FieldKeys.DiffLong,
        FieldKeys.DiffShort,
        FieldKeys.Level,
        FieldKeys.Grade,
        FieldKeys.ClearLamp,
        FieldKeys.Score,
        FieldKeys.ScoreShort,
        FieldKeys.ExScore,
    };

    // 太鼓の達人は「不可」を pop'n の BAD と同じ $bad で流用する（コンボが切れる唯一の判定という意味が同じ）
    private static readonly IReadOnlyList<string> TaikoIdentifiers = new[]
    {
        FieldKeys.Timestamp,
        FieldKeys.Title,
        FieldKeys.DiffLong,
        FieldKeys.DiffShort,
        FieldKeys.Level,
        FieldKeys.Crown,
        FieldKeys.Score,
        FieldKeys.Bad,
    };

    private static readonly IReadOnlyList<IdentifierChoice> InfinitasChoices = ToChoices(GameId.Infinitas, InfinitasIdentifiers);
    private static readonly IReadOnlyList<IdentifierChoice> PopnChoices = ToChoices(GameId.Popn, PopnIdentifiers);
    private static readonly IReadOnlyList<IdentifierChoice> SdvxChoices = ToChoices(GameId.Sdvx, SdvxIdentifiers);
    private static readonly IReadOnlyList<IdentifierChoice> TaikoChoices = ToChoices(GameId.Taiko, TaikoIdentifiers);

    private static IReadOnlyList<IdentifierChoice> ToChoices(GameId game, IReadOnlyList<string> keys)
        => keys.Select(key => new IdentifierChoice(key, FieldLabels.Of(key, game))).ToArray();

    private static readonly IReadOnlyDictionary<string, string> InfinitasPreview =
        new Dictionary<string, string>
        {
            [FieldKeys.Timestamp] = "00:01:23",
            [FieldKeys.Title] = "Sample Song",
            [FieldKeys.DiffLong] = "ANOTHER",
            [FieldKeys.DiffShort] = "SPA",
            [FieldKeys.Level] = "11",
            [FieldKeys.MissCount] = "3",
            [FieldKeys.ExScore] = "1234",
            [FieldKeys.DjLevel] = "AAA",
            [FieldKeys.Lamp] = "FC",
        };

    private static readonly IReadOnlyDictionary<string, string> PopnPreview =
        new Dictionary<string, string>
        {
            [FieldKeys.Timestamp] = "00:01:23",
            [FieldKeys.Title] = "Sample Song",
            [FieldKeys.DiffLong] = "HYPER",
            [FieldKeys.DiffShort] = "H",
            [FieldKeys.Level] = "38",
            [FieldKeys.Rank] = "AA",
            [FieldKeys.Medal] = "銀星",
            [FieldKeys.Score] = "93578",
            [FieldKeys.Bad] = "2",
        };

    private static readonly IReadOnlyDictionary<string, string> SdvxPreview =
        new Dictionary<string, string>
        {
            [FieldKeys.Timestamp] = "00:01:23",
            [FieldKeys.Title] = "Sample Song",
            [FieldKeys.DiffLong] = "EXHAUST",
            [FieldKeys.DiffShort] = "EXH",
            [FieldKeys.Level] = "17",
            [FieldKeys.Grade] = "AA+",
            [FieldKeys.ClearLamp] = "UC",
            [FieldKeys.Score] = "9765432",
            [FieldKeys.ScoreShort] = "9765",
            [FieldKeys.ExScore] = "3210",
        };

    private static readonly IReadOnlyDictionary<string, string> TaikoPreview =
        new Dictionary<string, string>
        {
            [FieldKeys.Timestamp] = "00:01:23",
            [FieldKeys.Title] = "Sample Song",
            [FieldKeys.DiffLong] = "おに",
            [FieldKeys.DiffShort] = "ONI",
            [FieldKeys.Level] = "8",
            [FieldKeys.Crown] = "フルコンボ",
            [FieldKeys.Score] = "1004320",
            [FieldKeys.Bad] = "0",
        };

    /// <summary>ゲーム選択 UI や状態表示に出す名称。</summary>
    public static string DisplayName(GameId game) => game switch
    {
        GameId.Infinitas => "beatmania IIDX INFINITAS",
        GameId.Popn => "pop'n music",
        GameId.Sdvx => "SOUND VOLTEX",
        GameId.Taiko => "太鼓の達人 ドンダフルフェスティバル",
        _ => game.ToSerializedString(),
    };

    /// <summary>そのゲームで展開できる識別子（<c>$</c> 抜き）。設定画面のセレクトボックスの中身。</summary>
    public static IReadOnlyList<string> Identifiers(GameId game) => game switch
    {
        GameId.Popn => PopnIdentifiers,
        GameId.Sdvx => SdvxIdentifiers,
        GameId.Taiko => TaikoIdentifiers,
        _ => InfinitasIdentifiers,
    };

    /// <summary>設定画面のプレビュー用ダミーデータ（要件：ハードコードで表示する）。</summary>
    public static IReadOnlyDictionary<string, string> PreviewFields(GameId game) => game switch
    {
        GameId.Popn => PopnPreview,
        GameId.Sdvx => SdvxPreview,
        GameId.Taiko => TaikoPreview,
        _ => InfinitasPreview,
    };

    /// <summary>
    /// 設定画面の識別子セレクトボックス / サジェストに出す項目。
    /// キーだけでは意味が伝わらないので、論理名を添えた <see cref="IdentifierChoice"/> で返す。
    /// </summary>
    public static IReadOnlyList<IdentifierChoice> IdentifierChoices(GameId game) => game switch
    {
        GameId.Popn => PopnChoices,
        GameId.Sdvx => SdvxChoices,
        GameId.Taiko => TaikoChoices,
        _ => InfinitasChoices,
    };

    /// <summary>プレイ検知に使う外部ツール名（設定画面の説明文やログに使う）。</summary>
    public static string WatcherToolName(PlaySourceId source) => source switch
    {
        PlaySourceId.DakenCounter => "打鍵カウンタ",
        PlaySourceId.DakenCounterApi => "打鍵カウンタ（ローカル API）",
        PlaySourceId.PopnTracker => "popn-lively-tracker",
        PlaySourceId.SdvxHelper => "SDVX Helper",
        PlaySourceId.Donderfolio => "Donderfolio",
        _ => "Reflux",
    };

    /// <summary>そのゲームで選べるプレイ検知の取得元。先頭が既定。</summary>
    public static IReadOnlyList<PlaySourceId> PlaySources(GameId game) => game switch
    {
        GameId.Popn => PopnSources,
        GameId.Sdvx => SdvxSources,
        GameId.Taiko => TaikoSources,
        _ => InfinitasSources,
    };

    private static readonly IReadOnlyList<PlaySourceId> InfinitasSources =
        new[] { PlaySourceId.Reflux, PlaySourceId.DakenCounter, PlaySourceId.DakenCounterApi };
    private static readonly IReadOnlyList<PlaySourceId> PopnSources = new[] { PlaySourceId.PopnTracker };
    private static readonly IReadOnlyList<PlaySourceId> SdvxSources = new[] { PlaySourceId.SdvxHelper };
    private static readonly IReadOnlyList<PlaySourceId> TaikoSources = new[] { PlaySourceId.Donderfolio };
}
