# GCK-Team305-Unity

<div align="center">
	Readme on <br><a href="https://github.com/nhs240037/GCK-Team305-Unity/blob/main/Readme.md">English</a> | 日本語</div>

## 前提条件
- Windows 10, 11
- Unity 6000.0.73f1
- Visual Studio 2022以降(「Unity によるゲーム開発 ツールチェイン」をインストール)
- Git + Git LFS

## セットアップ

- Unity Hubを開く <br>└ プロジェクトタブ <br>└ 追加∨ <br>└ リポジトリから加える
- ソース管理プロバイダー: GitHub
	- リポジトリ: `nhs240037/GCK-Team305-Unity`
- 「…」
- エクスプローラーで表示
- `Setup.bat`を実行
- しばらく待機
- 開く

## 素材サイズポリシー

- このリポジトリにコミットするファイルは、5MiB（5,242,880バイト）以下にしてください。
- 5MiBを超えるファイルは、Git LFSを使用する場合も含めてコミット禁止です。
- `Assets/Project/Resources/PauseAudio/pause_bgm.wav`のみ既存のGit LFS例外です。リポジトリポリシーを更新せずに差し替えないでください。
- 5MiBを超える共有素材は`Assets/ExternalAssets`に配置してください。このローカルフォルダーはGit管理対象外で、`Setup.bat`によって作成されます。
- 外部素材は、`Assets/ExternalAssets`から始まるパス構成のZIPとして共有してください。全メンバーでUnityのGUIDを一致させるため、すべての`.meta`ファイルを含め、プロジェクトを開く前にリポジトリ直下へ展開してください。
- 外部素材のZIP、展開したファイル、およびチーム固有の共有先リンクはコミットしないでください。

## ファイル保存場所ポリシー
|ファイルタイプ|フォルダーパス|
|:--|:--|
|アニメーションクリップ|`Assets/Animation/Clips`|
|アニメーターコントローラー|`Assets/Animation/Controllers`|
|マテリアル|`Assets/Materials`|
|シーン|`Assets/Scenes`|
|スクリプト|`Assets/Project/Scripts`|
|URPグローバルセッティング|`Assets/Settings`|
|ユニバーサルレンダラーデータ|`Assets/Settings`|
|URPアセット|`Assets/Settings`|
|ボリュームプロファイル|`Assets/Settings`|
|シェーダー|`Assets/Shaders`|
|テクスチャ|`Assets/Textures`|

## ゲームプレイパラメータ調整

頻繁に調整するゲームプレイ値は、次の型付きUnityアセットにまとめています。

`Assets/Project/Resources/Data/gameplay_tuning.asset`

`Game.unity`や各ゲームプレイPrefabの値を変更せず、このアセットをInspectorで編集してください。GameObjectなどの参照、入力設定、Tag/Layer、シーン名、ステージ固有の座標は、それぞれのシーンまたはPrefabに残します。

パラメータ調整を依頼する場合は、次の情報を送ってください。

1. ブランチ名
2. `gameplay_tuning.asset`内のセクション名とフィールド名
3. 希望する値・挙動、またはスクリーンショット

編集後は`Tools > Team305 > Validate Gameplay Tuning`を実行してください。必須セクション、値の前後関係、攻撃カーブの保存先、古いPrefab/シーン上書きの残存を確認します。
