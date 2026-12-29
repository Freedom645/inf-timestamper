<div align="center">
  <img src="./images/INF-TIMESTAMPER.png" alt="アプリアイコン" width="100">
</div>

<h1 align="center">INF-TIMESTAMPER</h1>
<p align="center">- 音楽ゲーム配信のタイムスタンプ自動記録ツール -</p>

<div align="center">

[![Release](https://img.shields.io/github/v/release/Freedom645/inf-timestamper)](https://github.com/Freedom645/inf-timestamper/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Freedom645/inf-timestamper/total)](https://github.com/Freedom645/inf-timestamper/releases)
[![License](https://img.shields.io/github/license/Freedom645/inf-timestamper)](https://github.com/Freedom645/inf-timestamper/blob/main/LICENSE)

</div>

音楽ゲーム配信の YouTube アーカイブ向けに、**チャプター用タイムスタンプを自動生成する Windows アプリ**です。

配信中にプレイした楽曲を自動で記録し、YouTube の概要欄にそのまま貼れる形式でクリップボードへコピーできます。

```
00:00:15 GIGA RAID [SPH 10] (AAA, FC)
00:02:41 Breakin' Rules [SPA 11] (AA, EX-HARD)
00:05:03 ACTØ [SPN 6] (D, FAILED)
```

## 対応ゲーム

| ゲーム | プレイ検知に使う外部ツール |
| --- | --- |
| コナステ版 beatmania IIDX INFINITAS | [Reflux](https://github.com/olji/Reflux) または [打鍵カウンタ](https://github.com/dj-kata/inf_daken_counter_obsw)（設定で選択。打鍵カウンタは取得方法を 2 つから選べます） |
| pop'n music | 別途トラッカーが必要（下記） |
| SOUND VOLTEX | [SDVX Helper](https://github.com/dj-kata/sdvx_helper) v2 系 |
| 太鼓の達人 ドンダフルフェスティバル（Steam 版） | [Donderfolio](https://github.com/Freedom645/Donderfolio) |

**1 配信 = 1 ゲーム**です。記録対象はメインウィンドウのゲーム選択で切り替えます（記録開始前のみ変更可能）。

### pop'n music について

pop'n のプレイ検知には、次の 2 ファイルを出力する外部トラッカーを別途用意する必要があります。**本アプリには含まれません。**

| ファイル | 内容 |
| --- | --- |
| `state.txt` | 画面状態を 1 行で出力（`選曲画面` / `プレイ中` / `プレイ終了` / `待機`） |
| `result.json` | プレイリザルト。`music`（`title` / `sheet` / `level`）、`rank_name`、`medal_name`、`score`、`judge.bad`、検知時刻 `time` を含む |

`result.json` はリザルト画面の表示から数秒遅れて書かれても構いません。本アプリは `state.txt` が `プレイ中` に変わった時刻をプレイ開始として記録し、その後 `result.json` が書き換わった時点で成績を紐づけます。書き出しは一時ファイル経由の置き換え（アトミック）を想定しています。

### INFINITAS で打鍵カウンタを使う場合

打鍵カウンタからの取得方法は 2 つあり、環境に合わせて選べます。

| | 打鍵カウンタ | 打鍵カウンタ（ローカルAPI） |
| --- | --- | --- |
| 打鍵カウンタのバージョン | 問わない（3.0.22 で確認） | 3.10.1 以降 |
| 打鍵カウンタ側の設定 | 不要 | 「ローカルAPIを有効にする」が必要 |
| 打鍵カウンタを別 PC で動かす構成 | 使える | 使えない（同じ PC からしか接続できない） |
| リストに追加されるタイミング | プレイ終了時（開始時刻をさかのぼって記録） | プレイ開始時 |
| 開始時刻 | 選曲・曲決定の時刻から推定 | プレイ画面に入った時刻 |

#### 打鍵カウンタ（ローカルAPI）

1. 打鍵カウンタの「ファイル」→「基本設定」→「基本設定」タブの「開発者向けAPI」で、「ローカルAPIを有効にする」にチェックを入れます
2. INFINITAS タブの「プレイの検知元」を `打鍵カウンタ（ローカルAPI）` にし、「APIポート」（既定 8769）と同じ値を入れます

#### 打鍵カウンタ（データ配信）

INFINITAS タブの「プレイの検知元」を `打鍵カウンタ` にすると、Reflux の代わりに**打鍵カウンタのデータ配信 WebSocket**（既定 `ws://127.0.0.1:8767`）を購読します。

- 打鍵カウンタ側の WebSocket のポートを確認し、INFINITAS タブに同じ値を入れてください。打鍵カウンタを別の PC（ゲーム PC など）で動かしている場合は、その PC の IP アドレスを指定できます
- 既定ポート 8767 は SDVX Helper と同じです。両方を常駐させる場合はどちらかのポートを変えてください
- 打鍵カウンタはプレイ開始を直接知らせないため、**プレイが終わった時点で開始時刻をさかのぼって記録します。** タイムスタンプがリストに増えるのはプレイ終了時です（時刻は曲決定〜ロード中あたり。Reflux より数秒早めになります）
- Reflux では拾えない**クイックリトライも 1 回ずつ記録されます**（途中のアテンプトは曲情報だけで、成績は最後のアテンプトに付きます）

### SOUND VOLTEX について

SDVX だけはファイル監視ではなく、**SDVX Helper のデータ配信 WebSocket**（既定 `ws://127.0.0.1:8767`）を購読します。SDVX Helper は v2 系でファイル出力をやめて WebSocket 配信へ移行したためです。**v1 系（`out/history_cursong.xml` を出力する版）には対応していません。**

- SDVX Helper 側で「WebSocketデータ配信ポート」を確認し、本アプリの SOUND VOLTEX タブに同じ値を入れてください
- 配信サーバは localhost にしか待ち受けないため、SDVX Helper と本アプリは同じ PC で動かす必要があります（ホスト欄は既定の `127.0.0.1` のままにしてください。ポートフォワード等を挟む場合のために変更できるようにしてあります）
- **SDVX Helper のフォルダ（`sdvx_helper.exe` がある場所）も指定してください。** SDVX Helper のログ（`log\sdvx_helper.log`）からプレイ画面に入った時刻を拾い、これをプレイ開始として記録します。リザルト画面からのリトライもこれで記録されます。未指定の場合は曲決定画面の検知だけになり、リトライは記録されず、曲決定画面を取りこぼすと記録が抜けます
- SDVX Helper がリザルトを登録した時点で成績を紐づけます

### 太鼓の達人について

太鼓の達人のプレイ検知には [Donderfolio](https://github.com/Freedom645/Donderfolio) を使います。**本アプリには含まれない**ので、別途ダウンロードしてください。

- 太鼓の達人タブに、Donderfolio のフォルダ（`Donderfolio.exe` がある場所）を指定してください。中の `data` フォルダを自動で監視します。Donderfolio の設定で保存先フォルダを変えている場合は、その保存先フォルダを指定してください
- 実際に監視するフォルダは、設定画面の「監視するフォルダ」で確認できます
- 遊ぶ前に、Donderfolio で「開始」を押しておいてください

本アプリが読むのは次のファイルです。同じ形のファイルを書き出すツールなら、Donderfolio 以外でも使えます。その場合は、ファイルが書き出されるフォルダを指定してください。

| ファイル | 内容 |
| --- | --- |
| `state.txt` | 画面状態を 1 語で出力（`選曲画面` / `プレイ中` / `プレイ終了` / `待機`。pop'n と同じ 4 語） |
| `result.json` | 最新の 1 プレイ。`music`（`title` / `star`）、`course`（難易度）、`play`（このプレイの `score` / `bad`（不可）/ `crown`）、検知時刻 `time` を含む |
| `playing.json`（任意） | 演奏を始めた譜面。`result.json` と同じ形で `play` が無いもの。`state.txt` が `プレイ中` になる前に書かれる |

- `state.txt` が `プレイ中` に変わった時刻をプレイ開始として記録し、`result.json` が書き換わった時点で成績を紐づけます。`result.json` は `プレイ終了` になる前に書かれても構いません（演奏の終わり際に書かれる想定）
- `playing.json` があれば、プレイ開始の時点で曲名を記録します（難易度・★は、ファイルに入っていればあわせて記録します。Donderfolio では `result.json` から取ります）。途中でやめたプレイ（「曲を最初から」「選曲にもどる」）は `result.json` が書かれないため、曲名はここからしか取れません。無ければ従来どおり `result.json` が来るまで空です
- このプレイの成績が無い場合（`play` が `null`）は、曲名・難易度・★だけを記録し、スコア・王冠・不可数は空になります
- 自己ベスト（`best_before` / `best_after` など）は取り込みません。記録されるのはそのプレイの成績です

## 仕組み

- **配信の開始・終了**は OBS WebSocket から受け取ります。「記録中」へ遷移した時刻がタイムスタンプの基準（`00:00:00`）になります
- **プレイの開始・リザルト**は、上記の外部ツールが書き出すファイルの監視か、外部ツールのデータ配信 WebSocket の購読で取得します。本アプリ自身は画面キャプチャや OCR を行いません
- 記録は 1 配信 1 ファイルの JSON として自動バックアップされます（書き込み中にクラッシュしても壊れないアトミック保存）

OBS に繋がらない場合や、外部ツールを使わない場合でも、「強制開始」で手動記録に切り替えられます。

## 動作環境

- Windows 10 バージョン 2004（May 2020 Update）以降 / Windows 11、x64
- OBS Studio 28 以降（WebSocket サーバーが標準搭載されたバージョン）
- .NET ランタイムのインストールは不要です（self-contained な単一 exe）

## インストール

[Releases](https://github.com/Freedom645/inf-timestamper/releases) から `InfTimestamper-win-Setup.exe` をダウンロードして実行してください。

以降のバージョンアップは、起動時の自動チェックからアプリ内で更新できます（設定でオフにできます）。

> [!NOTE]
> **起動時に「WindowsによってPCが保護されました」と表示されます。**
>
> 個人開発の無償ツールのため、コード署名証明書（年数万円）を取得していません。署名されていない実行ファイルは、ダウンロード数が一定に達するまで Windows SmartScreen が警告を出します。
>
> インストールを続けるには、警告画面の **「詳細情報」→「実行」** を選択してください。
>
> ソースコードはすべてこのリポジトリで公開しています。内容が気になる場合は、[Releases](https://github.com/Freedom645/inf-timestamper/releases) から `InfTimestamper-win-Portable.zip`（インストール不要の展開配置版）を使うか、ご自身でビルドしてください。

インストーラを使わず展開して使いたい場合は `InfTimestamper-win-Portable.zip` を利用できます。ただし**アプリ内の自動アップデートは動かない**ため、更新のたびに手動で入れ替える必要があります。

## 使い方

### 基本の流れ

どのツールをどの順に操作するかは次のとおりです。

```mermaid
flowchart TD
    TRK["プレイ検知ツール<br/>起動する（Reflux / 打鍵カウンタ / pop'n トラッカー / SDVX Helper / Donderfolio）"]
    APP1["INF-TIMESTAMPER<br/>起動して記録するゲームを選択"]
    APP2["INF-TIMESTAMPER<br/>「開始」をクリック"]
    OBS1["OBS Studio<br/>配信を開始"]
    GAME["ゲーム<br/>プレイする（タイムスタンプが自動で増える）"]
    OBS2["OBS Studio<br/>配信を終了"]
    APP3["INF-TIMESTAMPER<br/>「コピー」をクリック"]
    YT["YouTube<br/>アーカイブの概要欄に貼り付け"]

    APP1 --> APP2
    APP2 --> OBS1
    OBS1 --> GAME
    TRK --> GAME
    GAME --> OBS2
    OBS2 --> APP3
    APP3 --> YT

    classDef app fill:#4a6cf7,stroke:#2b47b8,color:#ffffff
    classDef ext fill:#3a3a3a,stroke:#6a6a6a,color:#ffffff
    class APP1,APP2,APP3 app
    class TRK,OBS1,OBS2,GAME,YT ext
```

プレイ検知ツールは本アプリより先でも後でも構いませんが、**プレイを始める前には起動しておいてください**。プレイ中の検知はこのツールの出力頼みです。

OBS を使わない場合は、「開始」のあとに続けて「強制開始」を押すとその場で記録が始まります。記録を締めるときは「記録停止」です。

### 1. 事前準備

**OBS 側**
「ツール」→「WebSocket サーバー設定」でサーバーを有効にし、ポートとパスワードを控えます。

**ゲーム側**
プレイ検知に使う外部ツールを起動し、その出力先フォルダを控えます。

- INFINITAS: Reflux が `playstate.txt` / `title.txt` / `level.txt` / `latest.json` を出力するフォルダ。打鍵カウンタを使う場合は、打鍵カウンタを動かしている PC の IP アドレスと WebSocket のポート（既定 8767）。ローカル API を使う場合は「APIポート」（既定 8769）
- pop'n music: トラッカーが `state.txt` / `result.json` を出力するフォルダ
- SOUND VOLTEX: SDVX Helper の「WebSocketデータ配信ポート」（既定 8767）と、SDVX Helper のフォルダ
- 太鼓の達人: Donderfolio のフォルダ（保存先を変えている場合は、その保存先フォルダ）

### 2. 設定

「ファイル」→「設定...」から、

- **配信ソフト連携タブ**: OBS のホスト・ポート・パスワードを入力し、「接続テスト」で疎通を確認します
- **INFINITAS タブ**: プレイの検知元（Reflux / 打鍵カウンタ / 打鍵カウンタ（ローカルAPI））を選び、Reflux の出力フォルダか打鍵カウンタの接続先を指定して、タイムスタンプの書式を決めます
- **pop'n music タブ**: トラッカーの出力フォルダを指定し、タイムスタンプの書式を決めます
- **SOUND VOLTEX タブ**: SDVX Helper の接続先（ホスト・ポート）とフォルダを指定し、タイムスタンプの書式を決めます
- **太鼓の達人タブ**: Donderfolio のフォルダを指定し、タイムスタンプの書式を決めます（既定は `$timestamp $title [$diff_l ★$level] ($score, $crown)`）

### 3. 記録

1. メインウィンドウでゲームを選択します
2. 「開始」を押すと `配信開始待ち` になります
3. OBS で配信を開始すると自動で `記録中` へ移ります（OBS を使わない場合は「強制開始」）
4. プレイするたびにタイムスタンプが増えていきます
5. 配信を終了すると `記録終了` になります
6. 「コピー」でリスト全体をクリップボードへコピーし、YouTube の概要欄に貼り付けます

時刻がずれた場合は、配信開始時間やタイムスタンプを右クリック →「日時を編集...」から 1 秒 / 10 秒 / 1 分単位で補正できます。

## 状態と操作

アプリは 4 つの状態を持ち、**記録操作ボタン 1 つが状態に応じて役割を変えます**。今どの状態にいるかはメインウィンドウの「状態」に表示されます。

| 状態 | 記録操作ボタン | 隣のボタン | 何が起きているか |
| --- | --- | --- | --- |
| 初期状態 | 開始 | リセット（押せない） | 何も記録していない。ゲーム選択を変更できるのはこの状態だけ |
| 配信開始待ち | 強制開始 | **停止** | OBS に接続し、配信が始まるのを待っている |
| 記録中 | 記録停止 | リセット（押せない） | プレイを検知してタイムスタンプを追加していく |
| 記録終了 | 記録再開 | リセット | 記録を締めた状態。コピー・保存ができる |

「開始」を押したあとで待機をやめたくなったら、`配信開始待ち` の間だけ**隣のボタンが「停止」に変わる**のでそれを押してください。`初期状態` に戻り、OBS との接続も解除されます。

**`記録中` に入った時刻がタイムスタンプの基準**（`00:00:00`）になります。その中で、プレイ開始を検知するたびに新しいタイムスタンプが 1 行増え、リザルトを検知するとその行に成績が書き足されます。

OBS が一時的に切断されても `記録中` のままで、自動的に再接続します（状態表示に試行回数が出ます）。`記録終了` へ移るのは「記録停止」を押したときと、配信が実際に終了していたことが分かったときだけです。

## タイムスタンプの書式

書式は設定画面で自由に組み立てられます。`$` から始まる識別子が実際の値に置き換わります。検知できなかった項目は空文字列になります。

入力欄で `$` を打つと候補が出ます。`$` に続けて文字を打つと絞り込まれ、↑↓ で選んで Enter（または Tab）で確定、Esc で閉じます。セレクトボックスと候補一覧はどちらも「論理名 ($識別子)」で表示されます。

**共通**（ゲームが変わっても意味が同じもの）

| 識別子 | 内容 |
| --- | --- |
| `$timestamp` | 配信開始からの経過時間（`hh:mm:ss`） |
| `$title` | 楽曲名 |
| `$level` | 譜面のレベル |
| `$diff_l` | 難易度（正式名） |
| `$diff_s` | 難易度（略式表記） |

**INFINITAS 固有**

| 識別子 | 内容 |
| --- | --- |
| `$dj_level` | DJ レベル（AAA〜F） |
| `$lamp` | クリアランプ（FAILED / A-EASY / EASY / NORMAL / HARD / EX-HARD / FC） |
| `$ex_score` | EX スコア |
| `$miss_count` | ミスカウント（BAD + POOR） |

**pop'n music 固有**

| 識別子 | 内容 |
| --- | --- |
| `$rank` | クリアランク（S / AAA / AA / A / B / C / D / E） |
| `$medal` | クリアメダル（青丸〜金星） |
| `$score` | スコア（0〜100000） |
| `$bad` | BAD 数 |

**SOUND VOLTEX 固有**

| 識別子 | 内容 |
| --- | --- |
| `$grade` | グレード（S / AAA+ / AAA / AA+ / AA / A+ / A / B / C / D） |
| `$clear_lamp` | クリアランプ（PLAYED / COMP / EXC-COMP / MAXXIVE / UC / PUC） |
| `$score_short` | スコアの千点表記（`$score` ÷ 1000） |

**太鼓の達人 固有**

| 識別子 | 内容 |
| --- | --- |
| `$crown` | このプレイの王冠（未クリア / クリア / フルコンボ / ドンダフル） |

太鼓の達人では、`$level` は★（1〜10）、`$diff_l` は `かんたん` / `ふつう` / `むずかしい` / `おに` / `おに(裏)`、`$diff_s` は `EASY` / `NORMAL` / `HARD` / `ONI` / `URA` になります。

**複数ゲームで使えるもの**

| 識別子 | 内容 |
| --- | --- |
| `$score` | スコア（pop'n: 0〜100000 / SDVX: 0〜10,000,000 / 太鼓: このプレイの点数） |
| `$ex_score` | EX スコア（INFINITAS / SDVX） |
| `$bad` | BAD 数（pop'n）/ 不可数（太鼓）。どちらもコンボが切れる唯一の判定 |

クリアランプやランクのように体系そのものが違う項目は、ゲームごとに識別子を分けています。書式はゲームごとに別々に保存されます。

## 保存されるデータ

| 対象 | 場所 |
| --- | --- |
| 記録のバックアップ | `%APPDATA%\inf-timestamper\backups\`（設定で変更可） |
| 設定 | `%APPDATA%\inf-timestamper\settings.json` |
| ログ | exe と同じフォルダの `logs\app_yyyyMMdd.log`（7 日で自動削除） |

記録は配信開始時・プレイ追加時・編集時・配信終了時などに自動保存されます。アプリが異常終了しても、次回起動時に未完了の記録を検出して読み込み直せます。

## 開発

```powershell
dotnet build InfTimestamper.sln     # 警告 0 を維持する
dotnet test InfTimestamper.sln      # xUnit
dotnet run --project src/InfTimestamper -- --log-level=Debug
```

| ドキュメント | 内容 |
| --- | --- |
| [`docs/要件.md`](docs/要件.md) | 仕様の正本（UI・データ仕様・データ取得仕様） |
| [`docs/実装計画.md`](docs/実装計画.md) | フェーズ別の進捗と設計判断の記録 |
| [`docs/release.md`](docs/release.md) | publish → vpk pack → GitHub Releases の手順 |
| [`CLAUDE.md`](CLAUDE.md) | コードベースの構造メモ |

### 対応ゲームを増やすには

ゲーム固有の処理は `src/InfTimestamper.Core/Games/` の抽象に寄せてあります。追加時に触るのは次の 4 箇所です。

1. `Models/GameId` — enum とシリアライズ表記
2. `Games/GameCatalog` — 表示名・使える識別子・プレビュー用データ・検知元（`PlaySources`）
3. `Games/PlaySourceId` と `IPlayWatcher` の実装、リザルト → 識別子の変換を行う FieldMapper（ファイル監視でも WebSocket でも構いません）
4. 設定ダイアログのタブと `AppSettings` のゲーム別セクション（`PlaySourceFor` / `WatchTargetFor`）

同じゲームに検知元を足すだけなら（INFINITAS の打鍵カウンタのように）、1 は不要です。

## 経緯

本アプリは Python 実装（v0.6.1 まで公開）を C# / .NET 8 / WPF で全面的に書き直したものです。Python 版は `v0.6.1` タグに保存されています。**v0.x で作成したデータは v1.0 では読み込めません。**

当初は OBS のスクリーンショットに対する画像認識と OCR でプレイ内容を取得していましたが、装飾フォントに対する OCR の精度が上げられず、外部ツールのファイル監視方式へ切り替えました。画像認識まわりの実装は使われなくなったため削除しています（履歴は `v1.0.0` 以前のコミットに残っています）。

## ライセンス

[MIT License](LICENSE)
