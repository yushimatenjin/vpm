using System;
using System.Collections.Generic;
using UnityEngine;
#if VRC_SDK_VRCSDK3
using VRC.SDKBase;
#endif

namespace Yushimatenjin.VrSleep
{
    public static class VrSleepConstants
    {
        public const string PackageName = "com.yushimatenjin.vr-sleep";
        public const string MenuRootName = "VR Sleep";

        public const string ParamMoveLock = "VS_MoveLock";
        public const string ParamSleepPose = "VS_SleepPose";
        public const string ParamDimmer = "VS_Dimmer"; // Local Float (Synced 0 bit)
        public const string VrcIsLocal = "IsLocal";
    }

    [Serializable]
    public class VrSleepPoseSlot
    {
        public string displayName = "仰向け睡眠";
        public AnimationClip poseClip;
        public bool autoLockLocomotion = true;
        public bool lockBodyTracking = true;
    }

    /// <summary>
    /// VR睡眠サポート（移動固定・睡眠アニメーション4スロット・ローカル明るさ調整）の非破壊マーカーコンポーネント。
    /// </summary>
    [AddComponentMenu("yushimatenjin/VRC Sleep Support/VR Sleep Support")]
    [DisallowMultipleComponent]
    public class VrSleepSupport : MonoBehaviour
#if VRC_SDK_VRCSDK3
        , IEditorOnly
#endif
    {
        [Header("VR睡眠機能")]
        public bool enableLocomotionLock = true;
        public bool enableLocalDimmer = true;
        public bool questSimplifiedMode = false;

        [Header("睡眠アニメーションスロット (最大4種)")]
        public List<VrSleepPoseSlot> poseSlots = new List<VrSleepPoseSlot>
        {
            new VrSleepPoseSlot { displayName = "仰向け睡眠", autoLockLocomotion = true, lockBodyTracking = true },
            new VrSleepPoseSlot { displayName = "横向き睡眠 (左)", autoLockLocomotion = true, lockBodyTracking = true },
            new VrSleepPoseSlot { displayName = "横向き睡眠 (右)", autoLockLocomotion = true, lockBodyTracking = true },
            new VrSleepPoseSlot { displayName = "うつ伏せ", autoLockLocomotion = true, lockBodyTracking = true }
        };

        public bool HasAnyPoseClip()
        {
            if (poseSlots == null) return false;
            foreach (var s in poseSlots) if (s != null && s.poseClip != null) return true;
            return false;
        }

        public int EstimateSyncedBits()
        {
            int bits = 0;
            if (enableLocomotionLock) bits += 1;
            if (HasAnyPoseClip()) bits += 8;
            return bits;
        }
    }
}
