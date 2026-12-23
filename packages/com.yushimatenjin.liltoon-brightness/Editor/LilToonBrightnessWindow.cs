using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
#if VRC_SDK_AVATARS
using VRC.SDK3.Avatars.Components;
#endif

namespace Yushimatenjin.LilToonBrightness.Editor
{
    public class LilToonBrightnessWindow : EditorWindow
    {
        private GameObject _avatarRoot;
        private float _minLimitPct = 5f;
        private float _maxLimitPct = 100f;
        private float _monoLightPct = 0f;
        private float _asUnlitPct = 0f;

        private bool _includeInactive = true;
        private bool _excludeFace = false;

        // NDMF / Modular Avatar ギミック設定
        private string _menuRootName = LilToonBrightnessConstants.DefaultMenuRootName;
        private bool _enableMinLimit = true;
        private bool _enableMaxLimit = true;
        private bool _enableMonochrome = true;
        private bool _enableAsUnlit = false;
        private bool _saveParameters = true;
        private bool _localOnly = false;

        private Vector2 _scrollPos;
        private List<Material> _cachedMaterials = new List<Material>();
        private string _statusMessage = "";

        [MenuItem("Tools/yushimatenjin/VRC lilToon Brightness/明るさ調整 & セットアップ", false, 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<LilToonBrightnessWindow>("lilToon 明るさ調整");
            win.minSize = new Vector2(430f, 640f);
            win.AutoDetectAvatar();
            win.Show();
        }

        private void OnEnable()
        {
            AutoDetectAvatar();
        }

        private void AutoDetectAvatar()
        {
            if (_avatarRoot == null && Selection.activeGameObject != null)
            {
#if VRC_SDK_AVATARS
                var desc = Selection.activeGameObject.GetComponentInParent<VRCAvatarDescriptor>();
                if (desc != null) _avatarRoot = desc.gameObject;
#endif
                if (_avatarRoot == null) _avatarRoot = Selection.activeGameObject.transform.root.gameObject;
            }

#if VRC_SDK_AVATARS
            if (_avatarRoot == null)
            {
                var found = FindObjectOfType<VRCAvatarDescriptor>();
                if (found != null) _avatarRoot = found.gameObject;
            }
#endif

            if (_avatarRoot != null)
            {
                LoadExistingComponentSettings();
                ReadCurrentAverageFromAvatar();
            }
            else
            {
                RefreshMaterialList();
            }
        }

        private void LoadExistingComponentSettings()
        {
            if (_avatarRoot == null) return;
            var existing = _avatarRoot.GetComponentInChildren<LilToonBrightnessControl>(true);
            if (existing == null) return;

            _menuRootName = existing.menuRootName;
            _enableMinLimit = existing.enableMinLimit;
            _enableMaxLimit = existing.enableMaxLimit;
            _enableMonochrome = existing.enableMonochrome;
            _enableAsUnlit = existing.enableAsUnlit;
            _includeInactive = existing.includeInactiveRenderers;
            _excludeFace = existing.excludeFaceMaterials;
            _saveParameters = existing.saveParameters;
            _localOnly = existing.localOnly;
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("VRC lilToon Brightness — 明るさ下限・上限 調整ツール (0〜100%)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "アバター内の全 lilToon マテリアルの「明るさ下限 / 上限 / モノクロ照明 / Unlit化」を 0〜100% で一括調整できます。\n" +
                "さらに、VRChat 内の Expression Menu からリアルタイムに 0〜100% 調整できるギミックを NDMF / Modular Avatar で非破壊組み込みできます。",
                MessageType.Info);

            EditorGUILayout.Space(4);

            // 対象アバター
            EditorGUI.BeginChangeCheck();
            _avatarRoot = (GameObject)EditorGUILayout.ObjectField("対象アバター (Root)", _avatarRoot, typeof(GameObject), true);
            _includeInactive = EditorGUILayout.Toggle("非表示パーツも含める (衣装トグル対応)", _includeInactive);
            _excludeFace = EditorGUILayout.Toggle("顔マテリアル (Face) を除外", _excludeFace);
            if (EditorGUI.EndChangeCheck())
            {
                LoadExistingComponentSettings();
                RefreshMaterialList();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("シーンから自動検出"))
                {
                    _avatarRoot = null;
                    AutoDetectAvatar();
                }
                if (GUILayout.Button("現在値を読み込み"))
                {
                    RefreshMaterialList();
                    ReadCurrentAverageFromAvatar();
                }
            }

            EditorGUILayout.Space(8);

            // プリセット
            EditorGUILayout.LabelField("ワンクリック プリセット (マテリアル即時適用)", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("標準\n(5% / 100%)"))
                {
                    _minLimitPct = 5f; _maxLimitPct = 100f; _monoLightPct = 0f; _asUnlitPct = 0f;
                    ApplyToMaterials();
                }
                if (GUILayout.Button("暗所・チル向け\n(25% / 95%)"))
                {
                    _minLimitPct = 25f; _maxLimitPct = 95f; _monoLightPct = 20f; _asUnlitPct = 0f;
                    ApplyToMaterials();
                }
                if (GUILayout.Button("白飛び防止\n(10% / 80%)"))
                {
                    _minLimitPct = 10f; _maxLimitPct = 80f; _monoLightPct = 15f; _asUnlitPct = 0f;
                    ApplyToMaterials();
                }
                if (GUILayout.Button("撮影くっきり\n(15% / 95%)"))
                {
                    _minLimitPct = 15f; _maxLimitPct = 95f; _monoLightPct = 30f; _asUnlitPct = 0f;
                    ApplyToMaterials();
                }
            }

