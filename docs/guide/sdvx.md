# SOUND VOLTEX の設定

[README に戻る](../../README.md)

[SDVX Helper](https://github.com/dj-kata/sdvx_helper) の v2 系を使います。v1 系（`out/history_cursong.xml` を書き出す版）には対応していません。

SDVX Helper と本アプリは、同じ PC で動かしてください。SDVX Helper は、同じ PC からの接続しか受け付けません。

## 手順

1. SDVX Helper の設定で、「WebSocketデータ配信ポート」を確かめます（既定は 8767）
2. 本アプリの設定の「SOUND VOLTEX」タブで、「SDVX Helper の接続先」のポートに同じ値を入れます。ホストは `127.0.0.1` のままにします
3. 「SDVX Helper のフォルダ」に、`sdvx_helper.exe` があるフォルダを指定します

## フォルダも指定してください

本アプリは、SDVX Helper のログ（`log\sdvx_helper.log`）からプレイ画面に入った時刻を読み取り、プレイの開始として記録します。リザルト画面からのリトライも、これで記録されます。

フォルダを指定しないと、曲決定画面だけを手がかりに記録します。リトライは記録されず、曲決定画面を検知できなかったプレイも抜けます。

## そのほかの注意

- 成績は、SDVX Helper がリザルトを登録した時点で付きます
- 既定のポート 8767 は、打鍵カウンタと同じです。両方を常駐させる場合は、どちらかのポートを変えてください
- ホストを変えられるのは、ポートフォワードなどを使う場合のためです

## SOUND VOLTEX で使える識別子

`$score`、`$score_short`、`$ex_score`、`$grade`、`$clear_lamp` が使えます。値の一覧は[書式と識別子](format.md#sound-voltex)にあります。
