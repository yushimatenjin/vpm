#if HAS_NDMF && HAS_MODULAR_AVATAR && VRC_SDK_AVATARS
using System;
using System.Collections.Generic;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

[assembly: ExportsPlugin(typeof(Yushimatenjin.LilToonBrightness.Editor.LilToonBrightnessPlugin))]

namespace Yushimatenjin.LilToonBrightness.Editor
{
    public class LilToonBrightnessPlugin : Plugin<LilToonBrightnessPlugin>
    {
        public override string QualifiedName => LilToonBrightnessConstants.PackageName;
        public override string DisplayName => "VRC lilToon Brightness (yushimatenjin)";

        private struct PropertyControlDef
        {
            public string ParamName;
            public string PropertyName;
            public string MenuLabel;
            public string ClipName;
            public float DefaultNormalized;
        }

        protected override void Configure()
        {
            InPhase(BuildPhase.Generating)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Generate VRC lilToon Brightness", ctx =>
                {
                    var root = ctx.AvatarRootObject;
                    if (root == null) return;

                    var config = root.GetComponentInChildren<LilToonBrightnessControl>(true);
                    if (config == null || !config.HasAnyEnabledControl()) return;

                    var defs = CollectEnabledDefinitions(config);
                    if (defs.Count == 0) return;

                    var assets = new List<UnityEngine.Object>();
                    var fx = BuildFxController(root.transform, config, defs, assets);
                    if (fx == null) return;

                    var host = new GameObject("__LilToonBrightness_MA");
                    host.transform.SetParent(root.transform, false);

                    var merge = host.AddComponent<ModularAvatarMergeAnimator>();
                    merge.animator = fx;
                    merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
                    merge.pathMode = MergeAnimatorPathMode.Absolute;
                    merge.matchAvatarWriteDefaults = true;

                    var maParams = host.AddComponent<ModularAvatarParameters>();
                    maParams.parameters = BuildParameters(config, defs);

                    var menuInstaller = host.AddComponent<ModularAvatarMenuInstaller>();
                    menuInstaller.menuToAppend = BuildMenu(config, defs, assets);

                    foreach (var a in assets)
                    {
                        if (a != null) ctx.AssetSaver.SaveAsset(a);
                    }
                });
        }

        private static List<PropertyControlDef> CollectEnabledDefinitions(LilToonBrightnessControl config)
        {
            var defs = new List<PropertyControlDef>();
            if (config.enableMinLimit)
            {
                defs.Add(new PropertyControlDef
                {
                    ParamName = LilToonBrightnessConstants.ParamMinLimit,
                    PropertyName = LilToonBrightnessConstants.PropMinLimit,
                    MenuLabel = "明るさ下限 (0-100%)",
                    ClipName = "LTB_MinLimit",
                    DefaultNormalized = Mathf.Clamp01(config.defaultMinLimitPct / 100f)
                });
            }
            if (config.enableMaxLimit)
            {
                defs.Add(new PropertyControlDef
                {
                    ParamName = LilToonBrightnessConstants.ParamMaxLimit,
                    PropertyName = LilToonBrightnessConstants.PropMaxLimit,
                    MenuLabel = "明るさ上限 (0-100%)",
                    ClipName = "LTB_MaxLimit",
                    DefaultNormalized = Mathf.Clamp01(config.defaultMaxLimitPct / 100f)
                });
            }
            if (config.enableMonochrome)
            {
                defs.Add(new PropertyControlDef
                {
                    ParamName = LilToonBrightnessConstants.ParamMonochrome,
                    PropertyName = LilToonBrightnessConstants.PropMonochrome,
                    MenuLabel = "モノクロ照明 (0-100%)",
                    ClipName = "LTB_Monochrome",
                    DefaultNormalized = Mathf.Clamp01(config.defaultMonochromePct / 100f)
                });
            }
            if (config.enableAsUnlit)
            {
                defs.Add(new PropertyControlDef
                {
                    ParamName = LilToonBrightnessConstants.ParamAsUnlit,
                    PropertyName = LilToonBrightnessConstants.PropAsUnlit,
                    MenuLabel = "Unlit化 (0-100%)",
                    ClipName = "LTB_AsUnlit",
                    DefaultNormalized = Mathf.Clamp01(config.defaultAsUnlitPct / 100f)
                });
            }
            return defs;
        }

