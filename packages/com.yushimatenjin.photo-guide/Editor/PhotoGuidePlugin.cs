#if HAS_NDMF && HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
using System.Collections.Generic;
using nadena.dev.ndmf;
using UnityEngine;

[assembly: ExportsPlugin(typeof(Yushimatenjin.PhotoGuide.Editor.PhotoGuidePlugin))]

namespace Yushimatenjin.PhotoGuide.Editor
{
    public class PhotoGuidePlugin : Plugin<PhotoGuidePlugin>
    {
        public override string QualifiedName => PhotoGuideConstants.PackageName;
        public override string DisplayName => "VRC Photo Guide (yushimatenjin)";

        protected override void Configure()
        {
            InPhase(BuildPhase.Generating)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Generate VRC Photo Guide", ctx =>
                {
                    var avatarRoot = ctx.AvatarRootObject;
                    if (avatarRoot == null) return;

                    var guide = avatarRoot.GetComponentInChildren<PhotoCompositionGuide>(true);
                    if (guide == null) return;

                    float avatarHeight = guide.avatarHeight > 0.4f
                        ? guide.avatarHeight
                        : AvatarAnalysisUtility.DetectAvatarHeight(avatarRoot);

                    var generatedAssets = new List<Object>();
                    var guideObjs = GuideHierarchyBuilder.Build(avatarRoot.transform, guide, avatarHeight);
                    generatedAssets.AddRange(guideObjs.GeneratedAssets);

                    var fxController = PhotoAnimatorBuilder.BuildFxController(
                        avatarRoot.transform, guide, guideObjs, avatarHeight, generatedAssets);

                    var maHost = new GameObject("__PhotoGuide_MA_Bridge");
                    maHost.transform.SetParent(avatarRoot.transform, false);
                    PhotoMenuBuilder.AttachModularAvatarComponents(maHost, fxController, guide, generatedAssets);

                    foreach (var asset in generatedAssets)
                    {
                        if (asset != null) ctx.AssetSaver.SaveAsset(asset);
                    }
                });
        }
    }
}
#endif
