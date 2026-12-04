using InfTimestamper.Core.Games;
using InfTimestamper.Core.Models;
using InfTimestamper.Core.Settings;
using InfTimestamper.Core.Tests.TestHelpers;

namespace InfTimestamper.Core.Tests.Settings;

public class TaikoSettingsTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsTaikoSection()
    {
        using var dir = new TempDirectory();
        var path = Path.Combine(dir.Path, "settings.json");
        var store = new SettingsStore();

        var settings = AppSettings.CreateDefault();
        settings.Taiko.TimestampFormat = "$timestamp $title [$diff_s] $crown";
        settings.Taiko.TrackerDirectory = @"C:\taiko-tracker\out";
        settings.General.SelectedGame = GameIdExtensions.TaikoSerialized;

        store.SaveAtomic(settings, path);
        var loaded = store.Load(path);

        Assert.Equal("$timestamp $title [$diff_s] $crown", loaded.Taiko.TimestampFormat);
        Assert.Equal(@"C:\taiko-tracker\out", loaded.Taiko.TrackerDirectory);
        Assert.Equal(GameId.Taiko, loaded.ResolveSelectedGame());
        Assert.Equal(PlaySourceId.TaikoTracker, loaded.PlaySourceFor(GameId.Taiko));
        Assert.Equal(@"C:\taiko-tracker\out", loaded.WatchTargetFor(GameId.Taiko).Directory);
    }

    [Fact]
    public void Load_LegacyFileWithoutTaikoSection_FallsBackToDefaults()
    {
        // v1.4.0 までの settings.json（taiko が無い）を読んでも壊れないこと
        using var dir = new TempDirectory();
        var path = Path.Combine(dir.Path, "settings.json");
        File.WriteAllText(path, """
            {
              "schemaVersion": 1,
              "general": { "autoUpdateCheck": true, "backupDirectory": "C:\\backups", "selectedGame": "SDVX" },
              "obs": { "host": "127.0.0.1", "port": 4455, "password": "" },
              "infinitas": { "timestampFormat": "$timestamp $title", "refluxDirectory": "C:\\reflux", "playSource": "reflux" },
              "popn": { "timestampFormat": "$timestamp $title ($rank)", "trackerDirectory": "C:\\popn" },
              "sdvx": { "timestampFormat": "$timestamp $title", "helperHost": "127.0.0.1", "helperPort": 8767 }
            }
            """);

        var loaded = new SettingsStore().Load(path);

        Assert.Equal(GameId.Sdvx, loaded.ResolveSelectedGame());
        Assert.NotNull(loaded.Taiko);
        Assert.True(loaded.WatchTargetFor(GameId.Taiko).IsEmpty);
        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, loaded.TimestampFormatFor(GameId.Taiko));
        Assert.Equal(@"C:\popn", loaded.WatchTargetFor(GameId.Popn).Directory);
    }

    [Fact]
    public void Load_NullTaikoSection_FallsBackToDefaults()
    {
        using var dir = new TempDirectory();
        var path = Path.Combine(dir.Path, "settings.json");
        File.WriteAllText(path, """
            { "schemaVersion": 1, "taiko": null }
            """);

        var loaded = new SettingsStore().Load(path);

        Assert.True(loaded.WatchTargetFor(GameId.Taiko).IsEmpty);
        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, loaded.TimestampFormatFor(GameId.Taiko));
    }

    [Fact]
    public void CreateDefault_UsesTaikoSpecificFormat()
    {
        var settings = AppSettings.CreateDefault();

        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, settings.Taiko.TimestampFormat);
        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, AppSettings.DefaultTimestampFormatFor(GameId.Taiko));
        Assert.Equal(AppSettings.DefaultTimestampFormat, AppSettings.DefaultTimestampFormatFor(GameId.Popn));
    }

    [Fact]
    public void TimestampFormatFor_EmptyFormat_FallsBackToTaikoDefault()
    {
        var settings = AppSettings.CreateDefault();
        settings.Taiko.TimestampFormat = string.Empty;

        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, settings.TimestampFormatFor(GameId.Taiko));
    }

    [Fact]
    public void DefaultTaikoFormat_UsesOnlyTaikoIdentifiers()
    {
        var keys = GameCatalog.Identifiers(GameId.Taiko);
        foreach (var token in AppSettings.DefaultTaikoTimestampFormat.Split(' ', '[', ']', '(', ')', ',', '★'))
        {
            if (!token.StartsWith('$')) continue;
            Assert.Contains(token[1..], keys);
        }
    }
}
