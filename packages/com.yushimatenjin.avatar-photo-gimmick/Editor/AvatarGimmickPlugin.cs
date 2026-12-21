#if HAS_NDMF && HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
using System.Collections.Generic;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;

[assembly: ExportsPlugin(typeof(Yushimatenjin.AvatarPhotoGimmick.Editor.AvatarGimmickPlugin))]

namespace Yushimatenjin.AvatarPhotoGimmick.Editor
{
    public class AvatarGimmickPlugin : Plugin<AvatarGimmickPlugin>
    {
        public override string QualifiedName => AvatarGimmickConstants.PackageName;
        public override string DisplayName => "VRC Avatar Photo Gimmick (yushimatenjin)";

        protected override void Configure()
        {
            InPhase(BuildPhase.Generating)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Generate VRC Avatar Photo Gimmick", ctx =>
                {
                    var root = ctx.AvatarRootObject;
                    if (root == null) return;
                    var gimmick = root.GetComponentInChildren<AvatarPhotoGimmick>(true);
                    if (gimmick == null) return;

                    var assets = new List<Object>();
                    var fx = BuildFx(root.transform, gimmick, assets);
                    var gesture = BuildGesture(gimmick, assets);

                    var host = new GameObject("__AvatarPhotoGimmick_MA");
                    host.transform.SetParent(root.transform, false);

                    if (fx != null) AddMerge(host, fx, VRCAvatarDescriptor.AnimLayerType.FX);
                    if (gesture != null) AddMerge(host, gesture, VRCAvatarDescriptor.AnimLayerType.Gesture);

                    var maParams = host.AddComponent<ModularAvatarParameters>();
                    maParams.parameters = BuildParams(gimmick);

                    var menuInstaller = host.AddComponent<ModularAvatarMenuInstaller>();
                    menuInstaller.menuToAppend = BuildMenu(gimmick, assets);

                    foreach (var a in assets) if (a != null) ctx.AssetSaver.SaveAsset(a);
                });
        }

        private static AnimatorController BuildFx(Transform root, AvatarPhotoGimmick g, List<Object> assets)
        {
            bool hasExpr = g.enableExpressionLock && g.faceMesh != null;
            bool hasPb = g.enablePhysBoneFreeze;
            if (!hasExpr && !hasPb) return null;

            var ctrl = new AnimatorController { name = "AG_FX_Generated" };
            assets.Add(ctrl);

            if (hasExpr)
            {
                ctrl.AddParameter(AvatarGimmickConstants.ParamExpressionId, AnimatorControllerParameterType.Int);
                BuildExpressionLayer(ctrl, root, g, assets);
            }
            if (hasPb)
            {
                ctrl.AddParameter(AvatarGimmickConstants.ParamPhysBoneFreeze, AnimatorControllerParameterType.Bool);
                BuildPhysBoneLayer(ctrl, root, g, assets);
            }
            return ctrl;
        }

