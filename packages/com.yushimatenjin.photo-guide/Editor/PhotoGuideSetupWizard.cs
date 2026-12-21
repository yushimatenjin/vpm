using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// VRC Photo Guide Unity側セットアップウィザード。
    /// アバター身長検出・表情ブレンドシェイプ自動マッピング・レシピセット選択・
    /// パラメータ使用量表示・ワンクリック非破壊セットアップを提供する。
    /// </summary>
    public class PhotoGuideSetupWizard : EditorWindow
    {
        private enum RecipePresetChoice
        {
            Mvp3 = 0,
            Full12 = 1
        }

        private GameObject _avatarRoot;
        private float _detectedHeight = PhotoGuideConstants.DefaultAvatarHeight;
        private SkinnedMeshRenderer _faceMesh;
        private List<ExpressionMapping> _expressionMappings = new List<ExpressionMapping>();

        // 柱1: アバター操作ギミック & VR睡眠設定
        private bool _installAvatarGimmick = true;
        private bool _enableExpressionLock = true;
        private bool _enableParallelGaze = true;
        private bool _enableHandPoses = true;
        private bool _enablePhysBoneFreeze = true;
        private bool _enableVrSleep = true;
        private bool _enableSleepMoveLock = true;
        private bool _enableSleepDimmer = true;
        private readonly List<SleepPoseSlot> _sleepSlots = new List<SleepPoseSlot>
        {
            new SleepPoseSlot { displayName = "仰向け睡眠", autoLockLocomotion = true, lockBodyTracking = true },
            new SleepPoseSlot { displayName = "横向き睡眠", autoLockLocomotion = true, lockBodyTracking = true },
            new SleepPoseSlot { displayName = "うつ伏せ", autoLockLocomotion = true, lockBodyTracking = true },
            new SleepPoseSlot { displayName = "カスタム睡眠", autoLockLocomotion = true, lockBodyTracking = true }
        };

        // 柱2: フォト撮影サポート（構図ガイド）設定
        private bool _installCompositionGuide = true;
        private RecipePresetChoice _recipePreset = RecipePresetChoice.Mvp3;
        private bool _localOnly = true;
        private bool _enableGrid = true;
        private bool _enableDistanceRing = true;
        private bool _enableHeightMarker = true;
        private bool _enableInstructionPlate = true;
        private bool _enableCountdown = true;
        private bool _enableTwoShotSync = true;
        private bool _questSimplified = false;

        private Vector2 _scroll;

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Setup Wizard", false, 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<PhotoGuideSetupWizard>("VRC Photo Guide Setup");
            win.minSize = new Vector2(460f, 620f);
            if (Selection.activeGameObject != null)
            {
                win.SetAvatar(Selection.activeGameObject.transform.root.gameObject);
            }
            win.Show();
        }

        private void SetAvatar(GameObject root)
        {
            _avatarRoot = root;
            if (_avatarRoot == null) return;

            _detectedHeight = AvatarAnalysisUtility.DetectAvatarHeight(_avatarRoot);
            _faceMesh = AvatarAnalysisUtility.DetectFaceMesh(_avatarRoot);
            _expressionMappings = AvatarAnalysisUtility.AutoMapExpressions(_faceMesh);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            EditorGUILayout.LabelField("VRC Photo Guide セットアップウィザード", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "「撮り方そのものをアバターに入れる」非破壊セットアップツールです。\n" +
                "Modular Avatar / NDMF により、元アバターを破壊せずにビルド時のみ組み込みます。",
                MessageType.Info);

            EditorGUILayout.Space(6);

            // 1. 対象アバター選択
            EditorGUI.BeginChangeCheck();
            var newAvatar = (GameObject)EditorGUILayout.ObjectField("対象アバター (Root)", _avatarRoot, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck())
            {
                SetAvatar(newAvatar);
            }

            if (_avatarRoot != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    _detectedHeight = EditorGUILayout.Slider("検出された身長 (m)", _detectedHeight, 0.5f, 3.0f);
                    if (GUILayout.Button("再検出", GUILayout.Width(64)))
                    {
                        _detectedHeight = AvatarAnalysisUtility.DetectAvatarHeight(_avatarRoot);
                    }
                }
            }

            EditorGUILayout.Space(8);

            // 2. 柱1: アバター操作ギミック
            _installAvatarGimmick = EditorGUILayout.BeginToggleGroup("柱1: アバター操作ギミック (MAセットアップ)", _installAvatarGimmick);
            EditorGUI.indentLevel++;
            _enableExpressionLock = EditorGUILayout.Toggle("表情ロック", _enableExpressionLock);
            _enableParallelGaze = EditorGUILayout.Toggle("平行視線 (寄り目防止)", _enableParallelGaze);
            _enableHandPoses = EditorGUILayout.Toggle("手の形プリセット (Int 8bit)", _enableHandPoses);
            _enablePhysBoneFreeze = EditorGUILayout.Toggle("PhysBone時間停止 (髪・スカート固定)", _enablePhysBoneFreeze);

            if (_enableExpressionLock)
            {
                EditorGUILayout.Space(4);
                using (new EditorGUILayout.HorizontalScope())
                {
                    _faceMesh = (SkinnedMeshRenderer)EditorGUILayout.ObjectField("表情メッシュ", _faceMesh, typeof(SkinnedMeshRenderer), true);
                    if (GUILayout.Button("自動マッピング", GUILayout.Width(100)) && _faceMesh != null)
                    {
                        _expressionMappings = AvatarAnalysisUtility.AutoMapExpressions(_faceMesh);
                    }
                }

                DrawExpressionMappingPreview();
            }

            EditorGUILayout.Space(6);
            _enableVrSleep = EditorGUILayout.Toggle("VR睡眠サポートを有効にする", _enableVrSleep);
            if (_enableVrSleep)
            {
                EditorGUI.indentLevel++;
                _enableSleepMoveLock = EditorGUILayout.Toggle("移動固定ロック (Locomotion Lock)", _enableSleepMoveLock);
                _enableSleepDimmer = EditorGUILayout.Toggle("自分の明るさ調整 (ローカル調光 0 bit)", _enableSleepDimmer);
                EditorGUILayout.LabelField("睡眠アニメーションスロット (AnimationClipを入れるだけ):", EditorStyles.miniBoldLabel);
                for (int i = 0; i < _sleepSlots.Count; i++)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        _sleepSlots[i].displayName = EditorGUILayout.TextField(_sleepSlots[i].displayName, GUILayout.Width(110));
                        _sleepSlots[i].poseClip = (AnimationClip)EditorGUILayout.ObjectField(_sleepSlots[i].poseClip, typeof(AnimationClip), false);
                        _sleepSlots[i].autoLockLocomotion = EditorGUILayout.ToggleLeft("移動固定", _sleepSlots[i].autoLockLocomotion, GUILayout.Width(72));
                    }
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
            EditorGUILayout.EndToggleGroup();

            EditorGUILayout.Space(8);

            // 3. 柱2: フォト撮影サポート（構図ガイド）
            _installCompositionGuide = EditorGUILayout.BeginToggleGroup("柱2: フォト撮影サポート (構図ガイド)", _installCompositionGuide);
            EditorGUI.indentLevel++;
            _recipePreset = (RecipePresetChoice)EditorGUILayout.EnumPopup("構図レシピセット", _recipePreset);
            _localOnly = EditorGUILayout.Toggle("ローカル限定表示 (IsLocal)", _localOnly);
            _enableGrid = EditorGUILayout.Toggle("三分割グリッド板", _enableGrid);
            _enableDistanceRing = EditorGUILayout.Toggle("距離リング (0.8m / 1.5m / 3.0m)", _enableDistanceRing);
            _enableHeightMarker = EditorGUILayout.Toggle("カメラ高さマーカー", _enableHeightMarker);
            _enableInstructionPlate = EditorGUILayout.Toggle("指示プレート (撮影アドバイス)", _enableInstructionPlate);
            _enableCountdown = EditorGUILayout.Toggle("3-2-1 カウントダウン", _enableCountdown);
            using (new EditorGUI.DisabledScope(!_enableCountdown))
            {
                _enableTwoShotSync = EditorGUILayout.Toggle("ツーショット同期 (Contact)", _enableTwoShotSync);
            }
            _questSimplified = EditorGUILayout.Toggle("Quest向け軽量モード", _questSimplified);
            EditorGUI.indentLevel--;
            EditorGUILayout.EndToggleGroup();

            EditorGUILayout.Space(10);

            // 4. パラメータ使用量見積もり
            DrawParameterBudgetBox();

            EditorGUILayout.Space(10);

            // 5. セットアップ実行 & Spriteアイコンパック書き出し
            using (new EditorGUI.DisabledScope(_avatarRoot == null || (!_installAvatarGimmick && !_installCompositionGuide)))
            {
                if (GUILayout.Button("アバター直下にセットアップする (非破壊)", GUILayout.Height(38)))
                {
                    ApplySetup();
                }
            }

            EditorGUILayout.Space(4);
            if (GUILayout.Button("統一 Sprite アイコンパックを書き出す (256x256 PNG + 一覧シート)", GUILayout.Height(26)))
            {
                PhotoGuideIconDesignSystem.ExportSpriteIconPack();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawExpressionMappingPreview()
        {
            if (_expressionMappings == null || _expressionMappings.Count == 0) return;

            EditorGUILayout.LabelField("自動マッピング結果:", EditorStyles.miniBoldLabel);
            string[] shapeNames = GetBlendShapeNames(_faceMesh);

            foreach (var map in _expressionMappings)
            {
                string currentName = map.blendShapes.Count > 0 ? map.blendShapes[0].blendShapeName : "(未設定)";
                if (shapeNames.Length > 1)
                {
                    int currentIdx = System.Array.IndexOf(shapeNames, currentName);
                    if (currentIdx < 0) currentIdx = 0;

                    int nextIdx = EditorGUILayout.Popup(map.expressionType.ToString(), currentIdx, shapeNames);
                    if (nextIdx != currentIdx)
                    {
                        map.blendShapes.Clear();
                        if (nextIdx > 0)
                        {
                            map.blendShapes.Add(new ExpressionBlendShapeEntry
                            {
                                blendShapeName = shapeNames[nextIdx],
                                weight = 100f
                            });
                        }
                    }
                }
                else
                {
                    EditorGUILayout.LabelField(map.expressionType.ToString(), currentName);
                }
            }
        }

        private static string[] GetBlendShapeNames(SkinnedMeshRenderer smr)
        {
            var list = new List<string> { "(未設定)" };
            if (smr != null && smr.sharedMesh != null)
            {
                int count = smr.sharedMesh.blendShapeCount;
                for (int i = 0; i < count; i++)
                {
                    list.Add(smr.sharedMesh.GetBlendShapeName(i));
                }
            }
            return list.ToArray();
        }

        private void DrawParameterBudgetBox()
        {
            int bits = 0;
            if (_installCompositionGuide)
            {
                bits += 8; // PG_Recipe (Int)
                if (_enableCountdown) bits += 1;
            }
            if (_installAvatarGimmick)
            {
                if (_enableExpressionLock) bits += 1;
                if (_enableParallelGaze) bits += 1;
                if (_enablePhysBoneFreeze) bits += 1;
                if (_enableHandPoses) bits += 8;
                if (_enableVrSleep)
                {
                    if (_enableSleepMoveLock) bits += 1;
                    bool hasSleepClip = _sleepSlots.Exists(s => s != null && s.poseClip != null);
                    if (hasSleepClip) bits += 8;
                }
            }

            EditorGUILayout.LabelField($"推定 Synced パラメータ使用量: {bits} bit / 256 bit", EditorStyles.boldLabel);
            Rect rect = GUILayoutUtility.GetRect(18, 18, "TextField");
            EditorGUI.ProgressBar(rect, Mathf.Clamp01(bits / 256f), $"{bits} bit (ガイド表示トグルはLocal専用 0 bit)");
        }

        private void ApplySetup()
        {
            const string holderName = "VRCPhotoGuide";
            Transform existing = _avatarRoot.transform.Find(holderName);
            GameObject holder;
            if (existing != null)
            {
                holder = existing.gameObject;
                Undo.RegisterFullObjectHierarchyUndo(holder, "Update VRC Photo Guide");
            }
            else
            {
                holder = new GameObject(holderName);
                Undo.RegisterCreatedObjectUndo(holder, "Create VRC Photo Guide");
                holder.transform.SetParent(_avatarRoot.transform, false);
            }

            if (_installAvatarGimmick)
            {
                var ctrl = holder.GetComponent<PhotoAvatarController>() ?? Undo.AddComponent<PhotoAvatarController>(holder);
                ctrl.avatarHeight = _detectedHeight;
                ctrl.faceMesh = _faceMesh;
                ctrl.expressionMappings = new List<ExpressionMapping>(_expressionMappings);
                ctrl.enableExpressionLock = _enableExpressionLock;
                ctrl.enableParallelGaze = _enableParallelGaze;
                ctrl.enableHandPoses = _enableHandPoses;
                ctrl.enablePhysBoneFreeze = _enablePhysBoneFreeze;
                ctrl.enableVrSleepSupport = _enableVrSleep;
                ctrl.enableSleepLocomotionLock = _enableSleepMoveLock;
                ctrl.enableSleepDimmer = _enableSleepDimmer;
                ctrl.sleepPoseSlots = new List<SleepPoseSlot>(_sleepSlots);
                ctrl.autoGenerateMenu = true;
                EditorUtility.SetDirty(ctrl);
            }

            if (_installCompositionGuide)
            {
                var guide = holder.GetComponent<PhotoCompositionGuide>() ?? Undo.AddComponent<PhotoCompositionGuide>(holder);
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
            }

            Selection.activeGameObject = holder;
            EditorUtility.DisplayDialog(
                "VRC Photo Guide",
                $"「{_avatarRoot.name}」直下にセットアップを完了しました。\nPlayモードまたはVRChatビルド時に非破壊で自動組み込みされます。",
                "OK");
        }
    }
}
