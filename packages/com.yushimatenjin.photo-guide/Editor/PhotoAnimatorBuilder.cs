using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
#if VRC_SDK_AVATARS
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;
#endif

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// 柱1（アバター操作）と柱2（構図ガイド）を駆動する AnimatorController を非破壊生成するビルダー。
    /// - FX レイヤー: ガイド表示・単一オブジェクトのレシピ別トランスフォーム＆マテリアル駆動・表情ロック・PhysBone固定・カウントダウン
    /// - Gesture レイヤー: Humanoid マッスル（平行視線・手の形プリセット .1/.2/.3 Stretched）
    /// Write Defaults OFF 環境でも解除時に確実に初期状態へ戻るよう明示リセットカーブを出力する。
    /// </summary>
    public static class PhotoAnimatorBuilder
    {
        public static AnimatorController BuildFxController(
            Transform avatarRoot,
            PhotoAvatarController avatarCtrl,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs,
            GameObject sleepDimmerObj,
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

            if (avatarCtrl != null)
            {
                if (avatarCtrl.enableExpressionLock)
                    AddParam(controller, PhotoGuideConstants.ParamExpressionLock, AnimatorControllerParameterType.Bool);
                if (avatarCtrl.enablePhysBoneFreeze)
                    AddParam(controller, PhotoGuideConstants.ParamPhysBoneFreeze, AnimatorControllerParameterType.Bool);
                if (avatarCtrl.enableVrSleepSupport && avatarCtrl.enableSleepDimmer && sleepDimmerObj != null)
                    AddParam(controller, PhotoGuideConstants.ParamSleepDimmer, AnimatorControllerParameterType.Float);
            }

            if (guide != null && guide.enableCountdown)
            {
                AddParam(controller, PhotoGuideConstants.ParamCountdownStart, AnimatorControllerParameterType.Bool);
                if (guide.enableTwoShotSync)
                {
                    AddParam(controller, PhotoGuideConstants.ParamTwoShotReceived, AnimatorControllerParameterType.Bool);
                }
            }

            // === 柱2: 構図ガイド用 FX レイヤー ===
            if (guide != null && guideObjs != null && guideObjs.Root != null)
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

            // === 柱1: FX で制御するアバター操作（表情ロック・PhysBone固定） ===
            if (avatarCtrl != null)
            {
                if (avatarCtrl.enableExpressionLock && avatarCtrl.faceMesh != null)
                {
                    BuildExpressionLayer(controller, avatarRoot, avatarCtrl, guide, generatedAssets);
                }

                if (avatarCtrl.enablePhysBoneFreeze)
                {
                    BuildPhysBoneFreezeLayer(controller, avatarRoot, avatarCtrl, generatedAssets);
                }

                if (avatarCtrl.enableVrSleepSupport && avatarCtrl.enableSleepDimmer && sleepDimmerObj != null)
                {
                    BuildSleepDimmerLayer(controller, avatarRoot, sleepDimmerObj, generatedAssets);
                }
            }

            return controller;
        }

        /// <summary>
        /// VR睡眠サポート（移動固定 Locomotion Lock & 睡眠アニメーション再生）用の Action レイヤーを生成する。
        /// </summary>
        public static AnimatorController BuildActionController(
            PhotoAvatarController avatarCtrl,
            List<Object> generatedAssets)
        {
            if (avatarCtrl == null || !avatarCtrl.enableVrSleepSupport) return null;
            bool hasLocomotionLock = avatarCtrl.enableSleepLocomotionLock;
            bool hasPoses = avatarCtrl.HasAnySleepPoseClip();
            if (!hasLocomotionLock && !hasPoses) return null;

            var controller = new AnimatorController { name = "PG_Action_VRSleep" };
            generatedAssets.Add(controller);

            if (hasLocomotionLock)
                AddParam(controller, PhotoGuideConstants.ParamSleepLocomotionLock, AnimatorControllerParameterType.Bool);
            if (hasPoses)
                AddParam(controller, PhotoGuideConstants.ParamSleepPose, AnimatorControllerParameterType.Int);

            var layer = CreateLayer(controller, "PG_VRSleepAction");
            var sm = layer.stateMachine;

            var idleClip = CreateClip("PG_Sleep_Idle", generatedAssets);
            var idle = AddState(sm, "Idle", idleClip, new Vector3(200, 50, 0));
            sm.defaultState = idle;

#if VRC_SDK_AVATARS
            // Idle 復帰時に Action レイヤーウェイト・トラッキング・移動をすべて安全に復元
            var idleBlend = idle.AddStateMachineBehaviour<VRCPlayableLayerControl>();
            idleBlend.layer = VRC_PlayableLayerControl.BlendableLayer.Action;
            idleBlend.goalWeight = 0f;
            idleBlend.blendDuration = 0.25f;

            var idleTrack = idle.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
            idleTrack.trackingHead = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingLeftHand = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingRightHand = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingHip = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingLeftFoot = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingRightFoot = VRC_AnimatorTrackingControl.TrackingType.Tracking;

            var idleLoco = idle.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>();
            idleLoco.disableLocomotion = false;
#endif

            // 1. 単体の移動固定（ポーズなし）
            if (hasLocomotionLock)
            {
                var lockClip = CreateClip("PG_Sleep_MoveLockOnly", generatedAssets);
                var lockState = AddState(sm, "MoveLockOnly", lockClip, new Vector3(460, 0, 0));
#if VRC_SDK_AVATARS
                var loco = lockState.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>();
                loco.disableLocomotion = true;
#endif
                var toLock = idle.AddTransition(lockState);
                ConfigureInstantTransition(toLock);
                toLock.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamSleepLocomotionLock);
                if (hasPoses)
                    toLock.AddCondition(AnimatorConditionMode.Equals, 0, PhotoGuideConstants.ParamSleepPose);

                var backIdle = lockState.AddTransition(idle);
                ConfigureInstantTransition(backIdle);
                backIdle.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.ParamSleepLocomotionLock);

                if (hasPoses)
                {
                    var toPoseExit = lockState.AddTransition(idle);
                    ConfigureInstantTransition(toPoseExit);
                    toPoseExit.AddCondition(AnimatorConditionMode.Greater, 0, PhotoGuideConstants.ParamSleepPose);
                }
            }

            // 2. 睡眠ポーズスロット (1..4)
            if (hasPoses)
            {
                int row = 1;
                for (int i = 0; i < avatarCtrl.sleepPoseSlots.Count; i++)
                {
                    var slot = avatarCtrl.sleepPoseSlots[i];
                    if (slot == null || slot.poseClip == null) continue;
                    int slotId = i + 1;

                    var st = AddState(sm, $"SleepPose_{slotId}", slot.poseClip, new Vector3(460, row * 70, 0));
#if VRC_SDK_AVATARS
                    var blend = st.AddStateMachineBehaviour<VRCPlayableLayerControl>();
                    blend.layer = VRC_PlayableLayerControl.BlendableLayer.Action;
                    blend.goalWeight = 1f;
                    blend.blendDuration = 0.25f;

                    if (slot.lockBodyTracking)
                    {
                        var trk = st.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
                        trk.trackingHead = VRC_AnimatorTrackingControl.TrackingType.Animation;
                        trk.trackingHip = VRC_AnimatorTrackingControl.TrackingType.Animation;
                        trk.trackingLeftFoot = VRC_AnimatorTrackingControl.TrackingType.Animation;
                        trk.trackingRightFoot = VRC_AnimatorTrackingControl.TrackingType.Animation;
                    }

                    if (slot.autoLockLocomotion)
                    {
                        var loco = st.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>();
                        loco.disableLocomotion = true;
                    }
#endif
                    var toSlot = idle.AddTransition(st);
                    ConfigureInstantTransition(toSlot);
                    toSlot.AddCondition(AnimatorConditionMode.Equals, slotId, PhotoGuideConstants.ParamSleepPose);

                    var backFromSlot = st.AddTransition(idle);
                    ConfigureInstantTransition(backFromSlot);
                    backFromSlot.AddCondition(AnimatorConditionMode.NotEqual, slotId, PhotoGuideConstants.ParamSleepPose);

                    row++;
                }
            }

            return controller;
        }

        /// <summary>
        /// VR睡眠 ローカル視界明るさ調整ディマー (IsLocal 限定・Motion Time で 0..1 無段階調光)。
        /// </summary>
        private static void BuildSleepDimmerLayer(
            AnimatorController controller,
            Transform avatarRoot,
            GameObject sleepDimmerObj,
            List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_SleepDimmer");
            var sm = layer.stateMachine;

            string dimmerPath = AvatarAnalysisUtility.GetRelativePath(avatarRoot, sleepDimmerObj.transform);

            var offClip = CreateActiveClip("PG_SleepDimmer_OFF", dimmerPath, false, generatedAssets);
            var blendClip = CreateClip("PG_SleepDimmer_Blend", generatedAssets);
            SetActiveCurve(blendClip, dimmerPath, true, 1.0f);

            var dimBinding = EditorCurveBinding.FloatCurve(dimmerPath, typeof(MeshRenderer), "material._Dimmer");
            var linearCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
            AnimationUtility.SetEditorCurve(blendClip, dimBinding, linearCurve);

            var offState = AddState(sm, "Off", offClip, new Vector3(240, 50, 0));
            var activeState = AddState(sm, "Dimming", blendClip, new Vector3(240, 150, 0));
            activeState.timeParameterActive = true;
            activeState.timeParameter = PhotoGuideConstants.ParamSleepDimmer;
            sm.defaultState = offState;

            var toDim = offState.AddTransition(activeState);
            ConfigureInstantTransition(toDim);
            toDim.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.VrcIsLocal);
            toDim.AddCondition(AnimatorConditionMode.Greater, 0.01f, PhotoGuideConstants.ParamSleepDimmer);

            var toOffVal = activeState.AddTransition(offState);
            ConfigureInstantTransition(toOffVal);
            toOffVal.AddCondition(AnimatorConditionMode.Less, 0.01f, PhotoGuideConstants.ParamSleepDimmer);

            var toOffRemote = activeState.AddTransition(offState);
            ConfigureInstantTransition(toOffRemote);
            toOffRemote.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.VrcIsLocal);
        }

        /// <summary>
        /// VRChat の仕様上 Humanoid マッスル（平行視線・指ポーズ）は Gesture レイヤーでのみ動作するため、
        /// 専用 Gesture AnimatorController として分離生成する。
        /// </summary>
        public static AnimatorController BuildGestureController(
            PhotoAvatarController avatarCtrl,
            List<Object> generatedAssets)
        {
            if (avatarCtrl == null || (!avatarCtrl.enableParallelGaze && !avatarCtrl.enableHandPoses))
            {
                return null;
            }

            var controller = new AnimatorController { name = "PG_Gesture_Generated" };
            generatedAssets.Add(controller);

            if (avatarCtrl.enableParallelGaze)
            {
                AddParam(controller, PhotoGuideConstants.ParamParallelGaze, AnimatorControllerParameterType.Bool);
                BuildParallelGazeLayer(controller, generatedAssets);
            }

            if (avatarCtrl.enableHandPoses)
            {
                AddParam(controller, PhotoGuideConstants.ParamHandPose, AnimatorControllerParameterType.Int);
                BuildHandPoseLayer(controller, generatedAssets);
            }

            return controller;
        }

        private static void BuildGuideRootVisibilityLayer(
            AnimatorController controller,
            Transform avatarRoot,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs,
            List<Object> generatedAssets)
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
            if (guide.localOnly)
            {
                toShow.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.VrcIsLocal);
            }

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

        /// <summary>
        /// 単一オブジェクト駆動: レシピIDに応じてグリッド・高さマーカー・指示プレートの位置/サイズ/シェーダープロパティを一括駆動する。
        /// </summary>
        private static void BuildSingleObjectRecipeLayer(
            AnimatorController controller,
            Transform avatarRoot,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs,
            float avatarHeight,
            List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_RecipeSelect");
            var sm = layer.stateMachine;

            string ringPath = guideObjs.DistanceRingObject != null
                ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.DistanceRingObject.transform) : null;
            string gridPath = guideObjs.GridObject != null
                ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.GridObject.transform) : null;
            string polePath = guideObjs.HeightPoleObject != null
                ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.HeightPoleObject.transform) : null;
            string barPath = guideObjs.HeightBarObject != null
                ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.HeightBarObject.transform) : null;
            string platePath = guideObjs.InstructionPlateRoot != null
                ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.InstructionPlateRoot.transform) : null;

            var noneClip = CreateClip("PG_Recipe_None", generatedAssets);
            foreach (var kv in guideObjs.RecipeTextObjects)
            {
                SetActiveCurve(noneClip, AvatarAnalysisUtility.GetRelativePath(avatarRoot, kv.Value.transform), false);
            }
            var noneState = AddState(sm, "None", noneClip, new Vector3(240, 0, 0));
            sm.defaultState = noneState;

            int row = 1;
            foreach (var recipe in guide.GetEnabledRecipes())
            {
                var clip = CreateClip($"PG_Recipe_{recipe.id:00}", generatedAssets);

                float targetDist = recipe.GetTargetDistance();
                float camHeight = recipe.GetCameraHeightMeters(avatarHeight);
                Vector2 dim = recipe.GetGridDimensions();

                // 1. 距離リングの推奨距離ハイライト
                if (!string.IsNullOrEmpty(ringPath) && !guide.questSimplifiedMode)
                {
                    SetFloatCurve(clip, ringPath, typeof(MeshRenderer), "material._ActiveTier", (float)recipe.distanceTier);
                }

                // 2. 三分割グリッド板の位置・サイズ・アスペクト比・フォーカス交点
                if (!string.IsNullOrEmpty(gridPath))
                {
                    SetTransformPosScale(clip, gridPath,
                        new Vector3(0f, camHeight, targetDist),
                        new Vector3(dim.x, dim.y, 1f));

                    if (!guide.questSimplifiedMode)
                    {
                        SetFloatCurve(clip, gridPath, typeof(MeshRenderer), "material._Aspect", dim.x / Mathf.Max(dim.y, 0.01f));
                        SetFloatCurve(clip, gridPath, typeof(MeshRenderer), "material._FocusPoint", (float)recipe.focusPoint);
                    }
                }

                // 3. 高さマーカー（グリッド左脇にオフセット配置して顔・レティクルを遮らない）
                float markerX = -(dim.x * 0.5f + 0.09f);
                if (!string.IsNullOrEmpty(polePath))
                {
                    SetTransformPosScale(clip, polePath,
                        new Vector3(markerX, camHeight * 0.5f, targetDist),
                        new Vector3(0.014f, Mathf.Max(camHeight, 0.05f), 0.014f));
                }
                if (!string.IsNullOrEmpty(barPath))
                {
                    SetTransformPosScale(clip, barPath,
                        new Vector3(markerX + 0.05f, camHeight, targetDist),
                        new Vector3(0.014f, 0.14f, 0.014f));
                }

                // 4. 指示プレートの位置・距離スケーリング・該当テキスト表示
                if (!string.IsNullOrEmpty(platePath))
                {
                    float plateScale = Mathf.Clamp(targetDist / 1.5f, 0.72f, 1.45f);
                    float plateY = Mathf.Max(0.22f, camHeight - dim.y * 0.5f - 0.16f * plateScale);
                    SetTransformPosScale(clip, platePath,
                        new Vector3(0f, plateY, targetDist),
                        Vector3.one * plateScale);

                    foreach (var kv in guideObjs.RecipeTextObjects)
                    {
                        SetActiveCurve(clip, AvatarAnalysisUtility.GetRelativePath(avatarRoot, kv.Value.transform), kv.Key == recipe.id);
                    }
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
            AnimatorController controller,
            Transform avatarRoot,
            string layerName,
            string paramName,
            GameObject target,
            List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, layerName);
            var sm = layer.stateMachine;

            string path = AvatarAnalysisUtility.GetRelativePath(avatarRoot, target.transform);
            var onClip = CreateActiveClip($"{layerName}_ON", path, true, generatedAssets);
            var offClip = CreateActiveClip($"{layerName}_OFF", path, false, generatedAssets);

            var onState = AddState(sm, "ON", onClip, new Vector3(250, 50, 0));
            var offState = AddState(sm, "OFF", offClip, new Vector3(250, 150, 0));
            sm.defaultState = onState;

            var toOff = onState.AddTransition(offState);
            ConfigureInstantTransition(toOff);
            toOff.AddCondition(AnimatorConditionMode.IfNot, 0, paramName);

            var toOn = offState.AddTransition(onState);
            ConfigureInstantTransition(toOn);
            toOn.AddCondition(AnimatorConditionMode.If, 0, paramName);
        }

        private static void BuildCountdownLayer(
            AnimatorController controller,
            Transform avatarRoot,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects guideObjs,
            List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_Countdown");
            var sm = layer.stateMachine;

            string p3 = guideObjs.Countdown3 != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Countdown3.transform) : null;
            string p2 = guideObjs.Countdown2 != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Countdown2.transform) : null;
            string p1 = guideObjs.Countdown1 != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.Countdown1.transform) : null;
            string pSnap = guideObjs.CountdownSnap != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.CountdownSnap.transform) : null;
            string pSender = guideObjs.TwoShotSenderObject != null ? AvatarAnalysisUtility.GetRelativePath(avatarRoot, guideObjs.TwoShotSenderObject.transform) : null;

            var idleClip = CreateCountdownClip("PG_CD_Idle", p3, p2, p1, pSnap, pSender, 0, false, generatedAssets);
            var s3Clip = CreateCountdownClip("PG_CD_3", p3, p2, p1, pSnap, pSender, 3, true, generatedAssets);
            var s2Clip = CreateCountdownClip("PG_CD_2", p3, p2, p1, pSnap, pSender, 2, false, generatedAssets);
            var s1Clip = CreateCountdownClip("PG_CD_1", p3, p2, p1, pSnap, pSender, 1, false, generatedAssets);
            var snapClip = CreateCountdownClip("PG_CD_Snap", p3, p2, p1, pSnap, pSender, 4, false, generatedAssets);

            var idle = AddState(sm, "Idle", idleClip, new Vector3(200, 50, 0));
            var st3 = AddState(sm, "Count3", s3Clip, new Vector3(450, 50, 0));
            var st2 = AddState(sm, "Count2", s2Clip, new Vector3(450, 120, 0));
            var st1 = AddState(sm, "Count1", s1Clip, new Vector3(450, 190, 0));
            var snap = AddState(sm, "SnapHold", snapClip, new Vector3(450, 260, 0));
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

        private static void BuildExpressionLayer(
            AnimatorController controller,
            Transform avatarRoot,
            PhotoAvatarController avatarCtrl,
            PhotoCompositionGuide guide,
            List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_ExpressionLock");
            var sm = layer.stateMachine;

            string facePath = AvatarAnalysisUtility.GetRelativePath(avatarRoot, avatarCtrl.faceMesh.transform);

            // WD OFF でも解除時に確実に0へ戻すため、使用中の全ブレンドシェイプを収集
            var usedShapes = new HashSet<string>();
            foreach (var map in avatarCtrl.expressionMappings)
            {
                foreach (var e in map.blendShapes)
                {
                    if (!string.IsNullOrEmpty(e.blendShapeName)) usedShapes.Add(e.blendShapeName);
                }
            }

            var offClip = CreateClip("PG_Expr_Off", generatedAssets);
            foreach (string shape in usedShapes)
            {
                SetFloatCurve(offClip, facePath, typeof(SkinnedMeshRenderer), $"blendShape.{shape}", 0f);
            }

            var idle = AddState(sm, "Off", offClip, new Vector3(220, 50, 0));
            sm.defaultState = idle;

            if (guide == null) return;

            int row = 1;
            foreach (var recipe in guide.GetEnabledRecipes())
            {
                var mapping = avatarCtrl.expressionMappings.Find(m => m.expressionType == recipe.recommendedExpression);
                if (mapping == null || mapping.blendShapes.Count == 0) continue;

                var clip = CreateClip($"PG_Expr_R{recipe.id:00}_{recipe.recommendedExpression}", generatedAssets);
                var activeWeights = new Dictionary<string, float>();
                foreach (var entry in mapping.blendShapes)
                {
                    if (!string.IsNullOrEmpty(entry.blendShapeName))
                        activeWeights[entry.blendShapeName] = entry.weight;
                }

                foreach (string shape in usedShapes)
                {
                    float w = activeWeights.TryGetValue(shape, out float val) ? val : 0f;
                    SetFloatCurve(clip, facePath, typeof(SkinnedMeshRenderer), $"blendShape.{shape}", w);
                }

                var st = AddState(sm, $"Expr_R{recipe.id:00}", clip, new Vector3(480, row * 55, 0));

                var toExpr = idle.AddTransition(st);
                ConfigureInstantTransition(toExpr);
                toExpr.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamExpressionLock);
                toExpr.AddCondition(AnimatorConditionMode.Equals, recipe.id, PhotoGuideConstants.ParamRecipeId);

                var backOff = st.AddTransition(idle);
                ConfigureInstantTransition(backOff);
                backOff.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.ParamExpressionLock);

                var backChanged = st.AddTransition(idle);
                ConfigureInstantTransition(backChanged);
                backChanged.AddCondition(AnimatorConditionMode.NotEqual, recipe.id, PhotoGuideConstants.ParamRecipeId);

                row++;
            }
        }

        private static void BuildParallelGazeLayer(AnimatorController controller, List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_ParallelGaze");
            var sm = layer.stateMachine;

            var emptyClip = CreateClip("PG_Gaze_Tracking", generatedAssets);
            var parallelClip = CreateClip("PG_Gaze_Parallel", generatedAssets);

            SetMuscleCurve(parallelClip, "Left Eye Down-Up", 0f);
            SetMuscleCurve(parallelClip, "Left Eye In-Out", 0f);
            SetMuscleCurve(parallelClip, "Right Eye Down-Up", 0f);
            SetMuscleCurve(parallelClip, "Right Eye In-Out", 0f);

            var trackingState = AddState(sm, "EyeTracking", emptyClip, new Vector3(240, 50, 0));
            var lockedState = AddState(sm, "ParallelLocked", parallelClip, new Vector3(240, 150, 0));
            sm.defaultState = trackingState;

#if VRC_SDK_AVATARS
            var trackEnable = trackingState.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
            trackEnable.trackingEyes = VRC_AnimatorTrackingControl.TrackingType.Tracking;

            var trackLock = lockedState.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
            trackLock.trackingEyes = VRC_AnimatorTrackingControl.TrackingType.Animation;
#endif

            var toLock = trackingState.AddTransition(lockedState);
            ConfigureInstantTransition(toLock);
            toLock.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamParallelGaze);

            var toUnlock = lockedState.AddTransition(trackingState);
            ConfigureInstantTransition(toUnlock);
            toUnlock.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.ParamParallelGaze);
        }

        private static void BuildPhysBoneFreezeLayer(
            AnimatorController controller,
            Transform avatarRoot,
            PhotoAvatarController avatarCtrl,
            List<Object> generatedAssets)
        {
#if VRC_SDK_AVATARS
            var uniquePhysBones = new HashSet<VRCPhysBone>();
            if (avatarCtrl.physBoneFreezeTargets != null && avatarCtrl.physBoneFreezeTargets.Count > 0)
            {
                foreach (var t in avatarCtrl.physBoneFreezeTargets)
                {
                    if (t == null) continue;
                    foreach (var pb in t.GetComponentsInChildren<VRCPhysBone>(true)) uniquePhysBones.Add(pb);
                }
            }
            else
            {
                foreach (var pb in avatarRoot.GetComponentsInChildren<VRCPhysBone>(true)) uniquePhysBones.Add(pb);
            }

            if (uniquePhysBones.Count == 0) return;

            var layer = CreateLayer(controller, "PG_PhysBoneFreeze");
            var sm = layer.stateMachine;

            var normalClip = CreateClip("PG_PB_Normal", generatedAssets);
            var freezeClip = CreateClip("PG_PB_Frozen", generatedAssets);

            // 同一Transform上の重複バインディングを避けるためパス単位で重複排除
            var animatedPaths = new HashSet<string>();
            foreach (var pb in uniquePhysBones)
            {
                if (pb == null) continue;
                string path = AvatarAnalysisUtility.GetRelativePath(avatarRoot, pb.transform);
                if (!animatedPaths.Add(path)) continue;

                SetFloatCurve(normalClip, path, typeof(VRCPhysBone), "m_Enabled", pb.enabled ? 1f : 0f);
                SetFloatCurve(freezeClip, path, typeof(VRCPhysBone), "m_Enabled", 0f);
            }

            var normalState = AddState(sm, "Normal", normalClip, new Vector3(240, 50, 0));
            var frozenState = AddState(sm, "Frozen", freezeClip, new Vector3(240, 150, 0));
            sm.defaultState = normalState;

            var toFreeze = normalState.AddTransition(frozenState);
            ConfigureInstantTransition(toFreeze);
            toFreeze.AddCondition(AnimatorConditionMode.If, 0, PhotoGuideConstants.ParamPhysBoneFreeze);

            var toNormal = frozenState.AddTransition(normalState);
            ConfigureInstantTransition(toNormal);
            toNormal.AddCondition(AnimatorConditionMode.IfNot, 0, PhotoGuideConstants.ParamPhysBoneFreeze);
#endif
        }

        private static void BuildHandPoseLayer(AnimatorController controller, List<Object> generatedAssets)
        {
            var layer = CreateLayer(controller, "PG_HandPose");
            var sm = layer.stateMachine;

            // WD OFF でも解除時に自然な中間位置へ戻す
            var defaultClip = CreateClip("PG_Hand_Default", generatedAssets);
            ApplyFingerPose(defaultClip, "Left", 0f, 0f, 0f, 0f, 0f);
            ApplyFingerPose(defaultClip, "Right", 0f, 0f, 0f, 0f, 0f);

            var defState = AddState(sm, "Default", defaultClip, new Vector3(220, 0, 0));
            sm.defaultState = defState;

            var poses = new (HandPoseType type, float thumb, float index, float middle, float ring, float little)[]
            {
                (HandPoseType.Peace,  -0.6f,  0.85f,  0.85f, -0.9f, -0.9f),
                (HandPoseType.CatPaw, -0.2f, -0.35f, -0.35f, -0.4f, -0.4f),
                (HandPoseType.Heart,   0.1f, -0.22f, -0.32f, -0.4f, -0.45f),
                (HandPoseType.Open,    0.7f,  0.92f,  0.92f,  0.92f,  0.92f),
                (HandPoseType.Fist,   -0.8f, -0.95f, -0.95f, -0.95f, -0.95f),
                (HandPoseType.Point,  -0.6f,  0.92f, -0.9f, -0.9f, -0.9f)
            };

            int row = 1;
            foreach (var p in poses)
            {
                var clip = CreateClip($"PG_Hand_{p.type}", generatedAssets);
                ApplyFingerPose(clip, "Left", p.thumb, p.index, p.middle, p.ring, p.little);
                ApplyFingerPose(clip, "Right", p.thumb, p.index, p.middle, p.ring, p.little);

                var st = AddState(sm, p.type.ToString(), clip, new Vector3(480, row * 55, 0));
                var tr = sm.AddAnyStateTransition(st);
                ConfigureInstantTransition(tr);
                tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.Equals, (int)p.type, PhotoGuideConstants.ParamHandPose);
                row++;
            }

            var toDef = sm.AddAnyStateTransition(defState);
            ConfigureInstantTransition(toDef);
            toDef.canTransitionToSelf = false;
            toDef.AddCondition(AnimatorConditionMode.Equals, 0, PhotoGuideConstants.ParamHandPose);
        }

        private static void ApplyFingerPose(AnimationClip clip, string side, float thumb, float index, float middle, float ring, float little)
        {
            SetFingerJoints(clip, side, "Thumb", thumb);
            SetFingerJoints(clip, side, "Index", index);
            SetFingerJoints(clip, side, "Middle", middle);
            SetFingerJoints(clip, side, "Ring", ring);
            SetFingerJoints(clip, side, "Little", little);
        }

        private static void SetFingerJoints(AnimationClip clip, string side, string finger, float val)
        {
            SetMuscleCurve(clip, $"{side} Hand.{finger}.1 Stretched", val);
            SetMuscleCurve(clip, $"{side} Hand.{finger}.2 Stretched", val);
            SetMuscleCurve(clip, $"{side} Hand.{finger}.3 Stretched", val);
        }

        private static AnimationClip CreateCountdownClip(
            string name,
            string p3, string p2, string p1, string pSnap, string pSender,
            int activeStage, bool senderOn,
            List<Object> generatedAssets)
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

        private static void SetMuscleCurve(AnimationClip clip, string muscleName, float value)
        {
            var binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f / 60f, value));
        }

        private static void AddParam(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            foreach (var p in controller.parameters)
            {
                if (p.name == name) return;
            }
            controller.AddParameter(name, type);
        }

        private static AnimatorControllerLayer CreateLayer(AnimatorController controller, string name)
        {
            var sm = new AnimatorStateMachine { name = name };
            var layer = new AnimatorControllerLayer
            {
                name = name,
                defaultWeight = 1f,
                stateMachine = sm
            };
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

        private static void ConfigureInstantTransition(AnimatorStateTransition tr)
        {
            tr.hasExitTime = false;
            tr.duration = 0f;
            tr.exitTime = 0f;
        }

        private static void ConfigureTimedTransition(AnimatorStateTransition tr, float exitTime)
        {
            tr.hasExitTime = true;
            tr.exitTime = exitTime;
            tr.duration = 0f;
        }
    }
}
