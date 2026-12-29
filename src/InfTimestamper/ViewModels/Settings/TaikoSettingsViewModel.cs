using InfTimestamper.Core.Models;
using InfTimestamper.Core.Settings;
using InfTimestamper.Core.Taiko;
using InfTimestamper.Services;

namespace InfTimestamper.ViewModels.Settings;

public sealed class TaikoSettingsViewModel : DirectoryWatchSettingsViewModel
{
    public const string BrowseDialogTitle = "Dondafolio のフォルダの選択";

    private DondafolioDirectory _resolved;

    public TaikoSettingsViewModel(TaikoSettings model)
        : this(model, null) { }

    public TaikoSettingsViewModel(TaikoSettings model, IDialogService? dialog)
        : base(
            GameId.Taiko,
            (model ?? throw new ArgumentNullException(nameof(model))).TimestampFormat,
            model.TrackerDirectory,
            BrowseDialogTitle,
            dialog)
    {
        _resolved = DondafolioDirectory.Resolve(WatchDirectory);
    }

    /// <summary>実際に監視するフォルダ。未指定なら空。設定には選んだフォルダのほうを保存する。</summary>
    public string ResolvedWatchDirectory => _resolved.Path;

    public bool HasWatchDirectory => _resolved.Path.Length > 0;

    /// <summary>
    /// 選んだフォルダに Dondafolio の出力が見当たらないか。まだ一度も監視していなければファイルが無いこともあるので、
    /// 注意を出すだけで保存は止めない。
    /// </summary>
    public bool ShowDirectoryWarning => HasWatchDirectory && !_resolved.IsRecognized;

    protected override void OnWatchDirectoryChanged()
    {
        _resolved = DondafolioDirectory.Resolve(WatchDirectory);
        RaisePropertyChanged(nameof(ResolvedWatchDirectory));
        RaisePropertyChanged(nameof(HasWatchDirectory));
        RaisePropertyChanged(nameof(ShowDirectoryWarning));
    }

    public TaikoSettings ToModel() => new()
    {
        TimestampFormat = TimestampFormat,
        TrackerDirectory = WatchDirectory,
    };
}
