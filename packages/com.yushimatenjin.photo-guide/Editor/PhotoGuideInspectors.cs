using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    [CustomEditor(typeof(PhotoCompositionGuide))]
    public class PhotoCompositionGuideEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var guide = (PhotoCompositionGuide)target;
            EditorGUILayout.HelpBox(
                $"VRC Photo Guide（有効レシピ: {guide.GetEnabledRecipes().Count}種 / Synced: {guide.EstimateSyncedParameterBits()} bit / ローカル表示: {(guide.localOnly ? "ON" : "OFF")}）",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("身長を自動検出"))
                {
                    Undo.RecordObject(guide, "Detect Height");
                    guide.avatarHeight = AvatarAnalysisUtility.DetectAvatarHeight(guide.transform.root.gameObject);
                    EditorUtility.SetDirty(guide);
                }
                if (GUILayout.Button("MVP 3種"))
                {
                    Undo.RecordObject(guide, "Load MVP 3");
                    guide.recipes = PhotoRecipeCatalog.CreateMvp3Recipes();
                    EditorUtility.SetDirty(guide);
                }
                if (GUILayout.Button("全12種"))
                {
                    Undo.RecordObject(guide, "Load All 12");
                    guide.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
                    EditorUtility.SetDirty(guide);
                }
            }

            EditorGUILayout.Space(6);
            DrawDefaultInspector();
        }
    }
}
