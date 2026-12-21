using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// Prefab自動生成およびHierarchyコンテキストメニューからのワンクリック追加ユーティリティ。
    /// </summary>
    public static class PhotoGuidePrefabUtility
    {
        private const string OutputFolder = "Assets/VRCPhotoGuide_Prefabs";

        [MenuItem("GameObject/yushimatenjin/VRC Photo Guide/Add All-in-One (Gimmick + Guide)", false, 20)]
        public static void AddAllInOneToSelection(MenuCommand menuCommand)
        {
            var go = new GameObject("VRCPhotoGuide_AllInOne");
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);

            var avatarCtrl = go.AddComponent<PhotoAvatarController>();
            var guide = go.AddComponent<PhotoCompositionGuide>();
            guide.recipes = PhotoRecipeCatalog.CreateAll12Recipes();

            if (go.transform.root != go.transform)
            {
                var root = go.transform.root.gameObject;
                avatarCtrl.avatarHeight = AvatarAnalysisUtility.DetectAvatarHeight(root);
                avatarCtrl.faceMesh = AvatarAnalysisUtility.DetectFaceMesh(root);
                avatarCtrl.expressionMappings = AvatarAnalysisUtility.AutoMapExpressions(avatarCtrl.faceMesh);
            }

            Undo.RegisterCreatedObjectUndo(go, "Add VRC Photo Guide All-in-One");
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/yushimatenjin/VRC Photo Guide/Add Avatar Gimmick Only", false, 21)]
        public static void AddAvatarGimmickOnly(MenuCommand menuCommand)
        {
            var go = new GameObject("VRCPhotoGuide_AvatarGimmick");
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
            go.AddComponent<PhotoAvatarController>();
            Undo.RegisterCreatedObjectUndo(go, "Add Photo Avatar Controller");
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/yushimatenjin/VRC Photo Guide/Add Composition Guide Only", false, 22)]
        public static void AddCompositionGuideOnly(MenuCommand menuCommand)
        {
            var go = new GameObject("VRCPhotoGuide_CompositionGuide");
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
            var guide = go.AddComponent<PhotoCompositionGuide>();
            guide.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
            Undo.RegisterCreatedObjectUndo(go, "Add Photo Composition Guide");
            Selection.activeGameObject = go;
        }

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Generate Prefabs", false, 20)]
        public static void GeneratePrefabs()
        {
            if (!Directory.Exists(OutputFolder))
            {
                Directory.CreateDirectory(OutputFolder);
            }

            SavePrefab("PhotoAvatarGimmick", go =>
            {
                go.AddComponent<PhotoAvatarController>();
            });

            SavePrefab("PhotoCompositionGuide", go =>
            {
                var g = go.AddComponent<PhotoCompositionGuide>();
                g.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
            });

            SavePrefab("PhotoGuide_AllInOne", go =>
            {
                go.AddComponent<PhotoAvatarController>();
                var g = go.AddComponent<PhotoCompositionGuide>();
                g.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
            });

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "VRC Photo Guide",
                $"Prefabを {OutputFolder} に生成しました。\nアバター直下にドラッグ＆ドロップして利用できます。",
                "OK");
        }

        private static void SavePrefab(string prefabName, System.Action<GameObject> configure)
        {
            var temp = new GameObject(prefabName);
            try
            {
                configure(temp);
                string path = $"{OutputFolder}/{prefabName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(temp, path);
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }
        }
    }
}
