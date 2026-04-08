# Bullet-Hell Fishing

釣りミニゲームを、回避・ジャンプ・バリアを使って突破する弾幕アクションに差し替える MOD です。  
通常の釣りバー操作の代わりに、専用のミニゲームで魚を捕まえます。

## 概要

Bullet-Hell Fishing は、Stardew Valley の釣りミニゲームを別のゲーム体験へ置き換える MOD です。  
魚ごとの挙動、弾の出方、コイン、障害物、BGM、難易度などを設定でき、プレイ感を大きく変えられます。

### 主な特徴

- 釣りミニゲームを弾幕アクションへ置き換え
- 左右移動、ジャンプ、バリアを使った操作
- 魚ごとの設定切り替え
- Easy / Normal / Hard / Hell の難易度モード
- 失敗時のリトライ確認
- 既に釣った魚のミニゲームをスキップ可能
- BGM / 効果音音量の個別設定
- デバッグランチャーによるテスト・調整機能
- JSON 定義による挙動カスタマイズ

## 動作要件

- Stardew Valley 1.6 以降
- SMAPI 4.5.0 以降

### 任意

- Generic Mod Config Menu  
  インストールすると、ゲーム内から設定を変更できます。

## 導入方法

1. SMAPI を導入します。
2. Bullet-Hell Fishing をダウンロードします。
3. 展開したフォルダを、Stardew Valley の `Mods` フォルダに入れます。
4. ゲームを起動します。

### 配置例

```text
Mods/
  BulletHellFishing/
    manifest.json
    BulletHellFishing.dll
    i18n/
    Assets/