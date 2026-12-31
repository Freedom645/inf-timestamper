<div align="center">
  <img src="./images/INF-TIMESTAMPER.png" alt="INF-TIMESTAMPER のロゴ" width="100">
</div>

<h1 align="center">INF-TIMESTAMPER</h1>
<p align="center">- 音楽ゲーム配信のタイムスタンプ自動記録ツール -</p>

<div align="center">

[![Release](https://img.shields.io/github/v/release/Freedom645/inf-timestamper)](https://github.com/Freedom645/inf-timestamper/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Freedom645/inf-timestamper/total)](https://github.com/Freedom645/inf-timestamper/releases)
[![License](https://img.shields.io/github/license/Freedom645/inf-timestamper)](https://github.com/Freedom645/inf-timestamper/blob/main/LICENSE)

</div>

配信中に遊んだ曲と成績を自動で記録し、YouTube の概要欄に貼れるタイムスタンプを作る、無償の Windows アプリです。

<div align="center">
  <img src="./images/main-window.png" alt="メインウィンドウ。配信中に遊んだ曲が、経過時間・難易度・成績つきで並んでいる" width="620">
</div>

配信が終わったら「コピー」を押して、概要欄に貼り付けます。

```
00:00:00 配信開始
00:02:27 Jungle Dance [SPH 7] (AAA, FC)
00:04:49 The 88's Instigation [SPH 9] (AAA, FC)
```

上の画像と例は、DJ レベルとクリアランプも出すように書式を変えたものです。書式は[自由に変えられます](#タイムスタンプの書式)。

## 対応ゲーム

曲の検知には、ゲームごとに次のツールが必要です。本アプリには含まれないので、別途用意してください。

| ゲーム                                          | 必要なツール                                                                                                      | 設定方法                                    |
| ----------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- | ------------------------------------------- |
| beatmania IIDX INFINITAS（コナステ版）          | [打鍵カウンタ](https://github.com/dj-kata/inf_daken_counter_obsw) または [Reflux](https://github.com/olji/Reflux) | [INFINITAS の設定](docs/guide/infinitas.md) |
| SOUND VOLTEX（コナステ版）                      | [SDVX Helper](https://github.com/dj-kata/sdvx_helper) v2 系                                                       | [SOUND VOLTEX の設定](docs/guide/sdvx.md)   |
| 太鼓の達人 ドンダフルフェスティバル（Steam 版） | [Donderfolio](https://github.com/Freedom645/Donderfolio)                                                          | [太鼓の達人の設定](docs/guide/taiko.md)     |
| pop'n music Lively （コナステ版）               | 決まった形のファイルを書き出すトラッカー                                                                          | [pop'n music の設定](docs/guide/popn.md)    |

1 回の配信で記録できるゲームは 1 つです。なお、Reflux は使用を推奨するものではありません。

## インストール

動作環境は次のとおりです。.NET ランタイムのインストールは要りません。

- Windows 10 バージョン 2004 以降、または Windows 11（x64）
- OBS Studio 28 以降（配信の開始と終了を自動で検知する場合）

[リリースページ](https://github.com/Freedom645/inf-timestamper/releases/latest)から、`InfTimestamper-win-Setup.exe` をダウンロードして実行してください。次回以降のバージョンアップは、起動時のチェックによりアプリ内から行えます。

> [!NOTE]
> 起動時に「WindowsによってPCが保護されました」と表示されたら、**「詳細情報」→「実行」** を選んでください。
> 個人開発の無償ツールで、有料のコード署名証明書を取得していないため、Windows が警告を出します。ソースコードはすべてこのリポジトリで公開しています。

インストール不要のポータブル版を使用する場合は、`InfTimestamper-win-Portable.zip` を展開してください。ただし、ポータブル版は自動更新ができないため、更新のたびに手動で入れ替える必要があります。

## 使い方

### 初回設定

1. OBS の「ツール」→「WebSocket サーバー設定」でサーバーを有効にし、ポートとパスワードを控えます
2. 本アプリの「ファイル」→「設定...」→「配信ソフト連携」タブに、控えたポートとパスワードを入力し、「接続テスト」を押して実際に接続できるか試します
3. 配信対象のゲームのタブを設定します。設定内容はゲームごとに違うので、[対応ゲーム](#対応ゲーム)の表の「設定方法」を見てください

### 配信時の手順

1. 曲の検知に使うツールを起動します
2. 本アプリでゲームを選び、「開始」を押します
3. OBS で配信を始めます。記録も自動で始まり、遊んだ曲がリストに増えていきます
4. 配信を終えたら「コピー」を押し、YouTube の概要欄に貼り付けます

OBS を使わない場合は、「開始」のあとに「強制開始」を押すと記録が始まり、「記録停止」で終わります。

タイムスタンプの修正、各ボタンの動き、記録の保存先は[使い方の詳細](docs/guide/usage.md)にあります。

## タイムスタンプの書式

書式は、設定画面のゲームごとのタブで変えられます。`$` で始まる識別子が、実際の値に置き換わります。

| 識別子                | 内容                    |
| --------------------- | ----------------------- |
| `$timestamp`          | 配信開始からの経過時間  |
| `$title`              | 曲名                    |
| `$diff_s` / `$diff_l` | 難易度（略式 / 正式名） |
| `$level`              | レベル                  |

例えば INFINITAS で `$timestamp $title [$diff_s $level] ($dj_level, $lamp)` と設定すると、冒頭の画像のような表記になります。

スコアやクリアランプなどの識別子はゲームごとに異なるため、[書式と識別子の一覧](docs/guide/format.md)をご確認ください。

## トラブルシューティング

| 症状                                   | 確認すること                                                                                                                                                                  |
| -------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 配信を始めても記録が始まらない         | OBS の WebSocket サーバーが有効か、「接続テスト」が成功するか。OBS に接続できないまま配信を始めてしまった場合は、「強制開始」で記録だけ取り、後から配信開始時間を修正できます |
| 「開始」を押す前に配信を始めてしまった | そのまま「開始」を押すと、OBS に接続した時点から記録が始まります。後から配信開始時間を実際の時刻に修正してください                                                            |
| 曲がリストに増えない                   | 検知に必要なツールが起動されているか。設定したフォルダやポートに間違いはないか。[ゲームごとの設定](#対応ゲーム)を見直してください                                             |
| ゲームを変更できない                   | 変更できるのは記録を始める前だけです。記録を終えたあとは「リセット」を押すと変更できます                                                                                      |
| 時刻がずれた                           | リストの行か配信開始時間を右クリックし、「日時を編集...」で修正できます                                                                                                       |
| 記録中にアプリが落ちた                 | 次回起動時に、途中の記録を読み込むか選択できます                                                                                                                              |

もし解決できない場合は、お手数ですが [Issues](https://github.com/Freedom645/inf-timestamper/issues) の作成をお願いします。その際、ログファイルも一緒に添付していただけると助かります。ログの場所は次のとおりです。

- インストール版: `%LOCALAPPDATA%\InfTimestamper\current\logs`（例: `C:\Users\ユーザー名\AppData\Local\InfTimestamper\current\logs`）
- ポータブル版: 展開したフォルダの `current\logs`

> [!WARNING]
> Issues は誰でも閲覧できます。ログには、フォルダのパスに含まれる PC のユーザー名や、接続先の IP アドレスなどが含まれる可能性があります。添付や転記の前に内容を確認し、公開したくない情報は伏せてください。

## 開発者向け

- [開発ガイド](docs/development.md): ビルド方法、検知の仕組み、対応ゲームの増やし方
- [トラッカーの出力ファイル](docs/tracker-files.md): pop'n music のトラッカーを作る場合の仕様

## ライセンス

[MIT License](LICENSE)
