using InfTimestamper.Core.Taiko;
using InfTimestamper.Core.Tests.TestHelpers;

namespace InfTimestamper.Core.Tests.Taiko;

/// <summary>選んだフォルダから監視するフォルダを決める規則（issue #15）。</summary>
public sealed class DondafolioDirectoryTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private string Data => Path.Combine(_dir.Path, "data");

    public void Dispose() => _dir.Dispose();

    private static void Touch(string directory, string name)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, name), "待機");
    }

    [Theory]
    [InlineData("state.txt")]
    [InlineData("result.json")]
    public void DataDirectorySelected_IsUsedAsIs(string file)
    {
        Touch(Data, file);
        Assert.Equal(new DondafolioDirectory(Data, true), DondafolioDirectory.Resolve(Data));
    }

    [Theory]
    [InlineData("state.txt")]
    [InlineData("result.json")]
    public void ApplicationDirectorySelected_UsesData(string file)
    {
        Touch(Data, file);
        Assert.Equal(new DondafolioDirectory(Data, true), DondafolioDirectory.Resolve(_dir.Path));
    }

    [Fact]
    public void ApplicationDirectoryBeforeFirstRun_UsesDataWhenExecutableExists()
    {
        Directory.CreateDirectory(Data);
        Assert.Equal(new DondafolioDirectory(_dir.Path, false), DondafolioDirectory.Resolve(_dir.Path));

        Touch(_dir.Path, "Dondafolio.exe");
        Assert.Equal(new DondafolioDirectory(Data, true), DondafolioDirectory.Resolve(_dir.Path));
    }

    [Fact]
    public void ExecutableWithoutDataDirectory_KeepsSelected()
    {
        Touch(_dir.Path, "Dondafolio.exe");
        Assert.Equal(new DondafolioDirectory(_dir.Path, false), DondafolioDirectory.Resolve(_dir.Path));
    }

    [Fact]
    public void CustomOutputDirectory_WinsOverNestedData()
    {
        Touch(_dir.Path, "state.txt");
        Touch(Data, "state.txt");
        Assert.Equal(new DondafolioDirectory(_dir.Path, true), DondafolioDirectory.Resolve(_dir.Path));
    }

    [Fact]
    public void DirectoryWithoutFiles_KeepsSelectedAsUnrecognized()
        => Assert.Equal(new DondafolioDirectory(_dir.Path, false), DondafolioDirectory.Resolve($" {_dir.Path} "));

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Unspecified_IsEmpty(string? selected)
        => Assert.Equal(new DondafolioDirectory(string.Empty, false), DondafolioDirectory.Resolve(selected));

    [Fact]
    public async Task Watcher_StartedWithApplicationDirectory_DetectsPlayInData()
    {
        Touch(Data, "state.txt");
        await using var watcher = new TaikoPlayWatcher();
        var started = new TaskCompletionSource();
        watcher.PlayStarted += (_, _) => started.TrySetResult();

        watcher.Start(_dir.Path);
        File.WriteAllText(Path.Combine(Data, "state.txt"), TaikoPlayWatcher.StatePlaying);

        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
