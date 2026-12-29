using InfTimestamper.Core.Games;
using InfTimestamper.Core.Settings;
using InfTimestamper.Core.Tests.TestHelpers;
using InfTimestamper.ViewModels.Settings;

namespace InfTimestamper.Core.Tests.ViewModels.Settings;

public class TaikoSettingsViewModelTests
{
    [Fact]
    public void Confirm_RoundTripsTaikoSection()
    {
        var initial = AppSettings.CreateDefault();
        var vm = new SettingsDialogViewModel(initial);

        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, vm.Taiko.TimestampFormat);

        vm.Taiko.TimestampFormat = "$timestamp $title $crown";
        vm.Taiko.WatchDirectory = "D:/taiko-tracker/out";
        vm.ConfirmCommand.Execute(null);

        Assert.Equal("$timestamp $title $crown", vm.Result!.Taiko.TimestampFormat);
        Assert.Equal("D:/taiko-tracker/out", vm.Result.Taiko.TrackerDirectory);
    }

    [Fact]
    public void WatchDirectory_ShowsResolvedDirectoryButSavesSelected()
    {
        using var dir = new TempDirectory();
        var data = Path.Combine(dir.Path, "data");
        Directory.CreateDirectory(data);
        var vm = new TaikoSettingsViewModel(new TaikoSettings());
        Assert.False(vm.HasWatchDirectory);
        Assert.False(vm.ShowDirectoryWarning);

        var changes = new List<string?>();
        vm.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        vm.WatchDirectory = dir.Path;
        Assert.Equal(dir.Path, vm.ResolvedWatchDirectory);
        Assert.True(vm.ShowDirectoryWarning);
        Assert.Contains(nameof(TaikoSettingsViewModel.ResolvedWatchDirectory), changes);
        Assert.Contains(nameof(TaikoSettingsViewModel.ShowDirectoryWarning), changes);

        File.WriteAllText(Path.Combine(data, "state.txt"), "待機");
        var reopened = new TaikoSettingsViewModel(vm.ToModel());
        Assert.Equal(data, reopened.ResolvedWatchDirectory);
        Assert.False(reopened.ShowDirectoryWarning);
        Assert.Equal(dir.Path, reopened.ToModel().TrackerDirectory);
    }

    [Fact]
    public void MissingTaikoSection_UsesTaikoDefaultFormat()
    {
        var initial = AppSettings.CreateDefault();
        initial.Taiko = null!;

        var vm = new SettingsDialogViewModel(initial);

        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, vm.Taiko.TimestampFormat);
        Assert.Equal(string.Empty, vm.Taiko.WatchDirectory);
    }

    [Fact]
    public void EmptyFormat_FallsBackToTaikoDefault()
    {
        var vm = new TaikoSettingsViewModel(new TaikoSettings { TimestampFormat = string.Empty });

        Assert.Equal(AppSettings.DefaultTaikoTimestampFormat, vm.TimestampFormat);
    }

    [Fact]
    public void AvailableIdentifiers_ShowBadAsFuka()
    {
        var vm = new TaikoSettingsViewModel(new TaikoSettings());

        Assert.Contains(vm.AvailableIdentifiers, c => c.Key == FieldKeys.Crown);
        Assert.Equal("不可数", vm.AvailableIdentifiers.Single(c => c.Key == FieldKeys.Bad).Label);
    }

    [Fact]
    public void Preview_ExpandsDefaultFormatWithDummyData()
    {
        var vm = new TaikoSettingsViewModel(new TaikoSettings());

        Assert.Equal("00:01:23 Sample Song [おに ★8] (1004320, フルコンボ)", vm.Preview);
    }
}
