# yushimatenjin VPM Listing Repository (`com.yushimatenjin.vpm`)

`https://github.com/yushimatenjin/vpm` をベースにした、VRChat Creator Companion (VCC) 用の **Public VPM カタログ（listing）リポジトリ** です。

> **Public リポジトリでよいか？**
> はい、**Public リポジトリにするのが必須（公式推奨）** です。VCC は認証なしで `index.json` と GitHub Releases の zip を取得するため、listing リポジトリ（GitHub Pages）とパッケージ本体のリリースは Public で公開します。

## 公開 URL / Add to VCC リンク

- **GitHub Pages (デフォルト)**: `https://yushimatenjin.github.io/vpm/index.json`
- **Add to VCC**: `vcc://vpm/addRepo?url=https%3A%2F%2Fyushimatenjin.github.io%2Fvpm%2Findex.json`
- （任意）独自ドメイン `vpm.faqt.jp` を利用する場合は、`Website/CNAME` を有効化し `source.json` の `url` を `https://vpm.faqt.jp/index.json` に変更してください。

## 公開手順

1. `yushimatenjin/vrc-photo-guide`（パッケージ本体）と `yushimatenjin/vpm`（本カタログ）を **Public** リポジトリとして GitHub に push します。
2. `vrc-photo-guide` で初回タグ（例: `v0.1.0`）を push すると、GitHub Actions が自動で zip と `package.json` を GitHub Releases に公開します（旧バージョンは削除しないでください）。
3. `yushimatenjin/vpm` の **Settings > Pages > Source** を **GitHub Actions** に設定します。
4. Actions タブから **Build and Deploy VPM Listing** を実行すると、`https://yushimatenjin.github.io/vpm/index.json` が公開されます。
