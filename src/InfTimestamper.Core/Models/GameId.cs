namespace InfTimestamper.Core.Models;

public enum GameId
{
    Infinitas,
    Popn,
    Sdvx,
    Taiko,
}

public static class GameIdExtensions
{
    public const string InfinitasSerialized = "INFINITAS";
    public const string PopnSerialized = "POPN";
    public const string SdvxSerialized = "SDVX";
    public const string TaikoSerialized = "TAIKO";

    public static string ToSerializedString(this GameId game) => game switch
    {
        GameId.Infinitas => InfinitasSerialized,
        GameId.Popn => PopnSerialized,
        GameId.Sdvx => SdvxSerialized,
        GameId.Taiko => TaikoSerialized,
        _ => throw new ArgumentOutOfRangeException(nameof(game), game, "Unknown game id"),
    };

    public static GameId ParseSerialized(string value)
        => TryParseSerialized(value, out var game)
            ? game
            : throw new ArgumentException($"Unknown game id: {value}", nameof(value));

    public static bool TryParseSerialized(string value, out GameId game)
    {
        switch (value)
        {
            case InfinitasSerialized:
                game = GameId.Infinitas;
                return true;
            case PopnSerialized:
                game = GameId.Popn;
                return true;
            case SdvxSerialized:
                game = GameId.Sdvx;
                return true;
            case TaikoSerialized:
                game = GameId.Taiko;
                return true;
            default:
                game = default;
                return false;
        }
    }
}
