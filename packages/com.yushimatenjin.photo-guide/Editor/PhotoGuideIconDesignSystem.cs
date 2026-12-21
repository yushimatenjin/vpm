using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    public enum IconCategory
    {
        PhotoRecipe,    // 構図レシピ: Optical Cyan
        AvatarControl,  // アバター操作: Soft Violet
        GuideDisplay,   // ガイド設定: Studio Emerald
        ActionShutter,  // 撮影・カウントダウン: Shutter Amber
        VrSleep,        // VR睡眠・調光: Moonlight Indigo
        NeutralOff      // 解除・OFF: Cool Slate
    }

    public enum PhotoGuideIconId
    {
        RootPhotoSleep,
        RecipeGroup,
        RecipeVertical,
        RecipeCloseUp,
        RecipeFullBody,
        RecipeHorizontal,
        Countdown321,
        GuideSettings,
        GridToggle,
        DistanceRing,
        HeightMarker,
        InstructionPlate,
        AvatarControl,
        ExpressionLock,
        ParallelGaze,
        PhysBoneFreeze,
        HandPose,
        SleepGroup,
        SleepMoveLock,
        SleepDimmer,
        SleepPose,
        OffReset
    }

    /// <summary>
    /// 「Optical Finder × Night Mode」統一 Sprite アイコンデザインシステム。
    /// - 解像度: 256×256px (VRChat EX Menu 推奨仕様)
    /// - 形状: 角丸スクワークル暗背景 + カテゴリ発光リム + 均一ストローク SDF ベクターグリフ
    /// - 外部素材依存ゼロ、NDMF ビルド時の自動割り当て & Sprite パック書き出し両対応
    /// </summary>
    public static class PhotoGuideIconDesignSystem
    {
        public const int IconSize = 256;
        private const string ExportFolder = "Assets/VRCPhotoGuide_Icons";

        // === Design Tokens ===
        private static readonly Color BgTop = new Color(0.085f, 0.115f, 0.195f, 1f);
        private static readonly Color BgBottom = new Color(0.045f, 0.062f, 0.115f, 1f);

        public static Color GetCategoryColor(IconCategory category)
        {
            switch (category)
            {
                case IconCategory.PhotoRecipe:   return new Color(0.22f, 0.91f, 1.00f, 1f); // #38E8FF Optical Cyan
                case IconCategory.AvatarControl: return new Color(0.70f, 0.55f, 1.00f, 1f); // #B38CFF Soft Violet
                case IconCategory.GuideDisplay:  return new Color(0.20f, 0.88f, 0.63f, 1f); // #34E0A1 Studio Emerald
                case IconCategory.ActionShutter: return new Color(1.00f, 0.77f, 0.30f, 1f); // #FFC44D Shutter Amber
                case IconCategory.VrSleep:       return new Color(0.55f, 0.61f, 1.00f, 1f); // #8B9CFF Moonlight Indigo
                case IconCategory.NeutralOff:    return new Color(0.62f, 0.68f, 0.78f, 1f); // #9EADC7 Cool Slate
                default:                         return Color.white;
            }
        }

        public static IconCategory GetCategory(PhotoGuideIconId id)
        {
            switch (id)
            {
                case PhotoGuideIconId.RootPhotoSleep:
                case PhotoGuideIconId.RecipeGroup:
                case PhotoGuideIconId.RecipeVertical:
                case PhotoGuideIconId.RecipeCloseUp:
                case PhotoGuideIconId.RecipeFullBody:
                case PhotoGuideIconId.RecipeHorizontal:
                    return IconCategory.PhotoRecipe;

                case PhotoGuideIconId.Countdown321:
                    return IconCategory.ActionShutter;

                case PhotoGuideIconId.GuideSettings:
                case PhotoGuideIconId.GridToggle:
                case PhotoGuideIconId.DistanceRing:
                case PhotoGuideIconId.HeightMarker:
                case PhotoGuideIconId.InstructionPlate:
                    return IconCategory.GuideDisplay;

                case PhotoGuideIconId.AvatarControl:
                case PhotoGuideIconId.ExpressionLock:
                case PhotoGuideIconId.ParallelGaze:
                case PhotoGuideIconId.PhysBoneFreeze:
                case PhotoGuideIconId.HandPose:
                    return IconCategory.AvatarControl;

                case PhotoGuideIconId.SleepGroup:
                case PhotoGuideIconId.SleepMoveLock:
                case PhotoGuideIconId.SleepDimmer:
                case PhotoGuideIconId.SleepPose:
                    return IconCategory.VrSleep;

                default:
                    return IconCategory.NeutralOff;
            }
        }

        /// <summary>
        /// 指定アイコンの 256x256 Texture2D を SDF ベクター描画で生成する（キャッシュ付き）。
        /// </summary>
        public static Texture2D GenerateIconTexture(
            PhotoGuideIconId id,
            Dictionary<PhotoGuideIconId, Texture2D> cache = null,
            List<UnityEngine.Object> generatedAssets = null)
        {
            if (cache != null && cache.TryGetValue(id, out var existing) && existing != null)
            {
                return existing;
            }

            Color accent = GetCategoryColor(GetCategory(id));
            var tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false)
            {
                name = $"PG_Icon_{id}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[IconSize * IconSize];
            float invSize = 1f / IconSize;
            float aa = 2.2f * invSize; // 滑らかなアンチエイリアス幅

            for (int y = 0; y < IconSize; y++)
            {
                float ny = ((y + 0.5f) * invSize) * 2f - 1f; // -1 .. +1
                float gradT = (y + 0.5f) * invSize;

                for (int x = 0; x < IconSize; x++)
                {
                    float nx = ((x + 0.5f) * invSize) * 2f - 1f;
                    Vector2 p = new Vector2(nx, ny);

                    // 1. 統一スクワークル角丸プレート背景
                    float plateD = SdRoundedBox(p, new Vector2(0.86f, 0.86f), 0.24f);
                    float plateAlpha = SmoothStep(aa, -aa, plateD);
                    if (plateAlpha <= 0.001f)
                    {
                        pixels[y * IconSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // ダークスレート縦グラデーション + 上端からの微細カテゴリグロウ
                    Color col = Color.Lerp(BgBottom, BgTop, gradT);
                    float glow = Mathf.Exp(-Vector2.Distance(p, new Vector2(0f, 0.72f)) * 1.9f) * 0.16f;
                    col += accent * glow;

                    // インナー枠線（カテゴリカラー）
                    float borderD = Mathf.Abs(plateD + 0.025f) - 0.014f;
                    float borderMask = SmoothStep(aa, -aa, borderD) * 0.58f;
                    col = Color.Lerp(col, accent, borderMask);

                    // 2. SDF ベクターグリフ本体
                    float glyphD = EvaluateGlyphSdf(id, p);
                    float glyphMask = SmoothStep(aa, -aa, glyphD);
                    float glyphGlow = Mathf.Exp(-Mathf.Max(glyphD, 0f) * 10.5f) * 0.24f;

                    Color glyphColor = Color.Lerp(accent, Color.white, 0.35f);
                    col += accent * glyphGlow;
                    col = Color.Lerp(col, glyphColor, glyphMask);
                    col.a = plateAlpha;

                    pixels[y * IconSize + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            if (cache != null) cache[id] = tex;
            if (generatedAssets != null) generatedAssets.Add(tex);
            return tex;
        }

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Export Sprite Icon Pack", false, 30)]
        public static void ExportSpriteIconPack()
        {
            if (!Directory.Exists(ExportFolder))
            {
                Directory.CreateDirectory(ExportFolder);
            }

            var allIds = (PhotoGuideIconId[])Enum.GetValues(typeof(PhotoGuideIconId));
            int cols = 6;
            int rows = Mathf.CeilToInt(allIds.Length / (float)cols);
            int pad = 16;
            int sheetW = cols * (IconSize + pad) + pad;
            int sheetH = rows * (IconSize + pad) + pad;

            var contactSheet = new Texture2D(sheetW, sheetH, TextureFormat.RGBA32, false);
            var bgFill = new Color32[sheetW * sheetH];
            for (int i = 0; i < bgFill.Length; i++) bgFill[i] = new Color32(14, 18, 28, 255);
            contactSheet.SetPixels32(bgFill);

            for (int idx = 0; idx < allIds.Length; idx++)
            {
                var id = allIds[idx];
                var tex = GenerateIconTexture(id);
                string pngPath = $"{ExportFolder}/Icon_{id}.png";
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());

                // コンタクトシートへ貼り付け
                int c = idx % cols;
                int r = rows - 1 - (idx / cols);
                int ox = pad + c * (IconSize + pad);
                int oy = pad + r * (IconSize + pad);
                contactSheet.SetPixels32(ox, oy, IconSize, IconSize, tex.GetPixels32());

                UnityEngine.Object.DestroyImmediate(tex);
            }

            string sheetPath = $"{ExportFolder}/_IconDesignSystem_ContactSheet.png";
            File.WriteAllBytes(sheetPath, contactSheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(contactSheet);

            AssetDatabase.Refresh();

            // 各PNGを Sprite として一括インポート設定
            foreach (var id in allIds)
            {
                string pngPath = $"{ExportFolder}/Icon_{id}.png";
                var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = IconSize;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }

            EditorUtility.DisplayDialog(
                "VRC Photo Guide — Sprite Design System",
                $"統一デザインシステムの Sprite アイコン {allIds.Length} 種と一覧コンタクトシートを\n{ExportFolder}\nに書き出しました。",
                "OK");
        }

        // =========================================================================
        // SDF Glyph Library (均一ラインウェイト w = 0.042)
        // =========================================================================
        private static float EvaluateGlyphSdf(PhotoGuideIconId id, Vector2 p)
        {
            const float w = 0.042f;
            switch (id)
            {
                case PhotoGuideIconId.RootPhotoSleep:
                {
                    // ファインダー四隅 + 右上の三日月
                    float brackets = SdViewfinderBrackets(p, new Vector2(0.50f, 0.50f), 0.16f, w);
                    float lens = Mathf.Abs(SdCircle(p - new Vector2(-0.04f, -0.04f), 0.22f)) - w * 0.85f;
                    float moon = SdCrescent(p - new Vector2(0.24f, 0.24f), 0.15f, 0.13f, new Vector2(0.08f, 0.05f));
                    return Mathf.Min(Mathf.Min(brackets, lens), moon);
                }

                case PhotoGuideIconId.RecipeGroup:
                case PhotoGuideIconId.GridToggle:
                {
                    float frame = Mathf.Abs(SdRoundedBox(p, new Vector2(0.48f, 0.48f), 0.08f)) - w * 0.85f;
                    float v1 = SdSegment(p, new Vector2(-0.16f, -0.46f), new Vector2(-0.16f, 0.46f)) - w * 0.55f;
                    float v2 = SdSegment(p, new Vector2(0.16f, -0.46f), new Vector2(0.16f, 0.46f)) - w * 0.55f;
                    float h1 = SdSegment(p, new Vector2(-0.46f, -0.16f), new Vector2(0.46f, -0.16f)) - w * 0.55f;
                    float h2 = SdSegment(p, new Vector2(-0.46f, 0.16f), new Vector2(0.46f, 0.16f)) - w * 0.55f;
                    float dot = SdCircle(p - new Vector2(0.16f, 0.16f), 0.085f);
                    return Mathf.Min(frame, Mathf.Min(Mathf.Min(v1, v2), Mathf.Min(Mathf.Min(h1, h2), dot)));
                }

                case PhotoGuideIconId.RecipeVertical:
                {
                    float frame = Mathf.Abs(SdRoundedBox(p, new Vector2(0.32f, 0.52f), 0.07f)) - w * 0.9f;
                    float head = SdCircle(p - new Vector2(0f, 0.15f), 0.11f);
                    float shoulder = Mathf.Abs(SdCircle(p - new Vector2(0f, -0.26f), 0.22f)) - w * 0.85f;
                    shoulder = Mathf.Max(shoulder, -p.y - 0.14f);
                    return Mathf.Min(frame, Mathf.Min(head, shoulder));
                }

                case PhotoGuideIconId.RecipeCloseUp:
                {
                    float brackets = SdViewfinderBrackets(p, new Vector2(0.46f, 0.46f), 0.16f, w);
                    float ring = Mathf.Abs(SdCircle(p, 0.24f)) - w * 0.85f;
                    float center = SdCircle(p, 0.07f);
                    return Mathf.Min(brackets, Mathf.Min(ring, center));
                }

                case PhotoGuideIconId.RecipeFullBody:
                {
                    float frame = Mathf.Abs(SdRoundedBox(p, new Vector2(0.36f, 0.54f), 0.07f)) - w * 0.85f;
                    float head = SdCircle(p - new Vector2(0f, 0.30f), 0.09f);
                    float body = SdSegment(p, new Vector2(0f, 0.18f), new Vector2(0f, -0.12f)) - w * 0.9f;
                    float legL = SdSegment(p, new Vector2(0f, -0.12f), new Vector2(-0.11f, -0.40f)) - w * 0.75f;
                    float legR = SdSegment(p, new Vector2(0f, -0.12f), new Vector2(0.11f, -0.40f)) - w * 0.75f;
                    return Mathf.Min(frame, Mathf.Min(head, Mathf.Min(body, Mathf.Min(legL, legR))));
                }

                case PhotoGuideIconId.RecipeHorizontal:
                {
                    float frame = Mathf.Abs(SdRoundedBox(p, new Vector2(0.54f, 0.34f), 0.07f)) - w * 0.9f;
                    float third = SdSegment(p, new Vector2(-0.18f, -0.32f), new Vector2(-0.18f, 0.32f)) - w * 0.55f;
                    float focus = SdCircle(p - new Vector2(-0.18f, 0.06f), 0.085f);
                    return Mathf.Min(frame, Mathf.Min(third, focus));
                }

                case PhotoGuideIconId.Countdown321:
                {
                    float ring = Mathf.Abs(SdCircle(p, 0.44f)) - w;
                    float topBtn = SdSegment(p, new Vector2(-0.12f, 0.54f), new Vector2(0.12f, 0.54f)) - w * 0.85f;
                    float hand1 = SdSegment(p, Vector2.zero, new Vector2(0f, 0.26f)) - w * 0.85f;
                    float hand2 = SdSegment(p, Vector2.zero, new Vector2(0.20f, 0.08f)) - w * 0.85f;
                    return Mathf.Min(Mathf.Min(ring, topBtn), Mathf.Min(hand1, hand2));
                }

                case PhotoGuideIconId.DistanceRing:
                {
                    float r1 = Mathf.Abs(SdCircle(p, 0.16f)) - w * 0.75f;
                    float r2 = Mathf.Abs(SdCircle(p, 0.33f)) - w * 0.85f;
                    float r3 = Mathf.Abs(SdCircle(p, 0.50f)) - w * 0.75f;
                    float dot = SdCircle(p - new Vector2(0f, 0.33f), 0.075f);
                    return Mathf.Min(Mathf.Min(r1, r2), Mathf.Min(r3, dot));
                }

                case PhotoGuideIconId.HeightMarker:
                {
                    float pole = SdSegment(p, new Vector2(-0.20f, -0.48f), new Vector2(-0.20f, 0.48f)) - w * 0.85f;
                    float t1 = SdSegment(p, new Vector2(-0.20f, 0.22f), new Vector2(0.26f, 0.22f)) - w * 0.9f;
                    float t2 = SdSegment(p, new Vector2(-0.20f, -0.05f), new Vector2(0.06f, -0.05f)) - w * 0.65f;
                    float t3 = SdSegment(p, new Vector2(-0.20f, -0.30f), new Vector2(0.06f, -0.30f)) - w * 0.65f;
                    float cam = SdCircle(p - new Vector2(0.32f, 0.22f), 0.08f);
                    return Mathf.Min(pole, Mathf.Min(Mathf.Min(t1, t2), Mathf.Min(t3, cam)));
                }

                case PhotoGuideIconId.InstructionPlate:
                case PhotoGuideIconId.GuideSettings:
                {
                    float card = Mathf.Abs(SdRoundedBox(p, new Vector2(0.52f, 0.36f), 0.10f)) - w * 0.9f;
                    float l1 = SdSegment(p, new Vector2(-0.32f, 0.12f), new Vector2(0.32f, 0.12f)) - w * 0.75f;
                    float l2 = SdSegment(p, new Vector2(-0.32f, -0.04f), new Vector2(0.18f, -0.04f)) - w * 0.65f;
                    float l3 = SdSegment(p, new Vector2(-0.32f, -0.18f), new Vector2(0.05f, -0.18f)) - w * 0.65f;
                    return Mathf.Min(card, Mathf.Min(l1, Mathf.Min(l2, l3)));
                }

                case PhotoGuideIconId.AvatarControl:
                {
                    float head = Mathf.Abs(SdCircle(p - new Vector2(0f, 0.24f), 0.18f)) - w * 0.9f;
                    float body = Mathf.Abs(SdCircle(p - new Vector2(0f, -0.46f), 0.42f)) - w * 0.9f;
                    body = Mathf.Max(body, -p.y - 0.38f);
                    return Mathf.Min(head, body);
                }

                case PhotoGuideIconId.ExpressionLock:
                {
                    float face = Mathf.Abs(SdCircle(p - new Vector2(-0.08f, 0.04f), 0.36f)) - w * 0.85f;
                    float eyeL = SdCircle(p - new Vector2(-0.20f, 0.14f), 0.045f);
                    float eyeR = SdCircle(p - new Vector2(0.04f, 0.14f), 0.045f);
                    float lockBody = SdRoundedBox(p - new Vector2(0.30f, -0.26f), new Vector2(0.16f, 0.14f), 0.04f);
                    return Mathf.Min(Mathf.Min(face, lockBody), Mathf.Min(eyeL, eyeR));
                }

                case PhotoGuideIconId.ParallelGaze:
                {
                    float eyeL = Mathf.Abs(SdCircle(p - new Vector2(-0.26f, 0.10f), 0.16f)) - w * 0.8f;
                    float eyeR = Mathf.Abs(SdCircle(p - new Vector2(0.26f, 0.10f), 0.16f)) - w * 0.8f;
                    float pupL = SdCircle(p - new Vector2(-0.26f, 0.10f), 0.055f);
                    float pupR = SdCircle(p - new Vector2(0.26f, 0.10f), 0.055f);
                    float rayL = SdSegment(p, new Vector2(-0.26f, -0.14f), new Vector2(-0.26f, -0.44f)) - w * 0.7f;
                    float rayR = SdSegment(p, new Vector2(0.26f, -0.14f), new Vector2(0.26f, -0.44f)) - w * 0.7f;
                    return Mathf.Min(Mathf.Min(eyeL, eyeR), Mathf.Min(Mathf.Min(pupL, pupR), Mathf.Min(rayL, rayR)));
                }

                case PhotoGuideIconId.PhysBoneFreeze:
                {
                    float ring = Mathf.Abs(SdCircle(p, 0.44f)) - w * 0.85f;
                    float barL = SdSegment(p, new Vector2(-0.13f, -0.20f), new Vector2(-0.13f, 0.20f)) - w * 1.1f;
                    float barR = SdSegment(p, new Vector2(0.13f, -0.20f), new Vector2(0.13f, 0.20f)) - w * 1.1f;
                    return Mathf.Min(ring, Mathf.Min(barL, barR));
                }

                case PhotoGuideIconId.HandPose:
                {
                    float palm = SdRoundedBox(p - new Vector2(0f, -0.18f), new Vector2(0.20f, 0.18f), 0.09f);
                    float f1 = SdSegment(p, new Vector2(-0.10f, 0.0f), new Vector2(-0.20f, 0.42f)) - w * 1.05f;
                    float f2 = SdSegment(p, new Vector2(0.10f, 0.0f), new Vector2(0.20f, 0.42f)) - w * 1.05f;
                    return Mathf.Min(palm, Mathf.Min(f1, f2));
                }

                case PhotoGuideIconId.SleepGroup:
                {
                    float moon = SdCrescent(p - new Vector2(-0.04f, -0.02f), 0.40f, 0.34f, new Vector2(0.18f, 0.14f));
                    float star1 = SdCircle(p - new Vector2(0.28f, 0.30f), 0.065f);
                    float star2 = SdCircle(p - new Vector2(0.38f, 0.08f), 0.045f);
                    return Mathf.Min(moon, Mathf.Min(star1, star2));
                }

                case PhotoGuideIconId.SleepMoveLock:
                {
                    float shackle = Mathf.Abs(SdCircle(p - new Vector2(0f, 0.16f), 0.20f)) - w;
                    shackle = Mathf.Max(shackle, -p.y + 0.10f);
                    float body = Mathf.Abs(SdRoundedBox(p - new Vector2(0f, -0.16f), new Vector2(0.32f, 0.26f), 0.08f)) - w;
                    float keyhole = SdCircle(p - new Vector2(0f, -0.16f), 0.07f);
                    return Mathf.Min(Mathf.Min(shackle, body), keyhole);
                }

                case PhotoGuideIconId.SleepDimmer:
                {
                    // 半分塗りつぶされた調光コントラストシンボル
                    float outer = Mathf.Abs(SdCircle(p, 0.42f)) - w;
                    float halfFill = Mathf.Max(SdCircle(p, 0.34f), -p.x);
                    return Mathf.Min(outer, halfFill);
                }

                case PhotoGuideIconId.SleepPose:
                {
                    float bed = SdSegment(p, new Vector2(-0.48f, -0.22f), new Vector2(0.48f, -0.22f)) - w;
                    float pillow = SdRoundedBox(p - new Vector2(-0.30f, -0.06f), new Vector2(0.13f, 0.07f), 0.05f);
                    float body = SdSegment(p, new Vector2(-0.10f, -0.08f), new Vector2(0.40f, -0.08f)) - w * 1.1f;
                    float moon = SdCrescent(p - new Vector2(0.22f, 0.28f), 0.16f, 0.13f, new Vector2(0.08f, 0.06f));
                    return Mathf.Min(Mathf.Min(bed, pillow), Mathf.Min(body, moon));
                }

                case PhotoGuideIconId.OffReset:
                default:
                {
                    float ring = Mathf.Abs(SdCircle(p, 0.36f)) - w;
                    float slash = SdSegment(p, new Vector2(-0.30f, -0.30f), new Vector2(0.30f, 0.30f)) - w;
                    return Mathf.Min(ring, slash);
                }
            }
        }

        private static float SdViewfinderBrackets(Vector2 p, Vector2 b, float len, float w)
        {
            Vector2 ap = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float h = SdSegment(ap, new Vector2(b.x - len, b.y), new Vector2(b.x, b.y)) - w;
            float v = SdSegment(ap, new Vector2(b.x, b.y - len), new Vector2(b.x, b.y)) - w;
            return Mathf.Min(h, v);
        }

        private static float SdCircle(Vector2 p, float r) => p.magnitude - r;

        private static float SdCrescent(Vector2 p, float rOuter, float rCut, Vector2 cutOffset)
        {
            return Mathf.Max(SdCircle(p, rOuter), -SdCircle(p - cutOffset, rCut));
        }

        private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(Vector2.Dot(ba, ba), 1e-5f));
            return (pa - ba * h).magnitude;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