        private static AnimatorController BuildGesture(AvatarPhotoGimmick g, List<Object> assets)
        {
            if (!g.enableParallelGaze && !g.enableHandPoses) return null;

            var ctrl = new AnimatorController { name = "AG_Gesture_Generated" };
            assets.Add(ctrl);

            if (g.enableParallelGaze)
            {
                ctrl.AddParameter(AvatarGimmickConstants.ParamParallelGaze, AnimatorControllerParameterType.Bool);
                var sm = AddLayer(ctrl, "AG_ParallelGaze");
                var offClip = CreateClip("AG_Gaze_Off", assets);
                var onClip = CreateClip("AG_Gaze_Parallel", assets);
                SetMuscle(onClip, "Left Eye Down-Up", 0f);
                SetMuscle(onClip, "Left Eye In-Out", 0f);
                SetMuscle(onClip, "Right Eye Down-Up", 0f);
                SetMuscle(onClip, "Right Eye In-Out", 0f);

                var stOff = AddState(sm, "Tracking", offClip, new Vector3(220, 50, 0));
                var stOn = AddState(sm, "Locked", onClip, new Vector3(220, 150, 0));
                sm.defaultState = stOff;

                stOff.AddStateMachineBehaviour<VRCAnimatorTrackingControl>().trackingEyes = VRC_AnimatorTrackingControl.TrackingType.Tracking;
                stOn.AddStateMachineBehaviour<VRCAnimatorTrackingControl>().trackingEyes = VRC_AnimatorTrackingControl.TrackingType.Animation;

                Instant(stOff.AddTransition(stOn)).AddCondition(AnimatorConditionMode.If, 0, AvatarGimmickConstants.ParamParallelGaze);
                Instant(stOn.AddTransition(stOff)).AddCondition(AnimatorConditionMode.IfNot, 0, AvatarGimmickConstants.ParamParallelGaze);
            }

            if (g.enableHandPoses)
            {
                ctrl.AddParameter(AvatarGimmickConstants.ParamHandPose, AnimatorControllerParameterType.Int);
                var sm = AddLayer(ctrl, "AG_HandPose");
                var defClip = CreateClip("AG_Hand_Default", assets);
                ApplyHand(defClip, "Left", 0f, 0f, 0f, 0f, 0f);
                ApplyHand(defClip, "Right", 0f, 0f, 0f, 0f, 0f);
                var stDef = AddState(sm, "Default", defClip, new Vector3(220, 0, 0));
                sm.defaultState = stDef;

                var poses = new (AvatarHandPoseType type, float t, float i, float m, float r, float l)[]
                {
                    (AvatarHandPoseType.Peace, -0.6f, 0.85f, 0.85f, -0.9f, -0.9f),
                    (AvatarHandPoseType.CatPaw, -0.2f, -0.35f, -0.35f, -0.4f, -0.4f),
                    (AvatarHandPoseType.Heart, 0.1f, -0.22f, -0.32f, -0.4f, -0.45f),
                    (AvatarHandPoseType.Open, 0.7f, 0.92f, 0.92f, 0.92f, 0.92f),
                    (AvatarHandPoseType.Fist, -0.8f, -0.95f, -0.95f, -0.95f, -0.95f),
                    (AvatarHandPoseType.Point, -0.6f, 0.92f, -0.9f, -0.9f, -0.9f)
                };

                int row = 1;
                foreach (var p in poses)
                {
                    var clip = CreateClip($"AG_Hand_{p.type}", assets);
                    ApplyHand(clip, "Left", p.t, p.i, p.m, p.r, p.l);
                    ApplyHand(clip, "Right", p.t, p.i, p.m, p.r, p.l);
                    var st = AddState(sm, p.type.ToString(), clip, new Vector3(480, row++ * 55, 0));
                    var tr = Instant(sm.AddAnyStateTransition(st));
                    tr.canTransitionToSelf = false;
                    tr.AddCondition(AnimatorConditionMode.Equals, (int)p.type, AvatarGimmickConstants.ParamHandPose);
                }

                var toDef = Instant(sm.AddAnyStateTransition(stDef));
                toDef.canTransitionToSelf = false;
                toDef.AddCondition(AnimatorConditionMode.Equals, 0, AvatarGimmickConstants.ParamHandPose);
            }

            return ctrl;
        }

        private static void BuildExpressionLayer(AnimatorController ctrl, Transform root, AvatarPhotoGimmick g, List<Object> assets)
        {
            var sm = AddLayer(ctrl, "AG_ExpressionLock");
            string facePath = GetRelativePath(root, g.faceMesh.transform);

            var allShapes = new HashSet<string>();
            foreach (var m in g.expressionMappings)
                foreach (var e in m.blendShapes)
                    if (!string.IsNullOrEmpty(e.blendShapeName)) allShapes.Add(e.blendShapeName);

            var offClip = CreateClip("AG_Expr_Off", assets);
            foreach (var s in allShapes) SetFloat(offClip, facePath, typeof(SkinnedMeshRenderer), $"blendShape.{s}", 0f);
            var stOff = AddState(sm, "Off", offClip, new Vector3(220, 0, 0));
            sm.defaultState = stOff;

            int row = 1;
            foreach (var m in g.expressionMappings)
            {
                if (m.blendShapes.Count == 0) continue;
                var clip = CreateClip($"AG_Expr_{m.expressionType}", assets);
                var weights = new Dictionary<string, float>();
                foreach (var e in m.blendShapes) if (!string.IsNullOrEmpty(e.blendShapeName)) weights[e.blendShapeName] = e.weight;
                foreach (var s in allShapes) SetFloat(clip, facePath, typeof(SkinnedMeshRenderer), $"blendShape.{s}", weights.TryGetValue(s, out float w) ? w : 0f);

                var st = AddState(sm, m.expressionType.ToString(), clip, new Vector3(480, row++ * 55, 0));
                var tr = Instant(sm.AddAnyStateTransition(st));
                tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.Equals, (int)m.expressionType, AvatarGimmickConstants.ParamExpressionId);
            }

