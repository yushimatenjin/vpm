using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.AvatarPhotoGimmick.Editor
{
    public class AvatarGimmickSetupWizard : EditorWindow
    {
        private static readonly Dictionary<AvatarExpressionType, string[]> Keywords = new Dictionary<AvatarExpressionType, string[]>
        {
            { AvatarExpressionType.Smile, new[] { "smile", "joy", "happy", "笑顔", "笑い", "ニコ" } },
            { AvatarExpressionType.Wink, new[] { "wink", "ウインク", "ウィンク" } },
            { AvatarExpressionType.Sleepy, new[] { "sleepy", "jito", "眠", "ジト", "半目" } },
            { AvatarExpressionType.Surprised, new[] { "surprise", "驚", "びっくり" } },
            { AvatarExpressionType.Blush, new[] { "blush", "cheek", "照れ", "赤面" } },
            { AvatarExpressionType.Cool, new[] { "cool", "serious", "すまし", "真顔" } }
        };

        private GameObject _avatarRoot;
        private SkinnedMeshRenderer _faceMesh;
        private List<AvatarExpressionMapping> _mappings = new List<AvatarExpressionMapping>();
        private bool _enableExpr = true;
        private bool _enableGaze = true;
        private bool _enableHand = true;
        private bool _enablePb = true;

        [MenuItem("Tools/yushimatenjin/VRC Avatar Photo Gimmick/Setup Wizard", false, 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<AvatarGimmickSetupWizard>("Avatar Photo Gimmick Setup");
            win.minSize = new Vector2(420f, 420f);
            if (Selection.activeGameObject != null) win.SetAvatar(Selection.activeGameObject.transform.root.gameObject);
            win.Show();
        }

        private void SetAvatar(GameObject root)
        {
            _avatarRoot = root;
            _faceMesh = DetectFaceMesh(root);
            _mappings = AutoMap(_faceMesh);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("VRC Avatar Photo Gimmick セットアップ", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var next = (GameObject)EditorGUILayout.ObjectField("対象アバター (Root)", _avatarRoot, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck()) SetAvatar(next);

            _enableExpr = EditorGUILayout.Toggle("表情ロック (自動マッピング)", _enableExpr);
            if (_enableExpr) _faceMesh = (SkinnedMeshRenderer)EditorGUILayout.ObjectField("表情メッシュ", _faceMesh, typeof(SkinnedMeshRenderer), true);
            _enableGaze = EditorGUILayout.Toggle("平行視線ロック (寄り目防止)", _enableGaze);
            _enableHand = EditorGUILayout.Toggle("手の形プリセット (6種)", _enableHand);
            _enablePb = EditorGUILayout.Toggle("PhysBone 時間停止", _enablePb);

            int bits = (_enableExpr ? 8 : 0) + (_enableGaze ? 1 : 0) + (_enablePb ? 1 : 0) + (_enableHand ? 8 : 0);
            EditorGUILayout.HelpBox($"推定 Synced パラメータ消費: {bits} bit", MessageType.None);

            using (new EditorGUI.DisabledScope(_avatarRoot == null))
            {
                if (GUILayout.Button("アバター直下にセットアップ (非破壊)", GUILayout.Height(36))) Apply();
            }
        }

        private void Apply()
        {
            const string name = "VRCAvatarPhotoGimmick";
            var existing = _avatarRoot.transform.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) { Undo.RegisterCreatedObjectUndo(go, "Create Avatar Photo Gimmick"); go.transform.SetParent(_avatarRoot.transform, false); }
            var comp = go.GetComponent<AvatarPhotoGimmick>() ?? Undo.AddComponent<AvatarPhotoGimmick>(go);
            comp.faceMesh = _faceMesh;
            comp.expressionMappings = new List<AvatarExpressionMapping>(_mappings);
            comp.enableExpressionLock = _enableExpr;
            comp.enableParallelGaze = _enableGaze;
            comp.enableHandPoses = _enableHand;
            comp.enablePhysBoneFreeze = _enablePb;
            EditorUtility.SetDirty(comp);
            Selection.activeGameObject = go;
        }

        private static SkinnedMeshRenderer DetectFaceMesh(GameObject root)
        {
            if (root == null) return null;
            SkinnedMeshRenderer best = null; int bestScore = -1;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || smr.sharedMesh.blendShapeCount == 0) continue;
                int score = smr.sharedMesh.blendShapeCount + (smr.name.ToLowerInvariant().Contains("body") || smr.name.ToLowerInvariant().Contains("face") ? 1000 : 0);
                if (score > bestScore) { bestScore = score; best = smr; }
            }
            return best;
        }

        private static List<AvatarExpressionMapping> AutoMap(SkinnedMeshRenderer smr)
        {
            var res = new List<AvatarExpressionMapping>();
            var names = new List<string>();
            if (smr != null && smr.sharedMesh != null)
                for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++) names.Add(smr.sharedMesh.GetBlendShapeName(i));

            foreach (var kv in Keywords)
            {
                var map = new AvatarExpressionMapping { expressionType = kv.Key };
                foreach (var kw in kv.Value)
                {
                    var found = names.Find(n => n.ToLowerInvariant().Contains(kw.ToLowerInvariant()));
                    if (!string.IsNullOrEmpty(found)) { map.blendShapes.Add(new BlendShapeWeightEntry { blendShapeName = found, weight = 100f }); break; }
                }
                res.Add(map);
            }
            return res;
        }
    }
}
