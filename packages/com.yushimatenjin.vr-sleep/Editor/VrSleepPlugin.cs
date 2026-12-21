#if HAS_NDMF && HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
using System.Collections.Generic;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase;

[assembly: ExportsPlugin(typeof(Yushimatenjin.VrSleep.Editor.VrSleepPlugin))]

namespace Yushimatenjin.VrSleep.Editor
{
    public class VrSleepPlugin : Plugin<VrSleepPlugin>
    {
        public override string QualifiedName => VrSleepConstants.PackageName;
        public override string DisplayName => "VRC Sleep Support (yushimatenjin)";

        protected override void Configure()
        {
            InPhase(BuildPhase.Generating)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Generate VRC Sleep Support", ctx =>
                {
                    var root = ctx.AvatarRootObject;
                    if (root == null) return;
                    var sleep = root.GetComponentInChildren<VrSleepSupport>(true);
                    if (sleep == null) return;

                    var assets = new List<Object>();
                    GameObject dimmerObj = sleep.enableLocalDimmer ? BuildDimmerCube(root.transform, sleep.questSimplifiedMode, assets) : null;
                    AnimatorController fx = dimmerObj != null ? BuildDimmerFx(root.transform, dimmerObj, assets) : null;
                    AnimatorController action = BuildSleepAction(sleep, assets);

                    var host = new GameObject("__VrSleepSupport_MA");
                    host.transform.SetParent(root.transform, false);

                    if (fx != null) AddMerge(host, fx, VRCAvatarDescriptor.AnimLayerType.FX);
                    if (action != null) AddMerge(host, action, VRCAvatarDescriptor.AnimLayerType.Action);

                    var maParams = host.AddComponent<ModularAvatarParameters>();
                    maParams.parameters = BuildParams(sleep);

                    var menuInstaller = host.AddComponent<ModularAvatarMenuInstaller>();
                    menuInstaller.menuToAppend = BuildMenu(sleep, assets);

                    foreach (var a in assets) if (a != null) ctx.AssetSaver.SaveAsset(a);
                });
        }

