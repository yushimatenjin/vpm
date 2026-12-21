using System;
using System.Collections.Generic;
using UnityEngine;
#if VRC_SDK_VRCSDK3
using VRC.SDKBase;
#endif

namespace Yushimatenjin.PhotoGuide
{
    [Serializable]
    public class ExpressionBlendShapeEntry
    {
        public string blendShapeName = "";
        [Range(0f, 100f)]
        public float weight = 100f;
    }

    [Serializable]
    public class ExpressionMapping
    {
        public ExpressionType expressionType = ExpressionType.Smile;
        public List<ExpressionBlendShapeEntry> blendShapes = new List<ExpressionBlendShapeEntry>();
    }

    /// <summary>
    /// VR睡眠用のポーズアニメーションスロット。
    /// 好きな AnimationClip を1つドラッグ＆ドロップするだけで Action レイヤーへ自動組み込みされる。
    /// </summary>
    [Serializable]
    public class SleepPoseSlot
    {
        [Tooltip("EXメニューに表示される名前")]
        public string displayName = "仰向け";

        [Tooltip("再生する睡眠・寝転び用 AnimationClip（自作またはライセンス確認済み素材）")]
        public AnimationClip poseClip;

        [Tooltip("このポーズ再生中に移動固定（Locomotion Lock）を自動でONにする")]
        public bool autoLockLocomotion = true;

        [Tooltip("ポーズ再生中に頭・腰・足のトラッキングを固定する")]
        public bool lockBodyTracking = true;
    }

    /// <summary>
    /// 柱1: アバター操作ギミック & VR睡眠サポート（MA / NDMF 非破壊セットアップ用コンポーネント）。
    /// アバター直下に配置するだけで、表情ロック・平行視線・手の形・PhysBone時間停止・
    /// VR睡眠（移動固定・睡眠アニメーション・ローカル明るさ調整）をビルド時に非破壊で組み込む。
    /// </summary>
    [AddComponentMenu("yushimatenjin/VRC Photo Guide/Photo Avatar Controller")]
    [DisallowMultipleComponent]
    public class PhotoAvatarController : MonoBehaviour
#if VRC_SDK_VRCSDK3
        , IEditorOnly
#endif
    {
        [Header("アバター基本情報")]
        [Tooltip("検出されたアバター身長 (m)。ガイドの高さ計算にも共有されます")]
        [Range(0.5f, 3.0f)]
        public float avatarHeight = PhotoGuideConstants.DefaultAvatarHeight;

        [Tooltip("表情ブレンドシェイプを持つSkinnedMeshRenderer（通常はBody）")]
        public SkinnedMeshRenderer faceMesh;

        [Header("表情マッピング")]
        public List<ExpressionMapping> expressionMappings = new List<ExpressionMapping>
        {
            new ExpressionMapping { expressionType = ExpressionType.Smile },
            new ExpressionMapping { expressionType = ExpressionType.Wink },
            new ExpressionMapping { expressionType = ExpressionType.Sleepy },
            new ExpressionMapping { expressionType = ExpressionType.Surprised },
            new ExpressionMapping { expressionType = ExpressionType.Blush },
            new ExpressionMapping { expressionType = ExpressionType.Cool }
        };

        [Header("撮影用アバターギミック")]
        [Tooltip("表情ロック機能（撮影中にジェスチャーで表情が崩れないように固定）")]
        public bool enableExpressionLock = true;

        [Tooltip("目線ポイント（寄りでも寄り目にならない平行視線ロック）")]
        public bool enableParallelGaze = true;

        [Tooltip("手の形プリセット（ピース/猫手/ハート等）をメニューに追加")]
        public bool enableHandPoses = true;

        [Tooltip("PhysBone時間停止（髪・スカート等の揺れ物を固定）")]
        public bool enablePhysBoneFreeze = true;

        [Tooltip("時間停止の対象にするTransformルート。空の場合はアバター内の全PhysBoneを対象にします")]
        public List<Transform> physBoneFreezeTargets = new List<Transform>();

        [Header("VR睡眠サポート")]
        [Tooltip("VR睡眠機能（移動固定・睡眠ポーズ・ローカル明るさ調整）を有効にする")]
        public bool enableVrSleepSupport = true;

        [Tooltip("VR睡眠時の移動固定（Locomotion Lock）トグルを追加")]
        public bool enableSleepLocomotionLock = true;

        [Tooltip("自分だけの視界の明るさ調整（ローカル調光ディマー 0〜100% Radial Puppet / Synced 0 bit）")]
        public bool enableSleepDimmer = true;

        [Tooltip("VR睡眠用アニメーションスロット（最大4種。クリップを入れるだけでActionレイヤーへ自動組み込み）")]
        public List<SleepPoseSlot> sleepPoseSlots = new List<SleepPoseSlot>
        {
            new SleepPoseSlot { displayName = "仰向け睡眠", autoLockLocomotion = true, lockBodyTracking = true },
            new SleepPoseSlot { displayName = "横向き睡眠", autoLockLocomotion = true, lockBodyTracking = true },
            new SleepPoseSlot { displayName = "うつ伏せ", autoLockLocomotion = true, lockBodyTracking = true },
            new SleepPoseSlot { displayName = "カスタム睡眠", autoLockLocomotion = true, lockBodyTracking = true }
        };

        [Header("メニュー生成")]
        [Tooltip("Modular Avatar経由でEXメニューを自動生成する")]
        public bool autoGenerateMenu = true;

        public bool HasAnySleepPoseClip()
        {
            if (sleepPoseSlots == null) return false;
            foreach (var s in sleepPoseSlots)
            {
                if (s != null && s.poseClip != null) return true;
            }
            return false;
        }

        /// <summary>
        /// このコンポーネントが消費する Synced Expression Parameter のビット数を見積もる。
        /// （ローカル明るさ調整ディマーは Local 専用のため 0 bit）
        /// </summary>
        public int EstimateSyncedParameterBits()
        {
            int bits = 0;
            if (enableExpressionLock) bits += 1;
            if (enableParallelGaze) bits += 1;
            if (enablePhysBoneFreeze) bits += 1;
            if (enableHandPoses) bits += 8;
            if (enableVrSleepSupport)
            {
                if (enableSleepLocomotionLock) bits += 1;
                if (HasAnySleepPoseClip()) bits += 8;
            }
            return bits;
        }
    }
}
