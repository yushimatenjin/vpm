---
name: vrc-radial-icon-system
description: >-
  VRChatのラジアルメニュー（EXメニュー）向けに、オープンソースアイコン（Lucide / Tabler Icons）と
  Noto Sans JP を組み合わせた高視認性・統一デザインシステムのアイコンセット（SVG / 256x256 PNG /
  Sprite）および実寸ラジアルメニュープレビューを生成するスキル。VRChatアバター・ギミック・
  ツールのメニューアイコンを作成・刷新・統一したいときに使用する。
---

# VRC Radial Icon System

VRChat のラジアルメニュー（8分割円形パイ）で **0.2秒で直感的に判別できる** 統一アイコンセットを、オープンソースのベクターアイコン（Lucide / Tabler）と **Noto Sans JP** から自動生成するためのスキルです。

## 設計原則（VRChat ラジアルメニュー最適化）

1. **ライセンス完全クリーン**:
   - アイコン: **Lucide Icons**（ISC License）または **Tabler Icons**（MIT License）を使用。
   - フォント: **Noto Sans JP**（SIL Open Font License 1.1）を使用。
2. **VRゴーグル越しの高視認性**:
   - 256×256px キャンバス、中心 78% のセーフエリア内に配置。
   - 明所・暗所どちらのワールドでも沈まない **ダークスレート背景 (`#0D1321`) ＋ カテゴリ発光リム ＋ 高輝度グリフ**。
   - アイコンだけでは迷いやすい項目（距離 `1.5m`、比率 `9:16`、カウント `3-2-1`、調光、固定など）は、下部に **Noto Sans JP Bold (700〜800)** の 2〜4文字バッジを併記。
3. **操作種別インジケーター**:
   - `submenu`（右上にミニ矢印）、`radial`（右上にミニダイヤル）、`toggle`（ドット）、`button` を視覚的に区別し、押す前に挙動が分かるようにする。

詳細は [design-system.md](./references/design-system.md) を参照してください。

## 実行手順

1. **マニフェスト JSON を作成**（[examples/photo-guide-icons.json](./examples/photo-guide-icons.json) を参考に、各メニュー項目の `id`, `icon`, `category`, `controlType`, `badge` を定義）。
2. **アイコン生成スクリプトを実行**:
   ```powershell
   node .agents/skills/vrc-radial-icon-system/scripts/generate-icons.mjs `
     --manifest .agents/skills/vrc-radial-icon-system/examples/photo-guide-icons.json `
     --out ./generated-icons
   ```
3. **生成物の確認**:
   - `<out>/svg/*.svg`: 各アイテムの統一ベクターアイコン（256×256 viewBox）
   - `<out>/png/*.png`: `@resvg/resvg-js` がインストールされている場合、256×256 PNG を自動出力
   - `<out>/radial-preview.html`: **VRChat 8分割ラジアルメニュー実寸シミュレーター**（昼/夕景/夜背景切替付き）。ブラウザで開いて視認性とバランスを確認する。
4. **（任意）Lucide 全アイコン & PNG 自動ラスタライズを有効化**:
   ```powershell
   cd .agents/skills/vrc-radial-icon-system/scripts
   npm install
   ```
   これにより `lucide-static`（1,500種以上のOSSアイコン）と `@resvg/resvg-js`（高速SVG→PNG変換）が有効になります。未インストールでもビルトインの VRChat 定番グリフ群で SVG とプレビュー HTML は即座に生成可能です。

## 検証チェックリスト

- [ ] `radial-preview.html` を開き、8分割リング上で全アイコンの輪郭・コントラスト・ラベルが潰れていないか確認した。
- [ ] 明所背景（昼）と暗所背景（夜）の両方でエッジが判別できるか確認した。
- [ ] 同じカテゴリ内で色が統一され、別カテゴリとは一目で区別できるか確認した。
- [ ] Unity へ導入する PNG は `256×256`、`Texture Type: Sprite (2D and UI)` または `Default (GUI)`、`Mip Maps: OFF` で設定した。