        private static GameObject BuildDimmerCube(Transform avatarRoot, bool questMode, List<Object> assets)
        {
            Transform parent = avatarRoot;
            var anim = avatarRoot.GetComponent<Animator>();
            if (anim != null && anim.isHuman)
            {
                Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
                if (head != null) parent = head;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "__VrSleep_LocalDimmer";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.45f;
            go.SetActive(false);

            string shaderName = questMode ? "VRChat/Mobile/Particles/Alpha Blended" : "Yushimatenjin/VrSleep/SleepDimmer";
            var mat = new Material(Shader.Find(shaderName) ?? Shader.Find("Unlit/Transparent")) { name = "VS_SleepDimmer_Mat" };
            if (!questMode && mat.HasProperty("_Dimmer")) mat.SetFloat("_Dimmer", 0f);
            assets.Add(mat);

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private static AnimatorController BuildDimmerFx(Transform root, GameObject dimmer, List<Object> assets)
        {
            var ctrl = new AnimatorController { name = "VS_FX_Dimmer" };
            assets.Add(ctrl);
            ctrl.AddParameter(VrSleepConstants.VrcIsLocal, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(VrSleepConstants.ParamDimmer, AnimatorControllerParameterType.Float);

            var sm = AddLayer(ctrl, "VS_LocalDimmer");
            string path = GetRelativePath(root, dimmer.transform);

            var offClip = CreateClip("VS_Dimmer_Off", assets);
            SetActive(offClip, path, false, 1f / 60f);

            var dimClip = CreateClip("VS_Dimmer_Blend", assets);
            SetActive(dimClip, path, true, 1f);
            AnimationUtility.SetEditorCurve(
                dimClip,
                EditorCurveBinding.FloatCurve(path, typeof(MeshRenderer), "material._Dimmer"),
                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f)));

            var stOff = AddState(sm, "Off", offClip, new Vector3(220, 50, 0));
            var stDim = AddState(sm, "Dimming", dimClip, new Vector3(220, 150, 0));
            stDim.timeParameterActive = true;
            stDim.timeParameter = VrSleepConstants.ParamDimmer;
            sm.defaultState = stOff;

            var toDim = Instant(stOff.AddTransition(stDim));
            toDim.AddCondition(AnimatorConditionMode.If, 0, VrSleepConstants.VrcIsLocal);
            toDim.AddCondition(AnimatorConditionMode.Greater, 0.01f, VrSleepConstants.ParamDimmer);

            Instant(stDim.AddTransition(stOff)).AddCondition(AnimatorConditionMode.Less, 0.01f, VrSleepConstants.ParamDimmer);
            Instant(stDim.AddTransition(stOff)).AddCondition(AnimatorConditionMode.IfNot, 0, VrSleepConstants.VrcIsLocal);

            return ctrl;
        }

        private static AnimatorController BuildSleepAction(VrSleepSupport sleep, List<Object> assets)
        {
            bool hasLock = sleep.enableLocomotionLock;
            bool hasPoses = sleep.HasAnyPoseClip();
            if (!hasLock && !hasPoses) return null;

            var ctrl = new AnimatorController { name = "VS_Action_Sleep" };
            assets.Add(ctrl);
            if (hasLock) ctrl.AddParameter(VrSleepConstants.ParamMoveLock, AnimatorControllerParameterType.Bool);
            if (hasPoses) ctrl.AddParameter(VrSleepConstants.ParamSleepPose, AnimatorControllerParameterType.Int);

            var sm = AddLayer(ctrl, "VS_SleepAction");
            var idle = AddState(sm, "Idle", CreateClip("VS_Idle", assets), new Vector3(200, 50, 0));
            sm.defaultState = idle;

            var idleBlend = idle.AddStateMachineBehaviour<VRCPlayableLayerControl>();
            idleBlend.layer = VRC_PlayableLayerControl.BlendableLayer.Action;
            idleBlend.goalWeight = 0f; idleBlend.blendDuration = 0.25f;

            var idleTrack = idle.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
            idleTrack.trackingHead = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingHip = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingLeftFoot = VRC_AnimatorTrackingControl.TrackingType.Tracking;
            idleTrack.trackingRightFoot = VRC_AnimatorTrackingControl.TrackingType.Tracking;

            idle.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>().disableLocomotion = false;

            if (hasLock)
            {
                var stLock = AddState(sm, "MoveLock", CreateClip("VS_MoveLock", assets), new Vector3(460, 0, 0));
                stLock.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>().disableLocomotion = true;

                var toLock = Instant(idle.AddTransition(stLock));
                toLock.AddCondition(AnimatorConditionMode.If, 0, VrSleepConstants.ParamMoveLock);
                if (hasPoses) toLock.AddCondition(AnimatorConditionMode.Equals, 0, VrSleepConstants.ParamSleepPose);

                Instant(stLock.AddTransition(idle)).AddCondition(AnimatorConditionMode.IfNot, 0, VrSleepConstants.ParamMoveLock);
                if (hasPoses) Instant(stLock.AddTransition(idle)).AddCondition(AnimatorConditionMode.Greater, 0, VrSleepConstants.ParamSleepPose);
            }

            if (hasPoses)
            {
                int row = 1;
                for (int i = 0; i < sleep.poseSlots.Count && i < 4; i++)
                {
                    var slot = sleep.poseSlots[i];
                    if (slot == null || slot.poseClip == null) continue;
                    int id = i + 1;
                    var st = AddState(sm, $"SleepPose_{id}", slot.poseClip, new Vector3(460, row++ * 70, 0));

                    var b = st.AddStateMachineBehaviour<VRCPlayableLayerControl>();
                    b.layer = VRC_PlayableLayerControl.BlendableLayer.Action;
                    b.goalWeight = 1f; b.blendDuration = 0.25f;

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
                        st.AddStateMachineBehaviour<VRCAnimatorLocomotionControl>().disableLocomotion = true;
                    }

                    Instant(idle.AddTransition(st)).AddCondition(AnimatorConditionMode.Equals, id, VrSleepConstants.ParamSleepPose);
                    Instant(st.AddTransition(idle)).AddCondition(AnimatorConditionMode.NotEqual, id, VrSleepConstants.ParamSleepPose);
                }
            }

            return ctrl;
        }