            EditorGUILayout.Space(8);

            // スライダー
            EditorGUILayout.LabelField("明るさパラメータ (0〜100%)", EditorStyles.boldLabel);
            _minLimitPct = EditorGUILayout.Slider("明るさ下限 (_LightMinLimit %)", _minLimitPct, 0f, 100f);
            _maxLimitPct = EditorGUILayout.Slider("明るさ上限 (_LightMaxLimit %)", _maxLimitPct, 0f, 100f);
            _monoLightPct = EditorGUILayout.Slider("モノクロ照明 (_MonochromeLighting %)", _monoLightPct, 0f, 100f);
            _asUnlitPct = EditorGUILayout.Slider("Unlit化 (_AsUnlit %)", _asUnlitPct, 0f, 100f);

            EditorGUILayout.Space(4);
            using (new EditorGUI.DisabledScope(_avatarRoot == null || _cachedMaterials.Count == 0))
            {
                if (GUILayout.Button($"全 lilToon マテリアルに一括適用 ({_cachedMaterials.Count} 件)", GUILayout.Height(28)))
                {
                    ApplyToMaterials();
                }
            }

            EditorGUILayout.Space(10);

            // NDMF / Modular Avatar 非破壊セットアップ
            EditorGUILayout.LabelField("VRChat内 リアルタイム調整メニュー (NDMF / Modular Avatar 非破壊)", EditorStyles.boldLabel);
            _menuRootName = EditorGUILayout.TextField("メニュー名", _menuRootName);

            using (new EditorGUILayout.HorizontalScope())
            {
                _enableMinLimit = EditorGUILayout.ToggleLeft("明るさ下限", _enableMinLimit, GUILayout.Width(95));
                _enableMaxLimit = EditorGUILayout.ToggleLeft("明るさ上限", _enableMaxLimit, GUILayout.Width(95));
                _enableMonochrome = EditorGUILayout.ToggleLeft("モノクロ照明", _enableMonochrome, GUILayout.Width(105));
                _enableAsUnlit = EditorGUILayout.ToggleLeft("Unlit化", _enableAsUnlit, GUILayout.Width(75));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                _saveParameters = EditorGUILayout.ToggleLeft("値を保存 (Saved)", _saveParameters, GUILayout.Width(145));
                _localOnly = EditorGUILayout.ToggleLeft("自分のみ (Local / 0 bit)", _localOnly);
            }

