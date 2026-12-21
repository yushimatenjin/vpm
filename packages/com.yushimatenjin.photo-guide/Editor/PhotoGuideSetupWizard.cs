using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    public class PhotoGuideSetupWizard : EditorWindow
    {
        private enum RecipePresetChoice { Mvp3 = 0, Full12 = 1 }

        private GameObject _avatarRoot;
        private float _detectedHeight = PhotoGuideConstants.DefaultAvatarHeight;
        private RecipePresetChoice _recipePreset = RecipePresetChoice.Mvp3;
        private bool _localOnly = true;
        private bool _enableGrid = true;
        private bool _enableDistanceRing = true;
        private bool _enableHeightMarker = true;
        private bool _enableInstructionPlate = true;
        private bool _enableCountdown = true;
        private bool _enableTwoShotSync = true;
        private bool _questSimplified = false;

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Setup Wizard", false, 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<PhotoGuideSetupWizard>("VRC Photo Guide Setup");
            win.minSize = new Vector2(420f, 440f);
            if (Selection.activeGameObject != null)
            {
                win._avatarRoot = Selection.activeGameObject.transform.root.gameObject;
                win._detectedHeight = AvatarAnalysisUtility.DetectAvatarHeight(win._avatarRoot);
            }
            win.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("VRC Photo Guide（構図ガイド）セットアップ", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("構図ガイド単体を Modular Avatar / NDMF で非破壊セットアップします。", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            _avatarRoot = (GameObject)EditorGUILayout.ObjectField("対象アバター (Root)", _avatarRoot, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck() && _avatarRoot != null)
            {
                _detectedHeight = AvatarAnalysisUtility.DetectAvatarHeight(_avatarRoot);
            }

            if (_avatarRoot != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _detectedHeight = EditorGUILayout.Slider("アバター身長 (m)", _detectedHeight, 0.5f, 3.0f);
                    if (GUILayout.Button("再検出", GUILayout.Width(64)))
                        _detectedHeight = AvatarAnalysisUtility.DetectAvatarHeight(_avatarRoot);
                }
            }

            EditorGUILayout.Space(6);
            _recipePreset = (RecipePresetChoice)EditorGUILayout.EnumPopup("構図レシピセット", _recipePreset);
            _localOnly = EditorGUILayout.Toggle("ローカル限定表示 (IsLocal)", _localOnly);
            _enableGrid = EditorGUILayout.Toggle("三分割グリッド板", _enableGrid);
            _enableDistanceRing = EditorGUILayout.Toggle("距離リング (0.8m / 1.5m / 3.0m)", _enableDistanceRing);
            _enableHeightMarker = EditorGUILayout.Toggle("カメラ高さマーカー", _enableHeightMarker);
            _enableInstructionPlate = EditorGUILayout.Toggle("指示プレート", _enableInstructionPlate);
            _enableCountdown = EditorGUILayout.Toggle("3-2-1 カウントダウン", _enableCountdown);
            using (new EditorGUI.DisabledScope(!_enableCountdown))
            {
                _enableTwoShotSync = EditorGUILayout.Toggle("ツーショット同期 (Contact)", _enableTwoShotSync);
            }
            _questSimplified = EditorGUILayout.Toggle("Quest向け軽量モード", _questSimplified);

            EditorGUILayout.Space(8);
            int bits = 8 + (_enableCountdown ? 1 : 0);
            EditorGUILayout.HelpBox($"推定 Synced パラメータ消費: {bits} bit（ガイド表示トグルは Local 専用 0 bit）", MessageType.None);

            using (new EditorGUI.DisabledScope(_avatarRoot == null))
            {
                if (GUILayout.Button("アバター直下にセットアップ (非破壊)", GUILayout.Height(36)))
                {
                    ApplySetup();
                }
            }
        }

        private void ApplySetup()
        {
            const string holderName = "VRCPhotoGuide";
            Transform existing = _avatarRoot.transform.Find(holderName);
            GameObject holder = existing != null ? existing.gameObject : new GameObject(holderName);
            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(holder, "Create VRC Photo Guide");
                holder.transform.SetParent(_avatarRoot.transform, false);
            }
            var guide = holder.GetComponent<PhotoCompositionGuide>() ?? Undo.AddComponent<PhotoCompositionGuide>(holder);
            guide.avatarHeight = _detectedHeight;
            guide.recipes = _recipePreset == RecipePresetChoice.Mvp3
                ? PhotoRecipeCatalog.CreateMvp3Recipes()
                : PhotoRecipeCatalog.CreateAll12Recipes();
            guide.localOnly = _localOnly;
            guide.enableRuleOfThirdsGrid = _enableGrid;
            guide.enableDistanceRing = _enableDistanceRing;
            guide.enableHeightMarker = _enableHeightMarker;
            guide.enableInstructionPlate = _enableInstructionPlate;
            guide.enableCountdown = _enableCountdown;
            guide.enableTwoShotSync = _enableTwoShotSync;
            guide.questSimplifiedMode = _questSimplified;
            EditorUtility.SetDirty(guide);
            Selection.activeGameObject = holder;
        }
    }
}
