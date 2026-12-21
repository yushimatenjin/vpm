using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide
{
    public enum AspectRatioMode
    {
        Vertical9x16 = 0,   // おはツイ・縦撮り (9:16)
        Horizontal16x9 = 1, // 横ワイド (16:9)
        Square1x1 = 2       // 正方形 (1:1)
    }

    public enum CameraHeightPreset
    {
        EyeLevel = 0,       // 顔・目線の高さ
        ChestLevel = 1,     // 胸の高さ
        WaistLevel = 2,     // 腰の高さ
        LowAngle = 3,       // ローアングル（膝〜足元）
        HighAngle = 4       // ハイアングル（頭上・俯瞰）
    }

    public enum DistanceTier
    {
        Near08m = 0,        // 0.8m（顔アップ・近接）
        Mid15m = 1,         // 1.5m（バストアップ・座り・日常）
        Far30m = 2          // 3.0m（全身・ツーショット・夕景）
    }

    public enum GridFocusPoint
    {
        Center = 0,
        TopLeft = 1,
        TopRight = 2,
        BottomLeft = 3,
        BottomRight = 4,
        UpperCenter = 5
    }

    public enum ExpressionType
    {
        None = 0,
        Smile = 1,          // 笑顔
        Wink = 2,           // ウインク
        Sleepy = 3,         // 眠そう
        Surprised = 4,      // 驚き
        Blush = 5,          // 照れ・赤面
        Cool = 6            // すまし・クール
    }

    public enum HandPoseType
    {
        Default = 0,
        Peace = 1,          // ピース
        CatPaw = 2,         // 猫手
        Heart = 3,          // ハート
        Open = 4,           // パー
        Fist = 5,           // グー
        Point = 6           // 指差し
    }

    /// <summary>
    /// 1つの「構図レシピ」の定義。
    /// 距離・カメラ高さ・三分割グリッド・指示文・表情・手の形・ポーズを一括で保持する。
    /// </summary>
    [Serializable]
    public class CompositionRecipe
    {
        [Tooltip("レシピID (1〜12)")]
        public int id = 1;

        [Tooltip("メニュー・UIに表示されるレシピ名")]
        public string displayName = "おはツイ縦・バストアップ";

        [Tooltip("EXメニュー用の短い名前")]
        public string shortMenuName = "おはツイ縦";

        [Tooltip("このレシピを有効にするか")]
        public bool enabled = true;

        [Header("構図ガイド設定")]
        public AspectRatioMode aspectRatio = AspectRatioMode.Vertical9x16;
        public DistanceTier distanceTier = DistanceTier.Mid15m;
        public CameraHeightPreset cameraHeight = CameraHeightPreset.EyeLevel;
        public GridFocusPoint focusPoint = GridFocusPoint.UpperCenter;

        [Tooltip("カメラ想定距離の微調整 (m)。0以下なら distanceTier の既定値を使用")]
        public float customDistance = 0f;

        [Tooltip("指示プレートに表示する短い撮影アドバイス（改行可）")]
        [TextArea(2, 4)]
        public string instructionText = "縦(9:16)で撮る\n絞り20-25で背景ぼかし\n顔を上の三分割交点に";

        [Header("アバター操作連動")]
        public ExpressionType recommendedExpression = ExpressionType.Smile;
        public HandPoseType recommendedHandPose = HandPoseType.Peace;
        public bool useParallelGaze = true;
        public bool freezePhysBoneOnCountdown = true;
        public bool enableTwoShotSync = false;

        [Tooltip("任意のポーズアニメーション（自作またはライセンス確認済み素材のみ）")]
        public AnimationClip customPoseClip;

        public float GetTargetDistance()
        {
            if (customDistance > 0.1f) return customDistance;
            switch (distanceTier)
            {
                case DistanceTier.Near08m: return PhotoGuideConstants.DistanceNear;
                case DistanceTier.Mid15m: return PhotoGuideConstants.DistanceMid;
                case DistanceTier.Far30m: return PhotoGuideConstants.DistanceFar;
                default: return PhotoGuideConstants.DistanceMid;
            }
        }

        /// <summary>
        /// アバター身長に対する推奨カメラ高さ (m) を返す。
        /// </summary>
        public float GetCameraHeightMeters(float avatarHeight)
        {
            float h = Mathf.Clamp(avatarHeight, 0.5f, 3.0f);
            switch (cameraHeight)
            {
                case CameraHeightPreset.EyeLevel: return h * 0.88f;
                case CameraHeightPreset.ChestLevel: return h * 0.72f;
                case CameraHeightPreset.WaistLevel: return h * 0.52f;
                case CameraHeightPreset.LowAngle: return h * 0.25f;
                case CameraHeightPreset.HighAngle: return h * 1.18f;
                default: return h * 0.85f;
            }
        }

        /// <summary>
        /// 三分割グリッド板の推奨サイズ (幅, 高さ) を返す。
        /// </summary>
        public Vector2 GetGridDimensions()
        {
            float baseSize = distanceTier == DistanceTier.Near08m ? 0.55f
                           : distanceTier == DistanceTier.Mid15m ? 0.90f
                           : 1.55f;

            switch (aspectRatio)
            {
                case AspectRatioMode.Vertical9x16:
                    return new Vector2(baseSize * (9f / 16f), baseSize);
                case AspectRatioMode.Horizontal16x9:
                    return new Vector2(baseSize, baseSize * (9f / 16f));
                case AspectRatioMode.Square1x1:
                    return new Vector2(baseSize * 0.8f, baseSize * 0.8f);
                default:
                    return new Vector2(baseSize * (9f / 16f), baseSize);
            }
        }
    }

    /// <summary>
    /// 仕様案に基づくMVP 3種および全12種の構図レシピカタログ。
    /// </summary>
    public static class PhotoRecipeCatalog
    {
        public static List<CompositionRecipe> CreateAll12Recipes()
        {
            return new List<CompositionRecipe>
            {
                // === MVP代表3種 ===
                new CompositionRecipe
                {
                    id = 1,
                    displayName = "おはツイ縦・バストアップ",
                    shortMenuName = "01 おはツイ縦",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Vertical9x16,
                    distanceTier = DistanceTier.Mid15m,
                    cameraHeight = CameraHeightPreset.EyeLevel,
                    focusPoint = GridFocusPoint.UpperCenter,
                    instructionText = "縦(9:16)で撮る\n絞り20-25で背景ぼかし\n三分割の上交点に顔を置く",
                    recommendedExpression = ExpressionType.Smile,
                    recommendedHandPose = HandPoseType.Peace,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 2,
                    displayName = "顔アップ寄り",
                    shortMenuName = "02 顔アップ",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Vertical9x16,
                    distanceTier = DistanceTier.Near08m,
                    cameraHeight = CameraHeightPreset.EyeLevel,
                    focusPoint = GridFocusPoint.Center,
                    instructionText = "距離0.8m・平行視線ON\n頬の赤みが映える距離\n少し斜めから撮ると立体感UP",
                    recommendedExpression = ExpressionType.Blush,
                    recommendedHandPose = HandPoseType.CatPaw,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 3,
                    displayName = "全身・余白なし",
                    shortMenuName = "03 全身",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Vertical9x16,
                    distanceTier = DistanceTier.Far30m,
                    cameraHeight = CameraHeightPreset.WaistLevel,
                    focusPoint = GridFocusPoint.Center,
                    instructionText = "頭の上に余白を作らない\nカメラは腰の高さで垂直に\n足先まで枠いっぱいに収める",
                    recommendedExpression = ExpressionType.Smile,
                    recommendedHandPose = HandPoseType.Open,
                    useParallelGaze = false
                },

                // === 拡張9種 ===
                new CompositionRecipe
                {
                    id = 4,
                    displayName = "座り・膝抱え",
                    shortMenuName = "04 座り",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Horizontal16x9,
                    distanceTier = DistanceTier.Mid15m,
                    cameraHeight = CameraHeightPreset.LowAngle,
                    focusPoint = GridFocusPoint.BottomLeft,
                    instructionText = "目線を少し下げる\n横(16:9)で左三分割に配置\n右側に背景の抜けを作る",
                    recommendedExpression = ExpressionType.Cool,
                    recommendedHandPose = HandPoseType.Default,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 5,
                    displayName = "寝転び・上から",
                    shortMenuName = "05 寝転び",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Horizontal16x9,
                    distanceTier = DistanceTier.Near08m,
                    cameraHeight = CameraHeightPreset.HighAngle,
                    focusPoint = GridFocusPoint.Center,
                    instructionText = "真上〜斜め上から俯瞰\n眠そう表情＋髪をPB固定\n暖色ライトのある場所推奨",
                    recommendedExpression = ExpressionType.Sleepy,
                    recommendedHandPose = HandPoseType.Default,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 6,
                    displayName = "ツーショット",
                    shortMenuName = "06 2ショット",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Horizontal16x9,
                    distanceTier = DistanceTier.Far30m,
                    cameraHeight = CameraHeightPreset.ChestLevel,
                    focusPoint = GridFocusPoint.Center,
                    instructionText = "2人の肩が触れる距離で\n3-2-1カウントダウン同期\n左右の三分割線に1人ずつ",
                    recommendedExpression = ExpressionType.Smile,
                    recommendedHandPose = HandPoseType.Heart,
                    useParallelGaze = false,
                    enableTwoShotSync = true
                },
                new CompositionRecipe
                {
                    id = 7,
                    displayName = "逆光・夕景",
                    shortMenuName = "07 逆光夕景",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Horizontal16x9,
                    distanceTier = DistanceTier.Far30m,
                    cameraHeight = CameraHeightPreset.ChestLevel,
                    focusPoint = GridFocusPoint.TopRight,
                    instructionText = "太陽を背に輪郭光を拾う\n顔は影に落としすぎない角度\n露出を少し下げてドラマチックに",
                    recommendedExpression = ExpressionType.Cool,
                    recommendedHandPose = HandPoseType.Open,
                    useParallelGaze = false
                },
                new CompositionRecipe
                {
                    id = 8,
                    displayName = "ローアングル決め",
                    shortMenuName = "08 ローアングル",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Vertical9x16,
                    distanceTier = DistanceTier.Mid15m,
                    cameraHeight = CameraHeightPreset.LowAngle,
                    focusPoint = GridFocusPoint.UpperCenter,
                    instructionText = "足元から見上げて脚長効果\n広角(ズーム広め)で迫力UP\n顎を引きすぎない角度で",
                    recommendedExpression = ExpressionType.Cool,
                    recommendedHandPose = HandPoseType.Point,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 9,
                    displayName = "近接パース",
                    shortMenuName = "09 近接パース",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Square1x1,
                    distanceTier = DistanceTier.Near08m,
                    cameraHeight = CameraHeightPreset.EyeLevel,
                    focusPoint = GridFocusPoint.Center,
                    instructionText = "手をカメラへ突き出す\nズーム広めで魚眼風パース\n平行視線ONでカメラ目線",
                    recommendedExpression = ExpressionType.Wink,
                    recommendedHandPose = HandPoseType.Peace,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 10,
                    displayName = "後ろ姿・振り向き",
                    shortMenuName = "10 振り向き",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Vertical9x16,
                    distanceTier = DistanceTier.Mid15m,
                    cameraHeight = CameraHeightPreset.EyeLevel,
                    focusPoint = GridFocusPoint.TopLeft,
                    instructionText = "肩越しに振り向く角度\n髪の流れをPB時間停止で固定\n進行方向に余白を残す",
                    recommendedExpression = ExpressionType.Smile,
                    recommendedHandPose = HandPoseType.Default,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 11,
                    displayName = "手元・小物見せ",
                    shortMenuName = "11 手元小物",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Square1x1,
                    distanceTier = DistanceTier.Near08m,
                    cameraHeight = CameraHeightPreset.ChestLevel,
                    focusPoint = GridFocusPoint.BottomRight,
                    instructionText = "小物・手を胸元でカメラ寄せ\nピントを手元に合わせて顔は軽くボケ\n背景はシンプルに",
                    recommendedExpression = ExpressionType.Smile,
                    recommendedHandPose = HandPoseType.Heart,
                    useParallelGaze = true
                },
                new CompositionRecipe
                {
                    id = 12,
                    displayName = "日常ワンシーン",
                    shortMenuName = "12 日常",
                    enabled = true,
                    aspectRatio = AspectRatioMode.Horizontal16x9,
                    distanceTier = DistanceTier.Mid15m,
                    cameraHeight = CameraHeightPreset.ChestLevel,
                    focusPoint = GridFocusPoint.TopLeft,
                    instructionText = "カメラ目線を外して自然体に\n机や小物を手前に少し入れる\n横(16:9)で物語感を演出",
                    recommendedExpression = ExpressionType.Smile,
                    recommendedHandPose = HandPoseType.Default,
                    useParallelGaze = false
                }
            };
        }

        /// <summary>
        /// 最初の検証（MVP 3種のみ有効）向けのレシピリストを生成する。
        /// </summary>
        public static List<CompositionRecipe> CreateMvp3Recipes()
        {
            var all = CreateAll12Recipes();
            for (int i = 0; i < all.Count; i++)
            {
                all[i].enabled = i < 3;
            }
            return all;
        }
    }
}
