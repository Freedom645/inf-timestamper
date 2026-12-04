using InfTimestamper.Core.Models;
using InfTimestamper.Services;

namespace InfTimestamper.ViewModels.Settings;

/// <summary>
/// 外部ツールのフォルダを指定するゲーム（INFINITAS / pop'n music / 太鼓の達人の出力ディレクトリ、
/// SOUND VOLTEX の SDVX Helper フォルダ）のタブ用 ViewModel。
/// 「参照... でフォルダを選ぶ」という UI がそのまま共通なのでここに寄せている。
/// </summary>
public abstract class DirectoryWatchSettingsViewModel : GameFormatSettingsViewModel
{
    private readonly IDialogService? _dialog;
    private readonly string _browseDialogTitle;

    private string _watchDirectory;

    protected DirectoryWatchSettingsViewModel(
        GameId game,
        string? timestampFormat,
        string? watchDirectory,
        string browseDialogTitle,
        IDialogService? dialog)
        : base(game, timestampFormat)
    {
        _watchDirectory = watchDirectory ?? string.Empty;
        _browseDialogTitle = browseDialogTitle;
        _dialog = dialog;

        BrowseWatchDirectoryCommand = new RelayCommand(ExecuteBrowseWatchDirectory, () => _dialog is not null);
    }

    /// <summary>ゲーム検知に使う外部ツールの出力ディレクトリ。</summary>
    public string WatchDirectory
    {
        get => _watchDirectory;
        set
        {
            if (SetField(ref _watchDirectory, value ?? string.Empty))
                OnWatchDirectoryChanged();
        }
    }

    /// <summary>フォルダに連動する派生プロパティを持つ派生クラス向けのフック。</summary>
    protected virtual void OnWatchDirectoryChanged() { }

    public RelayCommand BrowseWatchDirectoryCommand { get; }

    private void ExecuteBrowseWatchDirectory()
    {
        if (_dialog is null) return;
        var picked = _dialog.ShowFolderBrowserDialog(_browseDialogTitle, _watchDirectory);
        if (!string.IsNullOrEmpty(picked))
            WatchDirectory = picked;
    }
}
