# pop'n music の設定

[README に戻る](../../README.md)

pop'n music の記録には、`state.txt` と `result.json` を書き出すトラッカーを、別途用意する必要があります。本アプリには含まれません。ファイルの仕様は[トラッカーの出力ファイル](../tracker-files.md)にあります。

## 手順

1. トラッカーを起動します
2. 本アプリの設定の「pop'n music」タブで、「popn-lively-tracker 出力ディレクトリ」に、トラッカーが `state.txt` と `result.json` を書き出すフォルダを指定します

成績は、リザルト画面が表示されてから数秒遅れて付くことがあります。

## pop'n music で使える識別子

`$rank`、`$medal`、`$score`、`$bad` が使えます。値の一覧は[書式と識別子](format.md#popn-music)にあります。
