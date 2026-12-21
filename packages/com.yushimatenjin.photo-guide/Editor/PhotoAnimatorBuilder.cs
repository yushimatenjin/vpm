using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// 構図ガイド（三分割グリッド・距離リング・高さマーカー・指示プレート・3-2-1カウントダウン）用 FX Animator ビルダー。
    /// </summary>
    public static class PhotoAnimatorBuilder
    {
        public static AnimatorController BuildFxController(
            Transform avatarRoot,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs,
            float avatarHeight,
            List<Object> generatedAssets)
        {
            var controller = new AnimatorController { name = "PG_FX_Generated" };
            generatedAssets.Add(controller);

            AddParam(controller, PhotoGuideConstants.VrcIsLocal, AnimatorControllerParameterType.Bool);
            AddParam(controller, PhotoGuideConstants.ParamRecipeId, AnimatorControllerParameterType.Int);
            AddParam(controller, PhotoGuideConstants.ParamGuideVisible, AnimatorControllerParameterType.Bool);
            AddParam(controller, PhotoGuideConstants.ParamGridVisible, AnimatorControllerParameterType.Bool);
            AddParam(controller, PhotoGuideConstants.ParamRingVisible, AnimatorControllerParameterType.Bool);
            AddParam(controller, PhotoGuideConstants.ParamHeightVisible, AnimatorControllerParameterType.Bool);
            AddParam(controller, PhotoGuideConstants.ParamPlateVisible, AnimatorControllerParameterType.Bool);

            if (guide.enableCountdown)
            {
                AddParam(controller, PhotoGuideConstants.ParamCountdownStart, AnimatorControllerParameterType.Bool);
                if (guide.enableTwoShotSync)
                {
                    AddParam(controller, PhotoGuideConstants.ParamTwoShotReceived, AnimatorControllerParameterType.Bool);
                }
            }

            if (guideObjs != null && guideObjs.Root != null)
            {
                BuildGuideRootVisibilityLayer(controller, avatarRoot, guide, guideObjs, generatedAssets);
                BuildSingleObjectRecipeLayer(controller, avatarRoot, guide, guideObjs, avatarHeight, generatedAssets);

                if (guideObjs.GridObject != null)
                    BuildSingleToggleLayer(controller, avatarRoot, "PG_GridToggle", PhotoGuideConstants.ParamGridVisible, guideObjs.GridObject, generatedAssets);
                if (guideObjs.HeightMarkerRoot != null)
                    BuildSingleToggleLayer(controller, avatarRoot, "PG_HeightToggle", PhotoGuideConstants.ParamHeightVisible, guideObjs.HeightMarkerRoot, generatedAssets);
                if (guideObjs.InstructionPlateRoot != null)
                    BuildSingleToggleLayer(controller, avatarRoot, "PG_PlateToggle", PhotoGuideConstants.ParamPlateVisible, guideObjs.InstructionPlateRoot, generatedAssets);
                if (guideObjs.DistanceRingObject != null)
                    BuildSingleToggleLayer(controller, avatarRoot, "PG_RingToggle", PhotoGuideConstants.ParamRingVisible, guideObjs.DistanceRingObject, generatedAssets);

                if (guide.enableCountdown)
                {
                    BuildCountdownLayer(controller, avatarRoot, guide, guideObjs, generatedAssets);
                }
            }

            return controller;
        }

        private static void BuildGuideRootVisibilityLayer(
            AnimatorController controller, Transform avatarRoot, PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs, List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_GuideMaster");
            var sm = layer.stateMachine;

            string rootPath = AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Root.transform);
            var hideClip = CreateActiveClip("PG_GuideRoot_OFF", rootPath, false, generatedAssets);
            var showClip = CreateActiveClip("PG_GuideRoot_ON", rootPath, true, generatedAssets);

            var hiddenState = AddState(sm, "Hidden", hideClip, new Vector3(250, 50, 0));
            var visibleState = AddState(sm, "Visible", showClip, new Vector3(250, 150, 0));
            sm.defaultState = hiddenState;

            var toShow = hiddenState.AddTransition(visibleState);
            ConfigureInstantTransition(toShow);
            toShow.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamGuideVisible);
            toShow.AddCondition(AnimatorConditionMode.Greater, 0, PhotoGuideConstants.ParamRecipeId);
            if (guide.localOnly) toShow.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.VrcIsLocal);

            var toHideGuideOff = visibleState.AddTransition(hiddenState);
            ConfigureInstantTransition(toHideGuideOff);
            toHideGuideOff.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.ParamGuideVisible);

            var toHideNoRecipe = visibleState.AddTransition(hiddenState);
            ConfigureInstantTransition(toHideNoRecipe);
            toHideNoRecipe.AddCondition(AnimatorConditionMode.Equals, 0, PhotoGuideConstants.ParamRecipeId);

            if (guide.localOnly)
            {
                var toHideRemote = visibleState.AddTransition(hiddenState);
                ConfigureInstantTransition(toHideRemote);
                toHideRemote.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.VrcIsLocal);
            }
        }

        private static void BuildSingleObjectRecipeLayer(
            AnimatorController controller, Transform avatarRoot, PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs, float avatarHeight, List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_RecipeSelect");
            var sm = layer.stateMachine;

            string ringPath = guideObjs.DistanceRingObject != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.DistanceRingObject.transform) : null;
            string gridPath = guideObjs.GridObject != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.GridObject.transform) : null;
            string polePath = guideObjs.HeightPoleObject != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.HeightPoleObject.transform) : null;
            string barPath = guideObjs.HeightBarObject != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.HeightBarObject.transform) : null;
            string platePath = guideObjs.InstructionPlateRoot != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.InstructionPlateRoot.transform) : null;

            var noneClip = CreateClip("PG_Recipe_None", generatedAssets);
            foreach (var kv in guideObjs.RecipeTextObjects)
                SetActiveCurve(noneClip, AvatarAnalysisUtility.GetRelativePath(avatarRoot, kv.Value.transform), false);

            var noneState = AddState(sm, "None", noneClip, new Vector3(240, 0, 0));
            sm.defaultState = noneState;

            int row = 1;
            foreach (var recipe in guide.GetEnabledRecipes())
            {
                var clip = CreateClip($"PG_Recipe_{recipe.id:00}", generatedAssets);
                float targetDist = recipe.GetTargetDistance();
                float camHeight = recipe.GetCameraHeightMeters(avatarHeight);
                Vector2 dim = recipe.GetGridDimensions();

                if (!string.IsNullOrEmpty(ringPath) && !guide.questSimplifiedMode)
                    SetFloatCurve(clip, ringPath, typeof(MeshRenderer), "material._ActiveTier", (float)recipe.distanceTier);

                if (!string.IsNullOrEmpty(gridPath))
                {
                    SetTransformPosScale(clip, gridPath, new Vector3(0f, camHeight, targetDist), new Vector3(dim.x, dim.y, 1f));
                    if (!guide.questSimplifiedMode)
                    {
                        SetFloatCurve(clip, gridPath, typeof(MeshRenderer), "material._Aspect", dim.x / Mathf.Max(dim.y, 0.01f));
                        SetFloatCurve(clip, gridPath, typeof(MeshRenderer), "material._FocusPoint", (float)recipe.focusPoint);
                    }
                }

                float markerX = -(dim.x * 0.5f + 0.09f);
                if (!string.IsNullOrEmpty(polePath))
                    SetTransformPosScale(clip, polePath, new Vector3(markerX, camHeight * 0.5f, targetDist), new Vector3(0.014f, Mathf.Max(camHeight, 0.05f), 0.014f));
                if (!string.IsNullOrEmpty(barPath))
                    SetTransformPosScale(clip, barPath, new Vector3(markerX + 0.05f, camHeight, targetDist), new Vector3(0.014f, 0.14f, 0.014f));

                if (!string.IsNullOrEmpty(platePath))
                {
                    float plateScale = Mathf.Clamp(targetDist / 1.5f, 0.72f, 1.45f);
                    float plateY = Mathf.Max(0.22f, camHeight - dim.y * 0.5f - 0.16f * plateScale);
                    SetTransformPosScale(clip, platePath, new Vector3(0f, plateY, targetDist), Vector3.one * plateScale);
                    foreach (var kv in guideObjs.RecipeTextObjects)
                        SetActiveCurve(clip, AvatarAnalysisUtility.GetRelativePath(avatarRoot, kv.Value.transform), kv.Key == recipe.id);
                }

                var state = AddState(sm, $"Recipe_{recipe.id:00}", clip, new Vector3(520, row * 55, 0));
                var toRecipe = sm.AddAnyStateTransition(state);
                ConfigureInstantTransition(toRecipe);
                toRecipe.canTransitionToSelf = false;
                toRecipe.AddCondition(AnimatorConditionMode.Equals, recipe.id, PhotoGuideConstants.ParamRecipeId);
                row++;
            }

            var toNone = sm.AddAnyStateTransition(noneState);
            ConfigureInstantTransition(toNone);
            toNone.canTransitionToSelf = false;
            toNone.AddCondition(AnimatorConditionMode.Equals, 0, PhotoGuideConstants.ParamRecipeId);
        }

        private static void BuildSingleToggleLayer(
            AnimatorController controller, Transform avatarRoot, string layerName, string paramName,
            GameObject target, List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, layerName);
            var sm = layer.stateMachine;
            string path = AvatarAnalysisUtility.GetRelativePath(avatarRoot, target.transform);
            var onState = AddState(sm, "ON", CreateActiveClip($"{layerName}_ON", path, true, generatedAssets), new Vector3(250, 50, 0));
            var offState = AddState(sm, "OFF", CreateActiveClip($"{layerName}_OFF", path, false, generatedAssets), new Vector3(250, 150, 0));
            sm.defaultState = onState;

            var toOff = onState.AddTransition(offState);
            ConfigureInstantTransition(toOff);
            toOff.AddCondition(AnimatorConditionMode.IfNot, 0, paramName);

            var toOn = offState.AddTransition(onState);
            ConfigureInstantTransition(toOn);
            toOn.AddCondition(AnimatorConditionMode.If, 0, paramName);
        }

        private static void BuildCountdownLayer(
            AnimatorController controller, Transform avatarRoot, PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs, List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_Countdown");
            var sm = layer.stateMachine;

            string p3 = guideObjs.Countdown3 != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Countdown3.transform) : null;
            string p2 = guideObjs.Countdown2 != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Countdown2.transform) : null;
            string p1 = guideObjs.Countdown1 != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Countdown1.transform) : null;
            string pSnap = guideObjs.CountdownSnap != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.CountdownSnap.transform) : null;
            string pSender = guideObjs.TwoShotSenderObject != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.TwoShotSenderObject.transform) : null;

            var idle = AddState(sm, "Idle", CreateCountdownClip("PG_CD_Idle", p3, p2, p1, pSnap, pSender, 0, false, generatedAssets), new Vector3(200, 50, 0));
            var st3 = AddState(sm, "Count3", CreateCountdownClip("PG_CD_3", p3, p2, p1, pSnap, pSender, 3, true, generatedAssets), new Vector3(450, 50, 0));
            var st2 = AddState(sm, "Count2", CreateCountdownClip("PG_CD_2", p3, p2, p1, pSnap, pSender, 2, false, generatedAssets), new Vector3(450, 120, 0));
            var st1 = AddState(sm, "Count1", CreateCountdownClip("PG_CD_1", p3, p2, p1, pSnap, pSender, 1, false, generatedAssets), new Vector3(450, 190, 0));
            var snap = AddState(sm, "SnapHold", CreateCountdownClip("PG_CD_Snap", p3, p2, p1, pSnap, pSender, 4, false, generatedAssets), new Vector3(450, 260, 0));
            sm.defaultState = idle;

            var startManual = idle.AddTransition(st3);
            ConfigureInstantTransition(startManual);
            startManual.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamCountdownStart);

            if (guide.enableTwoShotSync)
            {
                var startSync = idle.AddTransition(st3);
                ConfigureInstantTransition(startSync);
                startSync.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamTwoShotReceived);
            }

            ConfigureTimedTransition(st3.AddTransition(st2), 1.0f);
            ConfigureTimedTransition(st2.AddTransition(st1), 1.0f);
            ConfigureTimedTransition(st1.AddTransition(snap), 1.0f);
            ConfigureTimedTransition(snap.AddTransition(idle), 2.5f);
        }

        private static AnimationClip CreateCountdownClip(
            string name, string p3, string p2, string p1, string pSnap, string pSender,
            int activeStage, bool senderOn, List<Object> generatedAssets)
        {
            var clip = CreateClip(name, generatedAssets);
            if (!string.IsNullOrEmpty(p3)) SetActiveCurve(clip, p3, activeStage == 3, 1.0f);
            if (!string.IsNullOrEmpty(p2)) SetActiveCurve(clip, p2, activeStage == 2, 1.0f);
            if (!string.IsNullOrEmpty(p1)) SetActiveCurve(clip, p1, activeStage == 1, 1.0f);
            if (!string.IsNullOrEmpty(pSnap)) SetActiveCurve(clip, pSnap, activeStage == 4, 1.0f);
            if (!string.IsNullOrEmpty(pSender)) SetActiveCurve(clip, pSender, senderOn, 1.0f);
            return clip;
        }

        private static AnimationClip CreateActiveClip(string name, string path, bool active, List<Object> generatedAssets)
        {
            var clip = CreateClip(name, generatedAssets);
            SetActiveCurve(clip, path, active);
            return clip;
        }

        private static AnimationClip CreateClip(string name, List<Object> generatedAssets)
        {
            var clip = new AnimationClip { name = name };
            generatedAssets.Add(clip);
            return clip;
        }

        private static void SetActiveCurve(AnimationClip clip, string path, bool active, float duration = 1f / 60f)
        {
            var binding = EditorCurveBinding.FloatCurve(path, typeof(GameObject), "m_IsActive");
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, duration, active ? 1f : 0f));
        }

        private static void SetFloatCurve(AnimationClip clip, string path, System.Type type, string propertyName, float value)
        {
            var binding = EditorCurveBinding.FloatCurve(path, type, propertyName);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f / 60f, value));
        }

        private static void SetTransformPosScale(AnimationClip clip, string path, Vector3 pos, Vector3 scale)
        {
            SetFloatCurve(clip, path, typeof(Transform), "m_LocalPosition.x", pos.x);
            SetFloatCurve(clip, path, typeof(Transform), "m_LocalPosition.y", pos.y);
            SetFloatCurve(clip, path, typeof(Transform), "m_LocalPosition.z", pos.z);
            SetFloatCurve(clip, path, typeof(Transform), "m_LocalScale.x", scale.x);
            SetFloatCurve(clip, path, typeof(Transform), "m_LocalScale.y", scale.y);
            SetFloatCurve(clip, path, typeof(Transform), "m_LocalScale.z", scale.z);
        }

        private static void AddParam(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            foreach (var p in controller.parameters) if (p.name == name) return;
            controller.AddParameter(name, type);
        }

        private static AnimatorControllerLayer CreateLayer(AnimatorController controller, string name)
        {
            var sm = new AnimatorStateMachine { name = name };
            var layer = new AnimatorControllerLayer { name = name, defaultWeight = 1f, stateMachine = sm };
            controller.AddLayer(layer);
            return layer;
        }

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, Motion motion, Vector3 pos)
        {
            var st = sm.AddState(name, pos);
            st.motion = motion;
            st.writeDefaultValues = false;
            return st;
        }

        private static void ConfigureInstantTransition(AnimatorStateTransition tr) { tr.hasExitTime = false; tr.duration = 0f; tr.exitTime = 0f; }
        private static void ConfigureTimedTransition(AnimatorStateTransition tr, float exitTime) { tr.hasExitTime = true; tr.exitTime = exitTime; tr.duration = 0f; }
    }
}
