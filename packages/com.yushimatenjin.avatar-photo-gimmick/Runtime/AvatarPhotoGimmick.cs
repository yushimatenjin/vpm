using System;
using System.Collections.Generic;
using UnityEngine;
#if VRC_SDK_VRCSDK3
using VRC.SDKBase;
#endif

namespace Yushimatenjin.AvatarPhotoGimmick
{
    public enum AvatarExpressionType
    {
        None = 0,
        Smile = 1,
        Wink = 2,
        Sleepy = 3,
        Surprised = 4,
        Blush = 5,
        Cool = 6
    }

    public enum AvatarHandPoseType
    {
        Default = 0,
        Peace = 1,
        CatPaw = 2,
        Heart = 3,
        Open = 4,
        Fist = 5,
        Point = 6
    }

    [Serializable]
    public class BlendShapeWeightEntry
    {
        public string blendShapeName = "";
        [Range(0f, 100f)]
        public float weight = 100f;
    }

    [Serializable]
    public class AvatarExpressionMapping
    {
        public AvatarExpressionType expressionType = AvatarExpressionType.Smile;
        public List<BlendShapeWeightEntry> blendShapes = new List<BlendShapeWeightEntry>();
    }

    public static class AvatarGimmickConstants
    {
        public const string PackageName = "com.yushimatenjin.avatar-photo-gimmick";
        public const string MenuRootName = "Avatar Gimmick";

        public const string ParamExpressionId = "AG_ExprId";
        public const string ParamParallelGaze = "AG_ParallelGaze";
        public const string ParamPhysBoneFreeze = "AG_PBFreeze";
        public const string ParamHandPose = "AG_HandPose";
    }

    /// <summary>
    /// アバター撮影操作ギミック（表情ロック・平行視線・手の形・PhysBone時間停止）の非破壊マーカーコンポーネント。
    /// </summary>
    [AddComponentMenu("yushimatenjin/VRC Avatar Photo Gimmick/Avatar Photo Gimmick")]
    [DisallowMultipleComponent]
    public class AvatarPhotoGimmick : MonoBehaviour
#if VRC_SDK_VRCSDK3
        , IEditorOnly
#endif
    {
        [Header("表情設定")]
        public SkinnedMeshRenderer faceMesh;
        public List<AvatarExpressionMapping> expressionMappings = new List<AvatarExpressionMapping>
        {
            new AvatarExpressionMapping { expressionType = AvatarExpressionType.Smile },
            new AvatarExpressionMapping { expressionType = AvatarExpressionType.Wink },
            new AvatarExpressionMapping { expressionType = AvatarExpressionType.Sleepy },
            new AvatarExpressionMapping { expressionType = AvatarExpressionType.Surprised },
            new AvatarExpressionMapping { expressionType = AvatarExpressionType.Blush },
            new AvatarExpressionMapping { expressionType = AvatarExpressionType.Cool }
        };

        [Header("ギミック機能")]
        public bool enableExpressionLock = true;
        public bool enableParallelGaze = true;
        public bool enableHandPoses = true;
        public bool enablePhysBoneFreeze = true;
        public List<Transform> physBoneFreezeTargets = new List<Transform>();

        public int EstimateSyncedBits()
        {
            int bits = 0;
            if (enableExpressionLock) bits += 8;
            if (enableParallelGaze) bits += 1;
            if (enablePhysBoneFreeze) bits += 1;
            if (enableHandPoses) bits += 8;
            return bits;
        }
    }
}
