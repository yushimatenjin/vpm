namespace Yushimatenjin.PhotoGuide
{
    /// <summary>
    /// VRC Photo Guide & Sleep Support 全体で使用するパラメータ名・タグ・定数定義。
    /// Synced パラメータの消費を最小限に抑え、ガイド表示やVR睡眠調光ディマーは
    /// Local 専用（0 bit）で運用する。
    /// </summary>
    public static class PhotoGuideConstants
    {
        public const string PackageName = "com.yushimatenjin.photo-guide";
        public const string MenuRootName = "Photo & Sleep";

        // === VRChat Expression Parameters (Synced) ===
        // レシピ選択 (0 = OFF, 1..12 = レシピID) : 8 bit (Int)
        public const string ParamRecipeId = "PG_Recipe";
        // 表情ロック : 1 bit (Bool)
        public const string ParamExpressionLock = "PG_ExprLock";
        // 平行視線（寄り目防止） : 1 bit (Bool)
        public const string ParamParallelGaze = "PG_ParallelGaze";
        // PhysBone時間停止（髪・スカート固定） : 1 bit (Bool)
        public const string ParamPhysBoneFreeze = "PG_PBFreeze";
        // 手の形プリセット (0 = 通常, 1..6 = プリセット) : 8 bit (Int, 任意)
        public const string ParamHandPose = "PG_HandPose";
        // カウントダウン 3-2-1 開始トリガー : 1 bit (Bool)
        public const string ParamCountdownStart = "PG_Countdown";

        // === VR睡眠用パラメータ ===
        // 睡眠ポーズ選択 (0 = OFF, 1..4 = 睡眠スロット) : 8 bit (Int)
        public const string ParamSleepPose = "PG_SleepPose";
        // VR睡眠 移動固定ロック : 1 bit (Bool)
        public const string ParamSleepLocomotionLock = "PG_SleepMoveLock";
        // VR睡眠 ローカル明るさ調整ディマー (0.0 = 通常, 1.0 = 暗転) : Local Float (Synced 0 bit!)
        public const string ParamSleepDimmer = "PG_SleepDimmer";

        // === Local-only Parameters (Synced 0 bit) ===
        public const string ParamGuideVisible = "PG_GuideShow";
        public const string ParamGridVisible = "PG_GridShow";
        public const string ParamRingVisible = "PG_RingShow";
        public const string ParamHeightVisible = "PG_HeightShow";
        public const string ParamPlateVisible = "PG_PlateShow";

        // === VRChat Built-in Parameters ===
        public const string VrcIsLocal = "IsLocal";
        public const string VrcGestureLeft = "GestureLeft";
        public const string VrcGestureRight = "GestureRight";

        // === Two-Shot Contact Sync ===
        public const string TwoShotContactTag = "YushimatenjinPhotoGuide_Sync321";
        public const string ParamTwoShotReceived = "PG_TwoShotRecv";

        // === Default Distance Tiers (meters) ===
        public const float DistanceNear = 0.8f;
        public const float DistanceMid = 1.5f;
        public const float DistanceFar = 3.0f;

        // === Default Avatar Reference Height (meters) ===
        public const float DefaultAvatarHeight = 1.45f;
    }
}
