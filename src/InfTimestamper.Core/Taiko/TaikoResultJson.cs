using System.Text.Json.Serialization;

namespace InfTimestamper.Core.Taiko;

/// <summary>
/// Donderfolio が出力する <c>result.json</c> のうち、本アプリが利用するフィールドの DTO。
/// 実出力サンプルは <c>docs/sample/taiko-tracker/</c>。
///
/// 注意: <c>best_before</c> / <c>best_after</c> / <c>new_best</c> / <c>new_crown</c> /
/// <c>first_play</c> / <c>score_delta</c> / <c>updated</c> は**自己ベスト側**の値で
/// このプレイの成績ではないため、意図的に取り込んでいない（pop'n の <c>record</c> セクションと同じ方針）。
/// トップレベルの <c>score</c> も、<c>play</c> が null のときは自己ベストの値で埋められるので使わない。
/// このプレイの成績は <see cref="Play"/> 側だけを見る。
/// </summary>
public sealed class TaikoResultJson
{
    /// <summary>プレイの終わりを検知した日時（<c>yyyy-MM-dd HH:mm:ss</c>、ローカル時刻）。</summary>
    [JsonPropertyName("time")]
    public string? Time { get; set; }

    /// <summary>曲情報。曲マスタに無い曲では <c>title</c> 等が null になる。</summary>
    [JsonPropertyName("music")]
    public TaikoMusicJson? Music { get; set; }

    /// <summary>難易度（0 かんたん / 1 ふつう / 2 むずかしい / 3 おに / 4 おに(裏)）。</summary>
    [JsonPropertyName("course")]
    public int? Course { get; set; }

    /// <summary>
    /// このプレイの成績。Donderfolio が成績を取得できなかったときは null
    /// （曲・難易度は分かるが、スコア・判定・王冠は分からない）。
    /// </summary>
    [JsonPropertyName("play")]
    public TaikoPlayJson? Play { get; set; }
}

public sealed class TaikoMusicJson
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("subtitle")]
    public string? Subtitle { get; set; }

    /// <summary>その難易度の★（1〜10）。</summary>
    [JsonPropertyName("star")]
    public int? Star { get; set; }
}

public sealed class TaikoPlayJson
{
    [JsonPropertyName("course")]
    public int? Course { get; set; }

    /// <summary>このプレイのスコア。</summary>
    [JsonPropertyName("score")]
    public int? Score { get; set; }

    /// <summary>良の数。</summary>
    [JsonPropertyName("good")]
    public int? Good { get; set; }

    /// <summary>可の数。</summary>
    [JsonPropertyName("ok")]
    public int? Ok { get; set; }

    /// <summary>不可の数。コンボが切れる唯一の判定。</summary>
    [JsonPropertyName("bad")]
    public int? Bad { get; set; }

    [JsonPropertyName("combo")]
    public int? Combo { get; set; }

    [JsonPropertyName("renda")]
    public int? Renda { get; set; }

    /// <summary>このプレイで付いた王冠（0 未クリア / 2 クリア / 3 フルコンボ / 4 ドンダフル）。</summary>
    [JsonPropertyName("crown")]
    public int? Crown { get; set; }
}
