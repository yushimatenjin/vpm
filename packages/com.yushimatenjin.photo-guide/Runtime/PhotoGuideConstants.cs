namespace Yushimatenjin.PhotoGuide
{
    /// <summary>
    /// VRC Photo Guide（構図ガイド単体パッケージ）用パラメータ定数。
    /// </summary>
    public static class PhotoGuideConstants
    {
        public const string PackageName = "com.yushimatenjin.photo-guide";
        public const string MenuRootName = "Photo Guide";

        // === Synced Parameters ===
        public const string ParamRecipeId = "PG_Recipe";
        public const string ParamCountdownStart = "PG_Countdown";

        // === Local-only Parameters (Synced 0 bit) ===
        public const string ParamGuideVisible = "PG_GuideShow";
        public const string ParamGridVisible = "PG_GridShow";
        public const string ParamRingVisible = "PG_RingShow";
        public const string ParamHeightVisible = "PG_HeightShow";
        public const string ParamPlateVisible = "PG_PlateShow";

        // === VRChat Built-in & Contact Sync ===
        public const string VrcIsLocal = "IsLocal";
        public const string TwoShotContactTag = "YushimatenjinPhotoGuide_Sync321";
        public const string ParamTwoShotReceived = "PG_TwoShotRecv";

        public const float DistanceNear = 0.8f;
        public const float DistanceMid = 1.5f;
        public const float DistanceFar = 3.0f;
        public const float DefaultAvatarHeight = 1.45f;
    }
}
