namespace InfTimestamper.Core.Taiko;

/// <summary>
/// 設定で選んだフォルダから、実際に監視するフォルダを決める（issue #15）。
/// Donderfolio はアプリのフォルダの中の <c>data</c> に書き出すが、アプリのフォルダのほうを選んでも動くようにする。
/// </summary>
/// <param name="Path">監視するフォルダ。未指定なら空文字列。</param>
/// <param name="IsRecognized">出力ファイルか Donderfolio 本体を確認できたか。未指定なら false。</param>
public sealed record DonderfolioDirectory(string Path, bool IsRecognized)
{
    public const string DataDirectoryName = "data";
    public const string ExecutableName = "Donderfolio.exe";

    public static DonderfolioDirectory Resolve(string? selected)
    {
        if (string.IsNullOrWhiteSpace(selected)) return new(string.Empty, false);

        var directory = selected.Trim();
        if (HasOutput(directory)) return new(directory, true);

        var data = System.IO.Path.Combine(directory, DataDirectoryName);
        if (HasOutput(data)
            || (File.Exists(System.IO.Path.Combine(directory, ExecutableName)) && Directory.Exists(data)))
        {
            return new(data, true);
        }

        return new(directory, false);
    }

    private static bool HasOutput(string directory)
        => File.Exists(System.IO.Path.Combine(directory, TaikoPlayWatcher.StateFileName))
           || File.Exists(System.IO.Path.Combine(directory, TaikoPlayWatcher.ResultFileName));
}
