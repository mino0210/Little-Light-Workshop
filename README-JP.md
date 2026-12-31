# 小さな灯りの工房 · CircuitFlow

[🎬 デモ映像](https://www.youtube.com/watch?v=OAAo1_EIiCA&feature=youtu.be) · [🇰🇷 한국어 README](README.md) · [📖 遊び方と開発ノート](Docs/gameplay-JP.md)

[**ブラウザで遊ぶ**](https://small-light-workshop.pages.dev/)　·　[**Android APK**](https://github.com/mino0210/CircuitFlow/releases/download/v1.0.0/Small-Light-Workshop.apk)　·　[リリース情報とチェックサム](https://github.com/mino0210/CircuitFlow/releases/tag/v1.0.0)

回路のタイルを時計回りに回し、すべての電球に灯りをともすパズルゲームです。最初は6×6の小さな盤面から始まり、最終章では10×10に。章をクリアするたびに、修理を終えた品が一つずつ工房に戻ってきます。

| 工房 | チャプター選択 | 回路パズル | クリア画面 |
|:---:|:---:|:---:|:---:|
| ![工房のタイトル画面](Screenshots/Main.png) | ![全5章の一覧](Screenshots/Chapters.png) | ![最初に回すタイルの目印](Screenshots/Play.png) | ![星3つでクリア](Screenshots/Result.png) |

**Unity 6000.3.6f1 · C# · uGUI · Input System · Web / Android · ゲーム内言語は韓国語**

## 制作のきっかけ

ゲームジャムのように、限られた時間で一本のゲームを完成させたいと思い、素材集めからアセット制作、ゲームの実装までを1日で行いました。完成したアプリは、韓国のアプリストア「ONE store（원스토어）」に登録しました。

## 最初の電球をともすまで

1. タイトルに「아무 곳이나 터치하세요」と表示されたら、画面の好きなところをタップします。
2. 一番上の「1장 잊힌 공방」（第1章・忘れられた工房）を選び、左上の「1」をタップします。
3. 丸印のタイルを一度タップすると、左の電源から上の電球まで光が走ります。「다음 회로」（次の回路）で次のステージへ進めます。

全5章、50ステージ。15回以内の回転で星3つ、16〜30回で星2つ、31回以上で星1つです。「되돌리기」（一手戻す）を使っても回転数は減りません。何度挑戦しても、いちばん良い記録が残ります。

## コードの見どころ

| テーマ | 実装のポイント |
|---|---|
| [通電判定](Source/CircuitBoard.cs) | 上下左右の接続口を4ビットで表し、向かい合う接続口を電源から幅優先でたどります。ヒントと違う経路でも、すべての電球が点灯すればクリアです。 |
| [ステージ設計](Source/WorkshopStages.cs) | 完成形を行ごとに16進数で記録し、指定したタイルを回して初期配置を作ります。同じ番号を繰り返すことで回転数を指定できます。 |
| [進行状況とセーブ](Source/WorkshopProgress.cs) | 直近100手を記録します。読み込み時にタイルの形状と盤面のバージョンを確認し、データが破損していればバックアップを試します。 |
| [入力と画面更新](Source/WorkshopGame.cs) | 端末のセーフエリアに盤面を収め、操作後は向きや通電状態が変わったタイルを更新します。 |
| [画面遷移](Source/WorkshopScreens.cs) · [コレクション](Source/WorkshopProp.cs) | 工房と図鑑で背景と小物の配置を共有し、入手状況は表示名に依存しないIDで保存します。 |
| [描画](Source/WorkshopDrawing.cs) · [シェーダー](Source/WorkshopSoftFocus.shader) | uGUIのメッシュで配線や記号を描き、盤面の奥に見える工房にはぼかしをかけています。 |

## 盤面テストの実行

.NET 10 SDKをインストールし、リポジトリのルートで次のコマンドを実行します。Unityや画像素材は不要です。

```sh
dotnet run --project Checks
```

[テストコード](Checks/Program.cs)では、全50ステージの並び順、初期配置と完成形、電源を切り離したときの挙動、全3,300枚のタイルの回転、チュートリアルの最初の一手を確認します。[Unityエディター用の検査](Source/Editor/WorkshopStageCheck.cs)では、端子の重複やヒント経路もチェックします。

## 公開範囲とクレジット

ゲームロジック、画面表示、シェーダー、単体で実行できる盤面テストを公開しています。画像はUnityで `Assets/Scenes/SampleScene.unity` を再生して撮影しました。シーン、原画、音楽、プロジェクト設定は含まれていません。ゲームはWeb版またはAPKで遊べます。どちらも公開用にコードを整理する前のビルドです。

- UI・効果音・光のテクスチャ — [Kenney](https://kenney.nl/assets) · [CC0](https://creativecommons.org/publicdomain/zero/1.0/)
- フォント — [BM Yeonsung](https://github.com/woowabros/Yeonsung)、[Patrick Hand](https://github.com/google/fonts/tree/main/ofl/patrickhand) · [SIL OFL 1.1](Credits/FontLicenses.txt)
