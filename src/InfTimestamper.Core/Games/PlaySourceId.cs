using InfTimestamper.Core.Models;

namespace InfTimestamper.Core.Games;

/// <summary>
/// プレイ検知の取得元（外部ツール）。<c>RecordingCoordinator</c> はこれでどの <see cref="IPlayWatcher"/> を
/// 動かすかを決める。
///
/// 1 ゲームに取得元が 1 つとは限らないため、ゲーム（<see cref="GameId"/>）とは分けている。
/// INFINITAS は Reflux / 打鍵カウンタのデータ配信 / 打鍵カウンタのローカル API から設定で選ぶ。
/// </summary>
public enum PlaySourceId
{
    /// <summary>INFINITAS: Reflux の出力ファイルの監視。</summary>
    Reflux,

    /// <summary>INFINITAS: 打鍵カウンタ（inf_daken_counter_obsw）のデータ配信 WebSocket の購読。</summary>
    DakenCounter,

    /// <summary>INFINITAS: 打鍵カウンタ（v3.10.1 以降）の開発者向けローカル API の購読。</summary>
    DakenCounterApi,

    /// <summary>pop'n music: popn-lively-tracker の出力ファイルの監視。</summary>
    PopnTracker,

    /// <summary>SOUND VOLTEX: SDVX Helper のデータ配信 WebSocket の購読。</summary>
    SdvxHelper,

    /// <summary>太鼓の達人 ドンダフルフェスティバル（Steam 版）: Donderfolio の出力ファイルの監視。</summary>
    Donderfolio,
}

public static class PlaySourceIdExtensions
{
    // INFINITAS の検知元の選択を settings.json に書くときの表記
    public const string RefluxSerialized = "reflux";
    public const string DakenCounterSerialized = "daken_counter";
    public const string DakenCounterApiSerialized = "daken_counter_api";

    /// <summary>INFINITAS の検知元の永続化表記を解釈する。未知の値・欠損時は Reflux（従来どおり）。</summary>
    public static PlaySourceId ParseInfinitasSource(string? value)
        => value switch
        {
            DakenCounterSerialized => PlaySourceId.DakenCounter,
            DakenCounterApiSerialized => PlaySourceId.DakenCounterApi,
            _ => PlaySourceId.Reflux,
        };

    public static string ToInfinitasSerializedString(this PlaySourceId source)
        => source switch
        {
            PlaySourceId.DakenCounter => DakenCounterSerialized,
            PlaySourceId.DakenCounterApi => DakenCounterApiSerialized,
            _ => RefluxSerialized,
        };
}
