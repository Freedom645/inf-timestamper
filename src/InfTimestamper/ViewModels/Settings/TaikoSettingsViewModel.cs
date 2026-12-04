using InfTimestamper.Core.Models;
using InfTimestamper.Core.Settings;
using InfTimestamper.Services;

namespace InfTimestamper.ViewModels.Settings;

public sealed class TaikoSettingsViewModel : DirectoryWatchSettingsViewModel
{
    public const string BrowseDialogTitle = "太鼓トラッカー出力ディレクトリの選択";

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
    }

    public TaikoSettings ToModel() => new()
    {
        TimestampFormat = TimestampFormat,
        TrackerDirectory = WatchDirectory,
    };
}