        private static AnimatorController BuildFxController(
            Transform avatarRoot,
            LilToonBrightnessControl config,
            List<PropertyControlDef> defs,
            List<UnityEngine.Object> assets)
        {
            var renderers = CollectTargetRenderers(avatarRoot, config.includeInactiveRenderers, config.excludeFaceMaterials);
            if (renderers.Count == 0)
            {
                Debug.LogWarning($"[VRC lilToon Brightness] 対象の lilToon マテリアルが見つかりませんでした: {avatarRoot.name}");
                return null;
            }

            var ctrl = new AnimatorController { name = "LTB_FX_Brightness" };
            assets.Add(ctrl);

            foreach (var def in defs)
            {
                var matchingRenderers = new List<(string path, Type rendererType)>();
                foreach (var entry in renderers)
                {
                    if (entry.properties.Contains(def.PropertyName))
                    {
                        matchingRenderers.Add((entry.path, entry.rendererType));
                    }
                }
                if (matchingRenderers.Count == 0) continue;

                ctrl.AddParameter(new AnimatorControllerParameter
                {
                    name = def.ParamName,
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = def.DefaultNormalized
                });

                var clip = CreatePropertyClip(def.ClipName, matchingRenderers, "material." + def.PropertyName, assets);

                var sm = new AnimatorStateMachine { name = def.ParamName };
                assets.Add(sm);

                var state = sm.AddState("Control", new Vector3(240f, 60f, 0f));
                state.motion = clip;
                state.timeParameterActive = true;
                state.timeParameter = def.ParamName;
                state.writeDefaultValues = false;
                sm.defaultState = state;

                ctrl.AddLayer(new AnimatorControllerLayer
                {
                    name = def.ParamName,
                    stateMachine = sm,
                    defaultWeight = 1f
                });
            }

            return ctrl.layers.Length > 0 ? ctrl : null;
        }

        private static List<(string path, Type rendererType, HashSet<string> properties)> CollectTargetRenderers(
            Transform avatarRoot,
            bool includeInactive,
            bool excludeFace)
        {
            var result = new List<(string path, Type rendererType, HashSet<string> properties)>();
            var propsToCheck = new[]
            {
                LilToonBrightnessConstants.PropMinLimit,
                LilToonBrightnessConstants.PropMaxLimit,
                LilToonBrightnessConstants.PropMonochrome,
                LilToonBrightnessConstants.PropAsUnlit
            };

            foreach (var r in avatarRoot.GetComponentsInChildren<Renderer>(includeInactive))
            {
                if (r == null || r.gameObject.CompareTag("EditorOnly")) continue;
                var supported = new HashSet<string>();

                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null) continue;
                    if (!m.shader.name.ToLowerInvariant().Contains("liltoon")) continue;
                    if (excludeFace && m.name.ToLowerInvariant().Contains("face")) continue;

                    foreach (var p in propsToCheck)
                    {
                        if (m.HasProperty(p)) supported.Add(p);
                    }
                }

                if (supported.Count > 0)
                {
                    result.Add((GetRelativePath(avatarRoot, r.transform), r.GetType(), supported));
                }
            }

            return result;
        }

        private static AnimationClip CreatePropertyClip(
            string clipName,
            List<(string path, Type rendererType)> renderers,
            string propName,
            List<UnityEngine.Object> assets)
        {
            var clip = new AnimationClip { name = clipName };
            assets.Add(clip);

            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            foreach (var r in renderers)
            {
                AnimationUtility.SetEditorCurve(
                    clip,
                    EditorCurveBinding.FloatCurve(r.path, r.rendererType, propName),
                    curve);
            }
            return clip;
        }

        private static List<ParameterConfig> BuildParameters(LilToonBrightnessControl config, List<PropertyControlDef> defs)
        {
            var list = new List<ParameterConfig>();
            foreach (var def in defs)
            {
                list.Add(new ParameterConfig
                {
                    nameOrPrefix = def.ParamName,
                    syncType = ParameterSyncType.Float,
                    defaultValue = def.DefaultNormalized,
                    saved = config.saveParameters,
                    localOnly = config.localOnly
                });
            }
            return list;
        }

        private static VRCExpressionsMenu BuildMenu(
            LilToonBrightnessControl config,
            List<PropertyControlDef> defs,
            List<UnityEngine.Object> assets)
        {
            var top = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            top.name = "LTB_Menu_Top";
            assets.Add(top);

            var sub = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            sub.name = "LTB_Menu_Main";
            assets.Add(sub);

            foreach (var def in defs)
            {
                sub.controls.Add(new VRCExpressionsMenu.Control
                {
                    name = def.MenuLabel,
                    type = VRCExpressionsMenu.Control.ControlType.RadialPuppet,
                    subParameters = new[]
                    {
                        new VRCExpressionsMenu.Control.Parameter { name = def.ParamName }
                    }
                });
            }

            string rootLabel = string.IsNullOrWhiteSpace(config.menuRootName)
                ? LilToonBrightnessConstants.DefaultMenuRootName
                : config.menuRootName;

            top.controls.Add(new VRCExpressionsMenu.Control
            {
                name = rootLabel,
                type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                subMenu = sub
            });

            return top;
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            var parts = new List<string>();
            while (target != null && target != root)
            {
                parts.Add(target.name);
                target = target.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
#endif