            int enabledCount = (_enableMinLimit ? 1 : 0) + (_enableMaxLimit ? 1 : 0) + (_enableMonochrome ? 1 : 0) + (_enableAsUnlit ? 1 : 0);
            int syncedBits = _localOnly ? 0 : enabledCount * 8;
            EditorGUILayout.HelpBox(
                $"推定 Synced パラメータ消費: {syncedBits} bit（現在のスライダー値を初期値として組み込みます）",
                MessageType.None);

            using (new EditorGUI.DisabledScope(_avatarRoot == null || enabledCount == 0))
            {
                if (GUILayout.Button("アバター直下にセットアップ (非破壊)", GUILayout.Height(34)))
                {
                    SetupNonDestructiveComponent();
                }
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.HelpBox(_statusMessage, MessageType.Info);
            }

            // マテリアル一覧
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField($"対象 lilToon マテリアル一覧 ({_cachedMaterials.Count} 件)", EditorStyles.boldLabel);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));
            foreach (var mat in _cachedMaterials)
            {
                if (mat == null) continue;
                float curMin = mat.HasProperty(LilToonBrightnessConstants.PropMinLimit) ? mat.GetFloat(LilToonBrightnessConstants.PropMinLimit) * 100f : 0f;
                float curMax = mat.HasProperty(LilToonBrightnessConstants.PropMaxLimit) ? mat.GetFloat(LilToonBrightnessConstants.PropMaxLimit) * 100f : 100f;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(mat, typeof(Material), false);
                    EditorGUILayout.LabelField($"下限:{curMin:0}% / 上限:{curMax:0}%", GUILayout.Width(135));
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void RefreshMaterialList()
        {
            _cachedMaterials.Clear();
            if (_avatarRoot == null) return;

            var set = new HashSet<Material>();
            foreach (var r in _avatarRoot.GetComponentsInChildren<Renderer>(_includeInactive))
            {
                if (r == null || r.gameObject.CompareTag("EditorOnly")) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null) continue;
                    if (!m.shader.name.ToLowerInvariant().Contains("liltoon")) continue;
                    if (_excludeFace && m.name.ToLowerInvariant().Contains("face")) continue;
                    set.Add(m);
                }
            }
            _cachedMaterials = set.OrderBy(m => m.name).ToList();
        }

        private void ReadCurrentAverageFromAvatar()
        {
            RefreshMaterialList();
            if (_cachedMaterials.Count == 0) return;

            float sumMin = 0f, sumMax = 0f, sumMono = 0f, sumUnlit = 0f;
            int nMin = 0, nMax = 0, nMono = 0, nUnlit = 0;

            foreach (var m in _cachedMaterials)
            {
                if (m.HasProperty(LilToonBrightnessConstants.PropMinLimit)) { sumMin += m.GetFloat(LilToonBrightnessConstants.PropMinLimit); nMin++; }
                if (m.HasProperty(LilToonBrightnessConstants.PropMaxLimit)) { sumMax += m.GetFloat(LilToonBrightnessConstants.PropMaxLimit); nMax++; }
                if (m.HasProperty(LilToonBrightnessConstants.PropMonochrome)) { sumMono += m.GetFloat(LilToonBrightnessConstants.PropMonochrome); nMono++; }
                if (m.HasProperty(LilToonBrightnessConstants.PropAsUnlit)) { sumUnlit += m.GetFloat(LilToonBrightnessConstants.PropAsUnlit); nUnlit++; }
            }

            if (nMin > 0) _minLimitPct = Mathf.Clamp(sumMin / nMin * 100f, 0f, 100f);
            if (nMax > 0) _maxLimitPct = Mathf.Clamp(sumMax / nMax * 100f, 0f, 100f);
            if (nMono > 0) _monoLightPct = Mathf.Clamp(sumMono / nMono * 100f, 0f, 100f);
            if (nUnlit > 0) _asUnlitPct = Mathf.Clamp(sumUnlit / nUnlit * 100f, 0f, 100f);

            _statusMessage = $"{_cachedMaterials.Count} 件の lilToon マテリアルから現在値を読み込みました。";
        }

        private void ApplyToMaterials()
        {
            RefreshMaterialList();
            if (_cachedMaterials.Count == 0) return;

            Undo.RecordObjects(_cachedMaterials.ToArray(), "VRC lilToon Brightness Apply");
            float minVal = _minLimitPct / 100f;
            float maxVal = _maxLimitPct / 100f;
            float monoVal = _monoLightPct / 100f;
            float unlitVal = _asUnlitPct / 100f;

            foreach (var m in _cachedMaterials)
            {
                if (m.HasProperty(LilToonBrightnessConstants.PropMinLimit)) m.SetFloat(LilToonBrightnessConstants.PropMinLimit, minVal);
                if (m.HasProperty(LilToonBrightnessConstants.PropMaxLimit)) m.SetFloat(LilToonBrightnessConstants.PropMaxLimit, maxVal);
                if (m.HasProperty(LilToonBrightnessConstants.PropMonochrome)) m.SetFloat(LilToonBrightnessConstants.PropMonochrome, monoVal);
                if (m.HasProperty(LilToonBrightnessConstants.PropAsUnlit)) m.SetFloat(LilToonBrightnessConstants.PropAsUnlit, unlitVal);
                EditorUtility.SetDirty(m);
            }

            AssetDatabase.SaveAssets();
            SceneView.RepaintAll();
            _statusMessage = $"{_cachedMaterials.Count} 件に適用完了 (下限:{_minLimitPct:0}% / 上限:{_maxLimitPct:0}% / モノクロ:{_monoLightPct:0}% / Unlit:{_asUnlitPct:0}%)";
        }

        private void SetupNonDestructiveComponent()
        {
            const string objName = "LilToonBrightness";
            var existingComp = _avatarRoot.GetComponentInChildren<LilToonBrightnessControl>(true);
            GameObject go;

            if (existingComp != null)
            {
                go = existingComp.gameObject;
                Undo.RecordObject(existingComp, "Update lilToon Brightness Control");
            }
            else
            {
                var foundTr = _avatarRoot.transform.Find(objName);
                go = foundTr != null ? foundTr.gameObject : new GameObject(objName);
                if (foundTr == null)
                {
                    Undo.RegisterCreatedObjectUndo(go, "Create lilToon Brightness Control");
                    go.transform.SetParent(_avatarRoot.transform, false);
                }
                existingComp = go.GetComponent<LilToonBrightnessControl>() ?? Undo.AddComponent<LilToonBrightnessControl>(go);
            }

            existingComp.menuRootName = string.IsNullOrWhiteSpace(_menuRootName) ? LilToonBrightnessConstants.DefaultMenuRootName : _menuRootName;
            existingComp.enableMinLimit = _enableMinLimit;
            existingComp.defaultMinLimitPct = _minLimitPct;
            existingComp.enableMaxLimit = _enableMaxLimit;
            existingComp.defaultMaxLimitPct = _maxLimitPct;
            existingComp.enableMonochrome = _enableMonochrome;
            existingComp.defaultMonochromePct = _monoLightPct;
            existingComp.enableAsUnlit = _enableAsUnlit;
            existingComp.defaultAsUnlitPct = _asUnlitPct;
            existingComp.includeInactiveRenderers = _includeInactive;
            existingComp.excludeFaceMaterials = _excludeFace;
            existingComp.saveParameters = _saveParameters;
            existingComp.localOnly = _localOnly;

            EditorUtility.SetDirty(existingComp);
            Selection.activeGameObject = go;
            _statusMessage = $"アバター「{_avatarRoot.name}」直下に {objName} を非破壊セットアップしました！ビルド/アップロード時に自動生成されます。";
        }
    }
}
