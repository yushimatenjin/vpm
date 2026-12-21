using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;
#if HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
#endif

namespace Yushimatenjin.PhotoGuide.Editor
{
    public static class PhotoMenuBuilder
    {
#if HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
        public static void AttachModularAvatarComponents(
            GameObject hostObject,
            AnimatorController fxController,
            PhotoCompositionGuide guide,
            List<Object> generatedAssets)
        {
            var mergeFx = hostObject.AddComponent<ModularAvatarMergeAnimator>();
            mergeFx.animator = fxController;
            mergeFx.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            mergeFx.pathMode = MergeAnimatorPathMode.Absolute;
            mergeFx.matchAvatarWriteDefaults = true;
            mergeFx.deleteAttachedAnimator = false;

            var maParams = hostObject.AddComponent<ModularAvatarParameters>();
            maParams.parameters = BuildParameterConfigs(guide);

            var iconCache = new Dictionary<PhotoGuideIconId, Texture2D>();
            var rootMenu = BuildRootMenu(guide, iconCache, generatedAssets);
            var menuInstaller = hostObject.AddComponent<ModularAvatarMenuInstaller>();
            menuInstaller.menuToAppend = rootMenu;
        }

        private static List<ParameterConfig> BuildParameterConfigs(PhotoCompositionGuide guide)
        {
            var list = new List<ParameterConfig>
            {
                new ParameterConfig { nameOrPrefix = PhotoGuideConstants.ParamRecipeId, syncType = ParameterSyncType.Int, defaultValue = 0f, saved = false, localOnly = false },
                CreateLocalBool(PhotoGuideConstants.ParamGuideVisible, true),
                CreateLocalBool(PhotoGuideConstants.ParamGridVisible, true),
                CreateLocalBool(PhotoGuideConstants.ParamRingVisible, true),
                CreateLocalBool(PhotoGuideConstants.ParamHeightVisible, true),
                CreateLocalBool(PhotoGuideConstants.ParamPlateVisible, true)
            };

            if (guide.enableCountdown)
            {
                list.Add(new ParameterConfig { nameOrPrefix = PhotoGuideConstants.ParamCountdownStart, syncType = ParameterSyncType.Bool, defaultValue = 0f, saved = false, localOnly = false });
            }
            return list;
        }

        private static ParameterConfig CreateLocalBool(string name, bool defaultOn) => new ParameterConfig
        {
            nameOrPrefix = name, syncType = ParameterSyncType.Bool, defaultValue = defaultOn ? 1f : 0f, saved = false, localOnly = true
        };

        private static VRCExpressionsMenu BuildRootMenu(PhotoCompositionGuide guide, Dictionary<PhotoGuideIconId, Texture2D> iconCache, List<Object> generatedAssets)
        {
            var topWrapper = CreateMenu("PG_Menu_TopWrapper", generatedAssets);
            var mainMenu = CreateMenu("PG_Menu_Main", generatedAssets);

            var enabledRecipes = guide.GetEnabledRecipes();
            if (enabledRecipes.Count > 0)
            {
                var recipeSub1 = BuildRecipePageMenu("PG_Recipes_1", enabledRecipes, 0, 6, iconCache, generatedAssets);
                mainMenu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = enabledRecipes.Count <= 6 ? "構図レシピ" : "構図レシピ (1-6)",
                    icon = PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.RecipeGroup, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                    subMenu = recipeSub1
                });

                if (enabledRecipes.Count > 6)
                {
                    var recipeSub2 = BuildRecipePageMenu("PG_Recipes_2", enabledRecipes, 6, 6, iconCache, generatedAssets);
                    mainMenu.controls.Add(new VRCExpressionsMenu.Control
                    {
                        name = "構図レシピ (7-12)",
                        icon = PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.RecipeGroup, iconCache, generatedAssets),
                        type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                        subMenu = recipeSub2
                    });
                }
            }

            if (guide.enableCountdown)
            {
                mainMenu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "3-2-1 撮影開始",
                    icon = PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.Countdown321, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.Button,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamCountdownStart },
                    value = 1f
                });
            }

            var guideSub = CreateMenu("PG_Menu_GuideDisplay", generatedAssets);
            AddToggle(guideSub, "ガイド全体 ON/OFF", PhotoGuideConstants.ParamGuideVisible, PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.GuideSettings, iconCache, generatedAssets));
            if (guide.enableRuleOfThirdsGrid) AddToggle(guideSub, "三分割グリッド", PhotoGuideConstants.ParamGridVisible, PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.GridToggle, iconCache, generatedAssets));
            if (guide.enableDistanceRing) AddToggle(guideSub, "距離リング", PhotoGuideConstants.ParamRingVisible, PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.DistanceRing, iconCache, generatedAssets));
            if (guide.enableHeightMarker) AddToggle(guideSub, "高さマーカー", PhotoGuideConstants.ParamHeightVisible, PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.HeightMarker, iconCache, generatedAssets));
            if (guide.enableInstructionPlate && !guide.questSimplifiedMode) AddToggle(guideSub, "指示プレート", PhotoGuideConstants.ParamPlateVisible, PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.InstructionPlate, iconCache, generatedAssets));

            mainMenu.controls.Add(new VRCExpressionsMenu.Control
            {
                name = "ガイド表示設定",
                icon = PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.GuideSettings, iconCache, generatedAssets),
                type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                subMenu = guideSub
            });

            topWrapper.controls.Add(new VRCExpressionsMenu.Control
            {
                name = PhotoGuideConstants.MenuRootName,
                icon = PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.RootPhotoSleep, iconCache, generatedAssets),
                type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                subMenu = mainMenu
            });

            return topWrapper;
        }

        private static VRCExpressionsMenu BuildRecipePageMenu(string menuName, List<CompositionRecipe> recipes, int startIndex, int count, Dictionary<PhotoGuideIconId, Texture2D> iconCache, List<Object> generatedAssets)
        {
            var menu = CreateMenu(menuName, generatedAssets);
            menu.controls.Add(new VRCExpressionsMenu.Control
            {
                name = "レシピ解除 (OFF)",
                icon = PhotoGuideIconDesignSystem.GenerateIconTexture(PhotoGuideIconId.OffReset, iconCache, generatedAssets),
                type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamRecipeId },
                value = 0f
            });

            int end = Mathf.Min(recipes.Count, startIndex + count);
            for (int i = startIndex; i < end; i++)
            {
                var r = recipes[i];
                var iconId = r.distanceTier == DistanceTier.Near08m ? PhotoGuideIconId.RecipeCloseUp
                           : r.id == 3 ? PhotoGuideIconId.RecipeFullBody
                           : r.aspectRatio == AspectRatioMode.Horizontal16x9 ? PhotoGuideIconId.RecipeHorizontal
                           : PhotoGuideIconId.RecipeVertical;

                menu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = string.IsNullOrEmpty(r.shortMenuName) ? r.displayName : r.shortMenuName,
                    icon = PhotoGuideIconDesignSystem.GenerateIconTexture(iconId, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamRecipeId },
                    value = r.id
                });
            }
            return menu;
        }

        private static VRCExpressionsMenu CreateMenu(string name, List<Object> generatedAssets)
        {
            var m = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            m.name = name;
            generatedAssets.Add(m);
            return m;
        }

        private static void AddToggle(VRCExpressionsMenu menu, string label, string paramName, Texture2D icon)
        {
            menu.controls.Add(new VRCExpressionsMenu.Control
            {
                name = label, icon = icon, type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = paramName }, value = 1f
            });
        }
#endif
    }
}
