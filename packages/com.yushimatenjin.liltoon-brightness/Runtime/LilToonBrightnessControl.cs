using UnityEngine;
#if VRC_SDK_VRCSDK3
using VRC.SDKBase;
#endif

namespace Yushimatenjin.LilToonBrightness
{
    public static class LilToonBrightnessConstants
    {
        public const string PackageName = "com.yushimatenjin.liltoon-brightness";
        public const string DefaultMenuRootName = "明るさ調整";

        public const string ParamMinLimit = "LTB_LightMinLimit";
        public const string ParamMaxLimit = "LTB_LightMaxLimit";
        public const string ParamMonochrome = "LTB_MonochromeLight";
        public const string ParamAsUnlit = "LTB_AsUnlit";

        public const string PropMinLimit = "_LightMinLimit";
        public const string PropMaxLimit = "_LightMaxLimit";
        public const string PropMonochrome = "_MonochromeLighting";
        public const string PropAsUnlit = "_AsUnlit";
    }

    /// <summary>
    /// lilToon の明るさ下限・上限・モノクロ照明・Unlit化を VRChat 内の Expression Menu から
    /// 0〜100% でリアルタイム調整するための非破壊マーカーコンポーネント。
    /// </summary>
    [AddComponentMenu("yushimatenjin/VRC lilToon Brightness/lilToon Brightness Control")]
    [DisallowMultipleComponent]
    public class LilToonBrightnessControl : MonoBehaviour
#if VRC_SDK_VRCSDK3
        , IEditorOnly
#endif
    {
        [Header("メニュー設定")]
        public string menuRootName = LilToonBrightnessConstants.DefaultMenuRootName;

        [Header("VRChat内 調整項目 (0〜100% Radial Puppet)")]
        public bool enableMinLimit = true;
        [Range(0f, 100f)]
        public float defaultMinLimitPct = 5f;

        public bool enableMaxLimit = true;
        [Range(0f, 100f)]
        public float defaultMaxLimitPct = 100f;

        public bool enableMonochrome = true;
        [Range(0f, 100f)]
        public float defaultMonochromePct = 0f;

        public bool enableAsUnlit = false;
        [Range(0f, 100f)]
        public float defaultAsUnlitPct = 0f;

        [Header("対象マテリアル・同期設定")]
        public bool includeInactiveRenderers = true;
        public bool excludeFaceMaterials = false;
        public bool saveParameters = true;
        public bool localOnly = false;

        public bool HasAnyEnabledControl()
        {
            return enableMinLimit || enableMaxLimit || enableMonochrome || enableAsUnlit;
        }

        public int EstimateSyncedBits()
        {
            if (localOnly) return 0;
            int count = 0;
            if (enableMinLimit) count++;
            if (enableMaxLimit) count++;
            if (enableMonochrome) count++;
            if (enableAsUnlit) count++;
            return count * 8;
        }
    }
}
