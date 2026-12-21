using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.VrSleep.Editor
{
    public class VrSleepSetupWizard : EditorWindow
    {
        private GameObject _avatarRoot;
        private bool _enableMoveLock = true;
        private bool _enableDimmer = true;
        private bool _questMode = false;
        private readonly List<VrSleepPoseSlot> _slots = new List<VrSleepPoseSlot>
        {
            new VrSleepPoseSlot { displayName = "仰向け睡眠", autoLockLocomotion = true, lockBodyTracking = true },
            new VrSleepPoseSlot { displayName = "横向き睡眠 (左)", autoLockLocomotion = true, lockBodyTracking = true },
            new VrSleepPoseSlot { displayName = "横向き睡眠 (右)", autoLockLocomotion = true, lockBodyTracking = true },
            new VrSleepPoseSlot { displayName = "うつ伏せ", autoLockLocomotion = true, lockBodyTracking = true }
        };

        [MenuItem("Tools/yushimatenjin/VRC Sleep Support/Setup Wizard", false, 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<VrSleepSetupWizard>("VRC Sleep Support Setup");
            win.minSize = new Vector2(420f, 380f);
            if (Selection.activeGameObject != null) win._avatarRoot = Selection.activeGameObject.transform.root.gameObject;
            win.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("VRC Sleep Support セットアップ", EditorStyles.boldLabel);
            _avatarRoot = (GameObject)EditorGUILayout.ObjectField("対象アバター (Root)", _avatarRoot, typeof(GameObject), true);

            _enableMoveLock = EditorGUILayout.Toggle("移動固定ロック (Locomotion Lock)", _enableMoveLock);
            _enableDimmer = EditorGUILayout.Toggle("自分だけの明るさ調整 (ローカル調光 0 bit)", _enableDimmer);
            _questMode = EditorGUILayout.Toggle("Quest向け軽量モード", _questMode);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("睡眠アニメーションスロット (AnimationClipを入れるだけ):", EditorStyles.miniBoldLabel);
            for (int i = 0; i < _slots.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _slots[i].displayName = EditorGUILayout.TextField(_slots[i].displayName, GUILayout.Width(110));
                    _slots[i].poseClip = (AnimationClip)EditorGUILayout.ObjectField(_slots[i].poseClip, typeof(AnimationClip), false);
                    _slots[i].autoLockLocomotion = EditorGUILayout.ToggleLeft("移動固定", _slots[i].autoLockLocomotion, GUILayout.Width(72));
                }
            }

            int bits = (_enableMoveLock ? 1 : 0) + (_slots.Exists(s => s.poseClip != null) ? 8 : 0);
            EditorGUILayout.HelpBox($"推定 Synced パラメータ消費: {bits} bit（明るさ調整は Local 専用 0 bit）", MessageType.None);

            using (new EditorGUI.DisabledScope(_avatarRoot == null))
            {
                if (GUILayout.Button("アバター直下にセットアップ (非破壊)", GUILayout.Height(36))) Apply();
            }
        }

        private void Apply()
        {
            const string name = "VRCSleepSupport";
            var existing = _avatarRoot.transform.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) { Undo.RegisterCreatedObjectUndo(go, "Create VR Sleep Support"); go.transform.SetParent(_avatarRoot.transform, false); }
            var comp = go.GetComponent<VrSleepSupport>() ?? Undo.AddComponent<VrSleepSupport>(go);
            comp.enableLocomotionLock = _enableMoveLock;
            comp.enableLocalDimmer = _enableDimmer;
            comp.questSimplifiedMode = _questMode;
            comp.poseSlots = new List<VrSleepPoseSlot>(_slots);
            EditorUtility.SetDirty(comp);
            Selection.activeGameObject = go;
        }
    }
}
