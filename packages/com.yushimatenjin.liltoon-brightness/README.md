# VRC lilToon Brightness (`com.yushimatenjin.liltoon-brightness`)

VRChat アバターの lilToon マテリアルの明るさ（下限・上限・モノクロ照明・Unlit化）を **0〜100%** で一括調整し、VRChat 内でリアルタイムに調整できるラジアルメニューを Modular Avatar / NDMF で非破壊組み込みする VPM パッケージです。

- **VPM URL**: `https://yushimatenjin.github.io/vpm/index.json`

## 主な機能

- **Unity エディタ 0〜100% 一括調整**: アバター内の全 lilToon マテリアルの `_LightMinLimit`（明るさ下限）、`_LightMaxLimit`（明るさ上限）、`_MonochromeLighting`（モノクロ照明）、`_AsUnlit`（Unlit化）をスライダーで一括調整（Undo 対応）
- **4種のワンクリックプリセット**: 標準（5% / 100%）、暗所・チル向け（25% / 95%）、白飛び防止（10% / 80%）、撮影くっきり（15% / 95%）
- **VRChat 内リアルタイム調整（非破壊 NDMF）**: Expression Menu に 0〜100% の Radial Puppet を自動生成し、暗いワールドでの黒潰れや明るいワールドでの白飛びを VRChat 内で即座に補正
- **柔軟なカスタマイズ**: 顔マテリアル（Face）除外、非表示衣装（トグル対象）対応、パラメータ保存（Saved）、ローカル専用モード（Synced 0 bit）に対応

## 導入方法

1. VCC に `https://yushimatenjin.github.io/vpm/index.json` を追加し、`VRC lilToon Brightness` をインストールします。
2. Unity メニューの `Tools > yushimatenjin > VRC lilToon Brightness > 明るさ調整 & セットアップ` を開きます。
3. スライダーでマテリアルを調整するか、「アバター直下にセットアップ (非破壊)」を押して VRChat 用メニューを追加します。

## License

MIT License
