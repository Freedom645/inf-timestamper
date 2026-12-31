# 書式と識別子

[README に戻る](../../README.md)

書式は、設定画面のゲームごとのタブの「タイムスタンプフォーマット」で変えられます。`$` で始まる識別子が実際の値に置き換わり、結果はすぐ下のプレビューで確かめられます。書式はゲームごとに別々に保存されます。

既定の書式は次のとおりです。

| ゲーム | 既定の書式 |
| --- | --- |
| INFINITAS / pop'n music / SOUND VOLTEX | `$timestamp $title [$diff_s $level]` |
| 太鼓の達人 | `$timestamp $title [$diff_l ★$level] ($score, $crown)` |

検知できなかった項目は、空文字列になります。

## 識別子の入力

入力欄で `$` を打つと候補が出ます。続けて文字を打つと絞り込めます。↑↓ で選び、Enter か Tab で確定、Esc で閉じます。「識別子」の一覧から選んで「追加」を押しても入力できます。

## 全ゲーム共通

| 識別子 | 内容 |
| --- | --- |
| `$timestamp` | 配信開始からの経過時間（`hh:mm:ss`） |
| `$title` | 曲名 |
| `$level` | 譜面のレベル |
| `$diff_l` | 難易度（正式名） |
| `$diff_s` | 難易度（略式表記） |

## INFINITAS

| 識別子 | 内容 |
| --- | --- |
| `$dj_level` | DJ レベル（AAA〜F） |
| `$lamp` | クリアランプ（FAILED / A-EASY / EASY / NORMAL / HARD / EX-HARD / FC） |
| `$ex_score` | EX スコア |
| `$miss_count` | ミスカウント（BAD + POOR） |

## SOUND VOLTEX

| 識別子 | 内容 |
| --- | --- |
| `$score` | スコア（0〜10,000,000） |
| `$score_short` | スコアの千点表記（`$score` ÷ 1000） |
| `$ex_score` | EX スコア |
| `$grade` | グレード（S / AAA+ / AAA / AA+ / AA / A+ / A / B / C / D） |
| `$clear_lamp` | クリアランプ（PLAYED / COMP / EXC-COMP / MAXXIVE / UC / PUC） |

## 太鼓の達人

| 識別子 | 内容 |
| --- | --- |
| `$score` | このプレイの点数 |
| `$crown` | このプレイの王冠（未クリア / クリア / フルコンボ / ドンダフル） |
| `$bad` | 不可数 |

共通の識別子は、次の値になります。

| 識別子 | 値 |
| --- | --- |
| `$level` | ★の数（1〜10） |
| `$diff_l` | `かんたん` / `ふつう` / `むずかしい` / `おに` / `おに(裏)` |
| `$diff_s` | `EASY` / `NORMAL` / `HARD` / `ONI` / `URA` |

## pop'n music

| 識別子 | 内容 |
| --- | --- |
| `$rank` | クリアランク（S / AAA / AA / A / B / C / D / E） |
| `$medal` | クリアメダル（青丸〜金星） |
| `$score` | スコア（0〜100000） |
| `$bad` | BAD 数 |

## 先頭の「配信開始」の行

リストの先頭には `00:00:00 配信開始` の行が入ります。YouTube のチャプター機能が、0 秒から始まる行を必要とするためです。設定の「基本設定」タブで、文言を変えたり、行をなくしたりできます。