        private static List<ParameterConfig> BuildParams(VrSleepSupport s)
        {
            var list = new List<ParameterConfig>();
            if (s.enableLocomotionLock) list.Add(new ParameterConfig { nameOrPrefix = VrSleepConstants.ParamMoveLock, syncType = ParameterSyncType.Bool });
            if (s.HasAnyPoseClip()) list.Add(new ParameterConfig { nameOrPrefix = VrSleepConstants.ParamSleepPose, syncType = ParameterSyncType.Int });
            if (s.enableLocalDimmer) list.Add(new ParameterConfig { nameOrPrefix = VrSleepConstants.ParamDimmer, syncType = ParameterSyncType.Float, localOnly = true });
            return list;
        }

        private static VRCExpressionsMenu BuildMenu(VrSleepSupport s, List<Object> assets)
        {
            var top = CreateMenu("VS_Menu_Top", assets);
            var main = CreateMenu("VS_Menu_Main", assets);

            if (s.enableLocomotionLock)
            {
                main.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "移動固定ロック",
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = VrSleepConstants.ParamMoveLock },
                    value = 1f
                });
            }

            if (s.enableLocalDimmer)
            {
                main.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "明るさ調整 (自分のみ)",
                    type = VRCExpressionsMenu.Control.ControlType.RadialPuppet,
                    subParameters = new[] { new VRCExpressionsMenu.Control.Parameter { name = VrSleepConstants.ParamDimmer } }
                });
            }

            if (s.HasAnyPoseClip())
            {
                main.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = "睡眠ポーズ解除",
                    type = VRCExpressionsMenu.Control.ControlType.Toggle,
                    parameter = new VRCExpressionsMenu.Control.Parameter { name = VrSleepConstants.ParamSleepPose },
                    value = 0f
                });
                for (int i = 0; i < s.poseSlots.Count && i < 4; i++)
                {
                    var slot = s.poseSlots[i];
                    if (slot == null || slot.poseClip == null) continue;
                    main.controls.Add(new VRCExpressionsMenu.Control
                    {
                        name = string.IsNullOrEmpty(slot.displayName) ? $"睡眠ポーズ {i + 1}" : slot.displayName,
                        type = VRCExpressionsMenu.Control.ControlType.Toggle,
                        parameter = new VRCExpressionsMenu.Control.Parameter { name = VrSleepConstants.ParamSleepPose },
                        value = i + 1
                    });
                }
            }

            top.controls.Add(new VRCExpressionsMenu.Control { name = VrSleepConstants.MenuRootName, type = VRCExpressionsMenu.Control.ControlType.SubMenu, subMenu = main });
            return top;
        }

        private static void AddMerge(GameObject host, AnimatorController ctrl, VRCAvatarDescriptor.AnimLayerType type)
        {
            var m = host.AddComponent<ModularAvatarMergeAnimator>();
            m.animator = ctrl; m.layerType = type; m.pathMode = MergeAnimatorPathMode.Absolute; m.matchAvatarWriteDefaults = true;
        }

        private static VRCExpressionsMenu CreateMenu(string name, List<Object> assets) { var m = ScriptableObject.CreateInstance<VRCExpressionsMenu>(); m.name = name; assets.Add(m); return m; }
        private static AnimationClip CreateClip(string name, List<Object> assets) { var c = new AnimationClip { name = name }; assets.Add(c); return c; }
        private static AnimatorStateMachine AddLayer(AnimatorController ctrl, string name) { var sm = new AnimatorStateMachine { name = name }; ctrl.AddLayer(new AnimatorControllerLayer { name = name, defaultWeight = 1f, stateMachine = sm }); return sm; }
        private static AnimatorState AddState(AnimatorStateMachine sm, string name, Motion m, Vector3 pos) { var s = sm.AddState(name, pos); s.motion = m; s.writeDefaultValues = false; return s; }
        private static AnimatorStateTransition Instant(AnimatorStateTransition t) { t.hasExitTime = false; t.duration = 0f; return t; }
        private static void SetActive(AnimationClip c, string path, bool active, float dur) => AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(GameObject), "m_IsActive"), AnimationCurve.Constant(0f, dur, active ? 1f : 0f));
        private static string GetRelativePath(Transform root, Transform target) { var p = new List<string>(); while (target != null && target != root) { p.Add(target.name); target = target.parent; } p.Reverse(); return string.Join("/", p); }
    }
}
#endif
