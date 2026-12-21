# VRC Sleep Support (`com.yushimatenjin.vr-sleep`)

VRChat での VR 睡眠を快適にする機能を非破壊で組み込む VPM パッケージです。

- **VPM URL**: `https://yushimatenjin.github.io/vpm/index.json`

## 主な機能

- **移動固定ロック**: Action レイヤーで睡眠中の意図しない移動や位置ズレを防止
- **睡眠アニメーション簡単登録**: 仰向け・横向き・うつ伏せ等の `AnimationClip` をドラッグ＆ドロップするだけで組み込み（最大4スロット）
- **自分だけの明るさ調整（ローカル調光）**: Radial Puppet（0〜100%）で「通常 → 暖色ナイトフィルター → 暗転」まで無段階調整（他者には非表示・Synced 0 bit）

## 導入方法

1. VCC に `https://yushimatenjin.github.io/vpm/index.json` を追加し、`VRC Sleep Support` をインストールします。
2. Unity メニューの `Tools > yushimatenjin > VRC Sleep Support > Setup Wizard` からセットアップします。

## License

MIT License