            var toOff = Instant(sm.AddAnyStateTransition(stOff));
            toOff.canTransitionToSelf = false;
            toOff.AddCondition(AnimatorConditionMode.Equals, 0, AvatarGimmickConstants.ParamExpressionId);
        }

        private static void BuildPhysBoneLayer(AnimatorController ctrl, Transform root, AvatarPhotoGimmick g, List<Object> assets)
        {
            var pbs = new HashSet<VRCPhysBone>();
            if (g.physBoneFreezeTargets != null && g.physBoneFreezeTargets.Count > 0)
            {
                foreach (var t in g.physBoneFreezeTargets)
                    if (t != null) foreach (var pb in t.GetComponentsInChildren<VRCPhysBone>(true)) pbs.Add(pb);
            }
            else
            {
                foreach (var pb in root.GetComponentsInChildren<VRCPhysBone>(true)) pbs.Add(pb);
            }
            if (pbs.Count == 0) return;

            var sm = AddLayer(ctrl, "AG_PhysBoneFreeze");
            var norm = CreateClip("AG_PB_Normal", assets);
            var froz = CreateClip("AG_PB_Frozen", assets);
            var seen = new HashSet<string>();
            foreach (var pb in pbs)
            {
                string path = GetRelativePath(root, pb.transform);
                if (!seen.Add(path)) continue;
                SetFloat(norm, path, typeof(VRCPhysBone), "m_Enabled", pb.enabled ? 1f : 0f);
                SetFloat(froz, path, typeof(VRCPhysBone), "m_Enabled", 0f);
            }
            var stNorm = AddState(sm, "Normal", norm, new Vector3(220, 50, 0));
            var stFroz = AddState(sm, "Frozen", froz, new Vector3(220, 150, 0));
            sm.defaultState = stNorm;
            Instant(stNorm.AddTransition(stFroz)).AddCondition(AnimatorConditionMode.If, 0, AvatarGimmickConstants.ParamPhysBoneFreeze);
            Instant(stFroz.AddTransition(stNorm)).AddCondition(AnimatorConditionMode.IfNot, 0, AvatarGimmickConstants.ParamPhysBoneFreeze);
        }

        private static List<ParameterConfig> BuildParams(AvatarPhotoGimmick g)
        {
            var list = new List<ParameterConfig>();
            if (g.enableExpressionLock) list.Add(new ParameterConfig { nameOrPrefix = AvatarGimmickConstants.ParamExpressionId, syncType = ParameterSyncType.Int });
            if (g.enableParallelGaze) list.Add(new ParameterConfig { nameOrPrefix = AvatarGimmickConstants.ParamParallelGaze, syncType = ParameterSyncType.Bool });
            if (g.enablePhysBoneFreeze) list.Add(new ParameterConfig { nameOrPrefix = AvatarGimmickConstants.ParamPhysBoneFreeze, syncType = ParameterSyncType.Bool });
            if (g.enableHandPoses) list.Add(new ParameterConfig { nameOrPrefix = AvatarGimmickConstants.ParamHandPose, syncType = ParameterSyncType.Int });
            return list;
        }

        private static VRCExpressionsMenu BuildMenu(AvatarPhotoGimmick g, List<Object> assets)
        {
            var top = CreateMenu("AG_Menu_Top", assets);
            var main = CreateMenu("AG_Menu_Main", assets);

            if (g.enableExpressionLock)
            {
                var exprSub = CreateMenu("AG_Menu_Expr", assets);
                AddIntToggle(exprSub, "表情解除", AvatarGimmickConstants.ParamExpressionId, 0);
                AddIntToggle(exprSub, "笑顔", AvatarGimmickConstants.ParamExpressionId, (int)AvatarExpressionType.Smile);
                AddIntToggle(exprSub, "ウインク", AvatarGimmickConstants.ParamExpressionId, (int)AvatarExpressionType.Wink);
                AddIntToggle(exprSub, "眠そう", AvatarGimmickConstants.ParamExpressionId, (int)AvatarExpressionType.Sleepy);
                AddIntToggle(exprSub, "驚き", AvatarGimmickConstants.ParamExpressionId, (int)AvatarExpressionType.Surprised);
                AddIntToggle(exprSub, "照れ", AvatarGimmickConstants.ParamExpressionId, (int)AvatarExpressionType.Blush);
                AddIntToggle(exprSub, "すまし", AvatarGimmickConstants.ParamExpressionId, (int)AvatarExpressionType.Cool);
                main.controls.Add(new VRCExpressionsMenu.Control { name = "表情ロック", type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = exprSub });
            }

            if (g.enableParallelGaze) AddIntToggle(main, "平行視線", AvatarGimmickConstants.ParamParallelGaze, 1);
            if (g.enablePhysBoneFreeze) AddIntToggle(main, "揺れ物固定", AvatarGimmickConstants.ParamPhysBoneFreeze, 1);

            if (g.enableHandPoses)
            {
                var handSub = CreateMenu("AG_Menu_Hand", assets);
                AddIntToggle(handSub, "通常", AvatarGimmickConstants.ParamHandPose, 0);
                AddIntToggle(handSub, "ピース", AvatarGimmickConstants.ParamHandPose, (int)AvatarHandPoseType.Peace);
                AddIntToggle(handSub, "猫手", AvatarGimmickConstants.ParamHandPose, (int)AvatarHandPoseType.CatPaw);
                AddIntToggle(handSub, "ハート", AvatarGimmickConstants.ParamHandPose, (int)AvatarHandPoseType.Heart);
                AddIntToggle(handSub, "パー", AvatarGimmickConstants.ParamHandPose, (int)AvatarHandPoseType.Open);
                AddIntToggle(handSub, "グー", AvatarGimmickConstants.ParamHandPose, (int)AvatarHandPoseType.Fist);
                AddIntToggle(handSub, "指差し", AvatarGimmickConstants.ParamHandPose, (int)AvatarHandPoseType.Point);
                main.controls.Add(new VRCExpressionsMenu.Control { name = "手の形", type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = handSub });
            }

            top.controls.Add(new VRCExpressionsMenu.Control { name = AvatarGimmickConstants.MenuRootName, type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = main });
            return top;
        }

        private static void AddMerge(GameObject host, AnimatorController ctrl, VRCAvatarDescriptor.AnimLayerType type)
        {
            var m = host.AddComponent<ModularAvatarMergeAnimator>();
            m.animator = ctrl; m.layerType = type; m.pathMode = MergeAnimatorPathMode.Absolute; m.matchAvatarWriteDefaults = true;
        }

        private static VRCExpressionsMenu CreateMenu(string name, List<Object> assets) { var m = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); m.name = name; assets.Add(m); return m; }
        private static void AddIntToggle(VRCExpressionsMenu menu, string label, string param, int val) => menu.controls.Add(new VRCExpressionsMenu.Control { name = label, type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = new VRCExpressionsMenu.Control.Parameter { name = param }, value = val });
        private static AnimationClip CreateClip(string name, List<Object> assets) { var c = new AnimationClip { name = name }; assets.Add(c); return c; }
        private static AnimatorStateMachine AddLayer(AnimatorController ctrl, string name) { var sm = new AnimatorStateMachine { name = name }; ctrl.AddLayer(new AnimatorControllerLayer { name = name, defaultWeight = 1f, stateMachine = sm }); return sm; }
        private static AnimatorState AddState(AnimatorStateMachine sm, string name, Motion m, Vector3 pos) { var s = sm.AddState(name, pos); s.motion = m; s.writeDefaultValues = false; return s; }
        private static AnimatorStateTransition Instant(AnimatorStateTransition t) { t.hasExitTime = false; t.duration = 0f; return t; }
        private static void SetFloat(AnimationClip c, string path, System.Type type, string prop, float v) => AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, type, prop), AnimationCurve.Constant(0f, 1f / 60f, v));
        private static void SetMuscle(AnimationClip c, string m, float v) => SetFloat(c, string.Empty, typeof(Animator), m, v);
        private static void ApplyHand(AnimationClip c, string side, float t, float i, float m, float r, float l) { SetFinger(c, side, "Thumb", t); SetFinger(c, side, "Index", i); SetFinger(c, side, "Middle", m); SetFinger(c, side, "Ring", r); SetFinger(c, side, "Little", l); }
        private static void SetFinger(AnimationClip c, string s, string f, float v) { SetMuscle(c, $"{s} Hand.{f}.1 Stretched", v); SetMuscle(c, $"{s} Hand.{f}.2 Stretched", v); SetMuscle(c, $"{s} Hand.{f}.3 Stretched", v); }
        private static string GetRelativePath(Transform root, Transform target) { var p = new List<string>(); while (target != null && target != root) { p.Add(target.name); target = target.parent; } p.Reverse(); return string.Join("/", p); }
    }
}
#endif
