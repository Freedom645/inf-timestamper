using System.Text.Json;
using InfTimestamper.Core.Taiko;

namespace InfTimestamper.Core.Tests.TestHelpers;

/// <summary>
/// <see cref="TaikoPlayWatcher"/> を FileSystemWatcher のタイミングに依存せず駆動するテストハーネス。
/// 一時ディレクトリに Donderfolio のファイルを書き、<c>ProcessState()</c> /
/// <c>ProcessResult()</c> を直接呼んで遷移を起こす。
/// </summary>
public sealed class TaikoTestHarness : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly TaikoPlayWatcher _watcher;

    public TaikoTestHarness(TaikoPlayWatcher watcher)
    {
        _watcher = watcher;
        _watcher.ConfigureForTest(_dir.Path);
    }

    public string Path => _dir.Path;

    /// <summary>state.txt を任意の値にして状態処理を走らせる。</summary>
    public void SetState(string state)
    {
        Write(TaikoPlayWatcher.StateFileName, state);
        _watcher.ProcessState();
    }

    /// <summary>選曲画面 → プレイ中 の遷移を起こす（プレイ開始）。</summary>
    public void EnterPlay()
    {
        SetState(TaikoPlayWatcher.StateMusicSelect);
        SetState(TaikoPlayWatcher.StatePlaying);
    }

    /// <summary>プレイ中 → プレイ終了 の遷移だけを起こす。</summary>
    public void LeavePlay() => SetState(TaikoPlayWatcher.StatePlayEnded);

    /// <summary>result.json を書き換えて、その検知処理を走らせる。</summary>
    public void WriteResult(TaikoResultJson result)
    {
        Write(TaikoPlayWatcher.ResultFileName, JsonSerializer.Serialize(result));
        _watcher.ProcessResult();
    }

    /// <summary>result.json に任意の生 JSON を書いて検知処理を走らせる。</summary>
    public void WriteRawResult(string json)
    {
        Write(TaikoPlayWatcher.ResultFileName, json);
        _watcher.ProcessResult();
    }

    /// <summary>playing.json に生 JSON を書く（状態処理は走らせない。プレイ開始より先に書く順序を作れる）。</summary>
    public void PutPlaying(string json) => Write(TaikoPlayWatcher.PlayingFileName, json);

    /// <summary>playing.json に生 JSON を書いて、その検知処理を走らせる。</summary>
    public void WritePlaying(string json)
    {
        Write(TaikoPlayWatcher.PlayingFileName, json);
        _watcher.ProcessPlaying();
    }

    private void Write(string name, string content)
        => File.WriteAllText(System.IO.Path.Combine(_dir.Path, name), content);

    public void Dispose() => _dir.Dispose();
}
