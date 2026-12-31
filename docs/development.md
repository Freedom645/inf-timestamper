# 開発ガイド

[README に戻る](../README.md)

## ビルドとテスト

```powershell
dotnet build InfTimestamper.sln     # 警告 0 を維持する
dotnet test InfTimestamper.sln      # xUnit
dotnet run --project src/InfTimestamper -- --log-level=Debug
```

## ドキュメント

| ドキュメント | 内容 |
| --- | --- |
| [要件.md](要件.md) | 仕様の正本（UI・データ仕様・データ取得仕様） |
| [実装計画.md](実装計画.md) | フェーズ別の進捗と設計判断の記録 |
| [release.md](release.md) | publish → vpk pack → GitHub Releases の手順 |
| [tracker-files.md](tracker-files.md) | pop'n music と太鼓の達人のトラッカーが書き出すファイルの仕様 |
| [CLAUDE.md](../CLAUDE.md) | コードベースの構造メモ |

## 検知の仕組み

- 配信の開始と終了は、OBS WebSocket から受け取ります
- プレイの開始とリザルトは、外部ツールが書き出すファイルの監視か、外部ツールの WebSocket の購読で取得します。本アプリは画面キャプチャや OCR を行いません
- 記録は、1 配信 1 ファイルの JSON にアトミックに保存します

| ゲーム | 検知元 | 取得方法 |
| --- | --- | --- |
| INFINITAS | Reflux | ファイル監視 |
| INFINITAS | 打鍵カウンタ | データ配信 WebSocket（既定 `ws://127.0.0.1:8767`） |
| INFINITAS | 打鍵カウンタ（ローカルAPI） | WebSocket（既定 `ws://127.0.0.1:8769/api/v1`） |
| SOUND VOLTEX | SDVX Helper | データ配信 WebSocket（既定 `ws://127.0.0.1:8767`）とログの監視 |
| 太鼓の達人 | Donderfolio | ファイル監視 |
| pop'n music | トラッカー | ファイル監視 |

SDVX Helper は、v2 系でファイルの書き出しをやめて WebSocket 配信に移りました。そのため、本アプリも WebSocket を購読します。

## 対応ゲームを増やすには

ゲームごとの処理は `src/InfTimestamper.Core/Games/` の抽象に寄せてあります。追加するときに変更するのは、次の 4 か所です。

1. `Models/GameId`: enum とシリアライズ表記
2. `Games/GameCatalog`: 表示名、使える識別子、プレビュー用データ、検知元（`PlaySources`）
3. `Games/PlaySourceId` と `IPlayWatcher` の実装、リザルトを識別子に変換する FieldMapper（ファイル監視でも WebSocket でも構いません）
4. 設定ダイアログのタブと、`AppSettings` のゲーム別セクション（`PlaySourceFor` / `WatchTargetFor`）

INFINITAS の打鍵カウンタのように、同じゲームに検知元を足すだけなら、1 は要りません。

識別子は、「そのプレイの得点」のように意味が同じものはゲーム間で共有し、クリアランプやランクのように体系が違うものはゲームごとに分けています。

## 経緯

本アプリは、Python 実装（v0.6.1 まで公開）を C# / .NET 8 / WPF で全面的に書き直したものです。Python 版は `v0.6.1` タグに残っています。v0.x で作ったデータは、v1.0 以降では読み込めません。

当初は、OBS のスクリーンショットの画像認識と OCR でプレイ内容を取得していました。装飾フォントに対する OCR の精度を上げられなかったため、外部ツールのファイルを監視する方式に切り替え、画像認識の実装は削除しました。履歴は `v1.0.0` 以前のコミットに残っています。
