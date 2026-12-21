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
    /// <summary>
    /// Modular Avatar コンポーネント（FX / Gesture / Action MergeAnimator・Parameters・MenuInstaller）と
    /// 統一 Sprite アイコンデザインシステムを適用した VRCExpressionsMenu ツリーを非破壊で生成するビルダー。
    /// </summary>
    public static class PhotoMenuBuilder
    {
#if HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
        public static void AttachModularAvatarComponents(
            GameObject hostObject,
            AnimatorController fxController,
            AnimatorController gestureController,
            AnimatorController actionController,
            PhotoAvatarController avatarCtrl,
            PhotoCompositionGuide guide,
            List<Object> generatedAssets)
        {
            // 1. FX Animator 非破壊マージ
            if (fxController != null)
            {
                AddMergeAnimator(hostObject, fxController, VRCAvatarDescriptor.AnimLayerType.FX);
            }

            // 2. Gesture Animator 非破壊マージ（平行視線・指ポーズ）
            if (gestureController != null)
            {
                AddMergeAnimator(hostObject, gestureController, VRCAvatarDescriptor.AnimLayerType.Gesture);
            }

            // 3. Action Animator 非破壊マージ（VR睡眠 移動固定・睡眠ポーズ）
            if (actionController != null)
            {
                AddMergeAnimator(hostObject, actionController, VRCAvatarDescriptor.AnimLayerType.Action);
            }

            // 4. Expression Parameters 登録（ガイド表示トグル・睡眠ディマーは LocalOnly = 0 bit）
            var maParams = hostObject.AddComponent<ModularAvatarParameters>();
            maParams.parameters = BuildParameterConfigs(avatarCtrl, guide);

            // 5. 統一アイコン付き EXメニュー自動生成 & インストール
            bool shouldGenerateMenu = (avatarCtrl == null || avatarCtrl.autoGenerateMenu);
            if (shouldGenerateMenu)
            {
                var iconCache = new Dictionary<PhotoGuideIconId, Texture2D>();
                var rootMenu = BuildRootMenu(avatarCtrl, guide, iconCache, generatedAssets);
                var menuInstaller = hostObject.AddComponent<ModularAvatarMenuInstaller>();
                menuInstaller.menuToAppend = rootMenu;
            }
        }

        private static void AddMergeAnimator(
            GameObject hostObject,
            AnimatorController controller,
            VRCAvatarDescriptor.AnimLayerType layerType)
        {
            var merge = hostObject.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = layerType;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = true;
            merge.deleteAttachedAnimator = false;
        }

        private static List<ParameterConfig> BuildParameterConfigs(
            PhotoAvatarController avatarCtrl,
            PhotoCompositionGuide guide)
        {
            var list = new List<ParameterConfig>();

            if (guide != null)
            {
                list.Add(new ParameterConfig
                {
                    nameOrPrefix = PhotoGuideConstants.ParamRecipeId,
                    syncType = ParameterSyncType.Int,
                    defaultValue = 0f,
                    saved = false,
                    localOnly = false
                });

                list.Add(CreateLocalBool(PhotoGuideConstants.ParamGuideVisible, true));
                list.Add(CreateLocalBool(PhotoGuideConstants.ParamGridVisible, true));
                list.Add(CreateLocalBool(PhotoGuideConstants.ParamRingVisible, true));
                list.Add(CreateLocalBool(PhotoGuideConstants.ParamHeightVisible, true));
                list.Add(CreateLocalBool(PhotoGuideConstants.ParamPlateVisible, true));

                if (guide.enableCountdown)
                {
                    list.Add(CreateSyncedBool(PhotoGuideConstants.ParamCountdownStart, false));
                }
            }

            if (avatarCtrl != null)
            {
                if (avatarCtrl.enableExpressionLock)
                    list.Add(CreateSyncedBool(PhotoGuideConstants.ParamExpressionLock, false));
                if (avatarCtrl.enableParallelGaze)
                    list.Add(CreateSyncedBool(PhotoGuideConstants.ParamParallelGaze, false));
                if (avatarCtrl.enablePhysBoneFreeze)
                    list.Add(CreateSyncedBool(PhotoGuideConstants.ParamPhysBoneFreeze, false));
                if (avatarCtrl.enableHandPoses)
                {
                    list.Add(new ParameterConfig
                    {
                        nameOrPrefix = PhotoGuideConstants.ParamHandPose,
                        syncType = ParameterSyncType.Int,
                        defaultValue = 0f,
                        saved = false,
                        localOnly = false
                    });
                }

                if (avatarCtrl.enableVrSleepSupport)
                {
                    if (avatarCtrl.enableSleepLocomotionLock)
                        list.Add(CreateSyncedBool(PhotoGuideConstants.ParamSleepLocomotionLock, false));

                    if (avatarCtrl.HasAnySleepPoseClip())
                    {
                        list.Add(new ParameterConfig
                        {
                            nameOrPrefix = PhotoGuideConstants.ParamSleepPose,
                            syncType = ParameterSyncType.Int,
                            defaultValue = 0f,
                            saved = false,
                            localOnly = false
                        });
                    }

                    if (avatarCtrl.enableSleepDimmer)
                    {
                        list.Add(new ParameterConfig
                        {
                            nameOrPrefix = PhotoGuideConstants.ParamSleepDimmer,
                            syncType = ParameterSyncType.Float,
                            defaultValue = 0f,
                            saved = false,
                            localOnly = true // 自分の視界専用のため Synced 0 bit!
                        });
                    }
                }
            }

            return list;
        }

        private static ParameterConfig CreateLocalBool(string name, bool defaultOn)
        {
            return new ParameterConfig
            {
                nameOrPrefix = name,
                syncType = ParameterSyncType.Bool,
                defaultValue = defaultOn ? 1f : 0f,
                saved = false,
                localOnly = true
            };
        }

        private static ParameterConfig CreateSyncedBool(string name, bool defaultOn)
        {
            return new ParameterConfig
            {
                nameOrPrefix = name,
                syncType = ParameterSyncType.Bool,
                defaultValue = defaultOn ? 1f : 0f,
                saved = false,
                localOnly = false
            };
        }

        private static VRCExpressionsMenu BuildRootMenu(
            PhotoAvatarController avatarCtrl,
            PhotoCompositionGuide guide,
            Dictionary<PhotoGuideIconId, Texture2D> iconCache,
            List<Object> generatedAssets)
        {
            var topWrapper = CreateMenu("PG_Menu_TopWrapper", generatedAssets);
            var mainMenu = CreateMenu("PG_Menu_Main", generatedAssets);

            if (guide != null)
            {
                var enabledRecipes = guide.GetEnabledRecipes();
                if (enabledRecipes.Count > 0)
                {
                    var recipeSub1 = BuildRecipePageMenu("PG_Recipes_1", enabledRecipes, 0, 6, iconCache, generatedAssets);
                    mainMenu.controls.Add(new VRCExpressionsMenu.Control
                    {
                        name = enabledRecipes.Count <= 6 ? "構図レシピ" : "構図レシピ (1-6)",
                        icon = Icon(PhotoGuideIconId.RecipeGroup, iconCache, generatedAssets),
                        type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                        subMenu = recipeSub1
                    });

                    if (enabledRecipes.Count > 6)
                    {
                        var recipeSub2 = BuildRecipePageMenu("PG_Recipes_2", enabledRecipes, 6, 6, iconCache, generatedAssets);
                        mainMenu.controls.Add(new VRCExpressionsMenu.Control
                        {
                            name = "構図レシピ (7-12)",
                            icon = Icon(PhotoGuideIconId.RecipeGroup, iconCache, generatedAssets),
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
                        icon = Icon(PhotoGuideIconId.Countdown321, iconCache, generatedAssets),
                        type = VRCExpressionsMenu.Control.ControlType.Button,
                        parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamCountdownStart },
                        value = 1f
                    });
                }

                var guideSub = BuildGuideDisplayMenu(guide, iconCache, generatedAssets);
                mainMenu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "ガイド表示設定",
                    icon = Icon(PhotoGuideIconId.GuideSettings, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                    subMenu = guideSub
                });
            }

            if (avatarCtrl != null)
            {
                var avatarSub = BuildAvatarControlMenu(avatarCtrl, iconCache, generatedAssets);
                mainMenu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "アバター操作",
                    icon = Icon(PhotoGuideIconId.AvatarControl, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                    subMenu = avatarSub
                });

                if (avatarCtrl.enableHandPoses)
                {
                    var handSub = BuildHandPoseMenu(iconCache, generatedAssets);
                    mainMenu.controls.Add(new VRCExpressionsMenu.Control
                    {
                        name = "手の形",
                        icon = Icon(PhotoGuideIconId.HandPose, iconCache, generatedAssets),
                        type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                        subMenu = handSub
                    });
                }

                if (avatarCtrl.enableVrSleepSupport)
                {
                    var sleepSub = BuildVrSleepMenu(avatarCtrl, iconCache, generatedAssets);
                    mainMenu.controls.Add(new VRCExpressionsMenu.Control
                    {
                        name = "VR睡眠",
                        icon = Icon(PhotoGuideIconId.SleepGroup, iconCache, generatedAssets),
                        type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                        subMenu = sleepSub
                    });
                }
            }

            topWrapper.controls.Add(new VRCExpressionsMenu.Control
            {
                name = PhotoGuideConstants.MenuRootName,
                icon = Icon(PhotoGuideIconId.RootPhotoSleep, iconCache, generatedAssets),
                type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                subMenu = mainMenu
            });

            return topWrapper;
        }

        private static VRCExpressionsMenu BuildRecipePageMenu(
            string menuName,
            List<CompositionRecipe> recipes,
            int startIndex,
            int count,
            Dictionary<PhotoGuideIconId, Texture2D> iconCache,
            List<Object> generatedAssets)
        {
            var menu = CreateMenu(menuName, generatedAssets);
            menu.controls.Add(new VRCExpressionsMenu.Control
            {
                name = "レシピ解除 (OFF)",
                icon = Icon(PhotoGuideIconId.OffReset, iconCache, generatedAssets),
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
                    icon = Icon(iconId, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamRecipeId },
                    value = r.id
                });
            }

            return menu;
        }

        private static VRCExpressionsMenu BuildGuideDisplayMenu(
            PhotoCompositionGuide guide,
            Dictionary<PhotoGuideIconId, Texture2D> iconCache,
            List<Object> generatedAssets)
        {
            var menu = CreateMenu("PG_Menu_GuideDisplay", generatedAssets);
            AddToggle(menu, "ガイド全体 ON/OFF", PhotoGuideConstants.ParamGuideVisible, Icon(PhotoGuideIconId.GuideSettings, iconCache, generatedAssets));
            if (guide.enableRuleOfThirdsGrid)
                AddToggle(menu, "三分割グリッド", PhotoGuideConstants.ParamGridVisible, Icon(PhotoGuideIconId.GridToggle, iconCache, generatedAssets));
            if (guide.enableDistanceRing)
                AddToggle(menu, "距離リング", PhotoGuideConstants.ParamRingVisible, Icon(PhotoGuideIconId.DistanceRing, iconCache, generatedAssets));
            if (guide.enableHeightMarker)
                AddToggle(menu, "高さマーカー", PhotoGuideConstants.ParamHeightVisible, Icon(PhotoGuideIconId.HeightMarker, iconCache, generatedAssets));
            if (guide.enableInstructionPlate && !guide.questSimplifiedMode)
                AddToggle(menu, "指示プレート", PhotoGuideConstants.ParamPlateVisible, Icon(PhotoGuideIconId.InstructionPlate, iconCache, generatedAssets));
            return menu;
        }

        private static VRCExpressionsMenu BuildAvatarControlMenu(
            PhotoAvatarController avatarCtrl,
            Dictionary<PhotoGuideIconId, Texture2D> iconCache,
            List<Object> generatedAssets)
        {
            var menu = CreateMenu("PG_Menu_AvatarControl", generatedAssets);
            if (avatarCtrl.enableExpressionLock)
                AddToggle(menu, "表情ロック", PhotoGuideConstants.ParamExpressionLock, Icon(PhotoGuideIconId.ExpressionLock, iconCache, generatedAssets));
            if (avatarCtrl.enableParallelGaze)
                AddToggle(menu, "平行視線 (寄り目防止)", PhotoGuideConstants.ParamParallelGaze, Icon(PhotoGuideIconId.ParallelGaze, iconCache, generatedAssets));
            if (avatarCtrl.enablePhysBoneFreeze)
                AddToggle(menu, "揺れ物固定 (PB停止)", PhotoGuideConstants.ParamPhysBoneFreeze, Icon(PhotoGuideIconId.PhysBoneFreeze, iconCache, generatedAssets));
            return menu;
        }

        private static VRCExpressionsMenu BuildHandPoseMenu(
            Dictionary<PhotoGuideIconId, Texture2D> iconCache,
            List<Object> generatedAssets)
        {
            var menu = CreateMenu("PG_Menu_HandPoses", generatedAssets);
            var items = new (string label, int val, PhotoGuideIconId icon)[]
            {
                ("通常 (解除)", 0, PhotoGuideIconId.OffReset),
                ("ピース", (int)HandPoseType.Peace, PhotoGuideIconId.HandPose),
                ("猫手", (int)HandPoseType.CatPaw, PhotoGuideIconId.HandPose),
                ("ハート", (int)HandPoseType.Heart, PhotoGuideIconId.HandPose),
                ("パー", (int)HandPoseType.Open, PhotoGuideIconId.HandPose),
                ("グー", (int)HandPoseType.Fist, PhotoGuideIconId.HandPose),
                ("指差し", (int)HandPoseType.Point, PhotoGuideIconId.HandPose)
            };

            foreach (var item in items)
            {
                menu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = item.label,
                    icon = Icon(item.icon, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamHandPose },
                    value = item.val
                });
            }
            return menu;
        }

        private static VRCExpressionsMenu BuildVrSleepMenu(
            PhotoAvatarController avatarCtrl,
            Dictionary<PhotoGuideIconId, Texture2D> iconCache,
            List<Object> generatedAssets)
        {
            var menu = CreateMenu("PG_Menu_VRSleep", generatedAssets);

            if (avatarCtrl.enableSleepLocomotionLock)
            {
                AddToggle(menu, "移動固定ロック", PhotoGuideConstants.ParamSleepLocomotionLock,
                    Icon(PhotoGuideIconId.SleepMoveLock, iconCache, generatedAssets));
            }

            if (avatarCtrl.enableSleepDimmer)
            {
                menu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "明るさ調整 (自分のみ)",
                    icon = Icon(PhotoGuideIconId.SleepDimmer, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.RadialPuppet,
                    subParameters = new[]
                    {
                        new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamSleepDimmer }
                    }
                });
            }

            if (avatarCtrl.HasAnySleepPoseClip())
            {
                menu.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "睡眠ポーズ解除",
                    icon = Icon(PhotoGuideIconId.OffReset, iconCache, generatedAssets),
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamSleepPose },
                    value = 0f
                });

                for (int i = 0; i < avatarCtrl.sleepPoseSlots.Count && i < 4; i++)
                {
                    var slot = avatarCtrl.sleepPoseSlots[i];
                    if (slot == null || slot.poseClip == null) continue;
                    menu.controls.Add(new VRCExpressionsMenu.Control
                    {
                        name = string.IsNullOrEmpty(slot.displayName) ? $"睡眠ポーズ {i + 1}" : slot.displayName,
                        icon = Icon(PhotoGuideIconId.SleepPose, iconCache, generatedAssets),
                        type = VRCExpressionsMenu.Control.ControlType.Toggle,
                        parameter = new VRCExpressionsMenu.Control.Parameter { name = PhotoGuideConstants.ParamSleepPose },
                        value = i + 1
                    });
                }
            }

            return menu;
        }

        private static Texture2D Icon(
            PhotoGuideIconId id,
            Dictionary<PhotoGuideIconId, Texture2D> cache,
            List<Object> generatedAssets)
        {
            return PhotoGuideIconDesignSystem.GenerateIconTexture(id, cache, generatedAssets);
        }

        private static VRCExpressionsMenu CreateMenu(string name, List<Object> generatedAssets)
        {
            var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            menu.name = name;
            generatedAssets.Add(menu);
            return menu;
        }

        private static void AddToggle(VRCExpressionsMenu menu, string label, string paramName, Texture2D icon)
        {
            menu.controls.Add(new VRCExpressionsMenu.Control
            {
                name = label,
                icon = icon,
                type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = paramName },
                value = 1f
            });
        }
#endif
    }
}
