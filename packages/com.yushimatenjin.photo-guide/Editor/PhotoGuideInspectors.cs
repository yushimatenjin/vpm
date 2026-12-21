using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    [CustomEditor(typeof(PhotoAvatarController))]
    public class PhotoAvatarControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var ctrl = (PhotoAvatarController)target;

            EditorGUILayout.HelpBox(
                $"柱1: アバター操作ギミック（Synced パラメータ消費: {ctrl.EstimateSyncedParameterBits()} bit）",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("身長を自動検出"))
                {
                    Undo.RecordObject(ctrl, "Detect Avatar Height");
                    ctrl.avatarHeight = AvatarAnalysisUtility.DetectAvatarHeight(ctrl.transform.root.gameObject);
                    EditorUtility.SetDirty(ctrl);
                }
                if (GUILayout.Button("表情を自動マッピング"))
                {
                    Undo.RecordObject(ctrl, "Auto Map Expressions");
                    if (ctrl.faceMesh == null)
                    {
                        ctrl.faceMesh = AvatarAnalysisUtility.DetectFaceMesh(ctrl.transform.root.gameObject);
                    }
                    ctrl.expressionMappings = AvatarAnalysisUtility.AutoMapExpressions(ctrl.faceMesh);
                    EditorUtility.SetDirty(ctrl);
                }
            }

            EditorGUILayout.Space(6);
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(PhotoCompositionGuide))]
    public class PhotoCompositionGuideEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var guide = (PhotoCompositionGuide)target;

            int enabledCount = guide.GetEnabledRecipes().Count;
            EditorGUILayout.HelpBox(
                $"柱2: 構図ガイド（有効レシピ: {enabledCount}種 / Synced パラメータ消費: {guide.EstimateSyncedParameterBits()} bit / ローカル表示: {(guide.localOnly ? "ON" : "OFF")}）",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("MVP 3種をロード"))
                {
                    Undo.RecordObject(guide, "Load MVP 3 Recipes");
                    guide.recipes = PhotoRecipeCatalog.CreateMvp3Recipes();
                    guide.previewRecipeIndex = 0;
                    EditorUtility.SetDirty(guide);
                }
                if (GUILayout.Button("全12種をロード"))
                {
                    Undo.RecordObject(guide, "Load All 12 Recipes");
                    guide.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
                    guide.previewRecipeIndex = 0;
                    EditorUtility.SetDirty(guide);
                }
            }

            if (guide.recipes != null && guide.recipes.Count > 0)
            {
                EditorGUILayout.Space(4);
                int idx = Mathf.Clamp(guide.previewRecipeIndex, 0, guide.recipes.Count - 1);
                var preview = guide.recipes[idx];
                if (preview != null)
                {
                    EditorGUILayout.HelpBox(
                        $"SceneView プレビュー中: [{preview.id:00}] {preview.displayName} ({preview.GetTargetDistance():0.0}m)\n{preview.instructionText}",
                        MessageType.None);
                }
            }

            EditorGUILayout.Space(6);
            DrawDefaultInspector();
        }
    }
}
