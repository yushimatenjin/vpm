#if HAS_NDMF && HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
using System.Collections.Generic;
using nadena.dev.ndmf;
using UnityEngine;

[assembly: ExportsPlugin(typeof(Yushimatenjin.PhotoGuide.Editor.PhotoGuidePlugin))]

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// NDMF 非破壊ビルドプラグイン。
    /// Modular Avatar が実行される直前の Generating フェーズで、
    /// PhotoAvatarController（柱1 & VR睡眠）と PhotoCompositionGuide（柱2）を解析し、
    /// 3Dガイド・ローカル睡眠ディマー・FX/Gesture/Action Animator・統一アイコン付きEXメニューを非破壊生成し、
    /// 全動的アセットを ctx.AssetSaver へ安全に登録する。
    /// </summary>
    public class PhotoGuidePlugin : Plugin<PhotoGuidePlugin>
    {
        public override string QualifiedName => PhotoGuideConstants.PackageName;
        public override string DisplayName => "VRC Photo Guide & Sleep Support (yushimatenjin)";

        protected override void Configure()
        {
            InPhase(BuildPhase.Generating)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Generate VRC Photo Guide & VR Sleep Gimmicks", ctx =>
                {
                    var avatarRoot = ctx.AvatarRootObject;
                    if (avatarRoot == null) return;

                    var avatarCtrl = avatarRoot.GetComponentInChildren<PhotoAvatarController>(true);
                    var guide = avatarRoot.GetComponentInChildren<PhotoCompositionGuide>(true);

                    if (avatarCtrl == null && guide == null) return;

                    float avatarHeight = avatarCtrl != null
                        ? avatarCtrl.avatarHeight
                        : AvatarAnalysisUtility.DetectAvatarHeight(avatarRoot);

                    var generatedAssets = new List<Object>();

                    // 柱2: 単一オブジェクト駆動の構図ガイド3D階層を生成
                    GeneratedGuideObjects guideObjs = null;
                    if (guide != null)
                    {
                        guideObjs = GuideHierarchyBuilder.Build(avatarRoot.transform, guide, avatarHeight);
                        generatedAssets.AddRange(guideObjs.GeneratedAssets);
                    }

                    // VR睡眠: ローカル視界明るさ調整ディマー (12 tris Cube)
                    GameObject sleepDimmerObj = null;
                    if (avatarCtrl != null && avatarCtrl.enableVrSleepSupport && avatarCtrl.enableSleepDimmer)
                    {
                        bool questMode = guide != null && guide.questSimplifiedMode;
                        sleepDimmerObj = GuideHierarchyBuilder.BuildSleepDimmer(avatarRoot.transform, questMode, generatedAssets);
                    }

                    // FX / Gesture / Action Animator を分離生成
                    var fxController = PhotoAnimatorBuilder.BuildFxController(
                        avatarRoot.transform,
                        avatarCtrl,
                        guide,
                        guideObjs,
                        sleepDimmerObj,
                        avatarHeight,
                        generatedAssets);

                    var gestureController = PhotoAnimatorBuilder.BuildGestureController(
                        avatarCtrl,
                        generatedAssets);

                    var actionController = PhotoAnimatorBuilder.BuildActionController(
                        avatarCtrl,
                        generatedAssets);

                    // Modular Avatar 連携用ホストオブジェクトを生成して接続
                    var maHost = new GameObject("__PhotoGuide_MA_Bridge");
                    maHost.transform.SetParent(avatarRoot.transform, false);

                    PhotoMenuBuilder.AttachModularAvatarComponents(
                        maHost,
                        fxController,
                        gestureController,
                        actionController,
                        avatarCtrl,
                        guide,
                        generatedAssets);

                    // 動的生成した全アセット（Material / Mesh / Animator / Clip / Menu / Icon）を安全に保存
                    foreach (var asset in generatedAssets)
                    {
                        if (asset != null)
                        {
                            ctx.AssetSaver.SaveAsset(asset);
                        }
                    }
                });
        }
    }
}
#endif
