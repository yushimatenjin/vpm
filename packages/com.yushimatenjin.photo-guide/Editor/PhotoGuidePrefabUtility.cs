using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    public static class PhotoGuidePrefabUtility
    {
        private const string OutputFolder = "Assets/VRCPhotoGuide_Prefabs";

        [MenuItem("GameObject/yushimatenjin/VRC Photo Guide/Add Photo Composition Guide", false, 20)]
        public static void AddCompositionGuide(MenuCommand menuCommand)
        {
            var go = new GameObject("VRCPhotoGuide");
            GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);
            var guide = go.AddComponent<PhotoCompositionGuide>();
            guide.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
            if (go.transform.root != go.transform)
                guide.avatarHeight = AvatarAnalysisUtility.DetectAvatarHeight(go.transform.root.gameObject);
            Undo.RegisterCreatedObjectUndo(go, "Add Photo Composition Guide");
            Selection.activeGameObject = go;
        }

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Generate Prefab", false, 20)]
        public static void GeneratePrefab()
        {
            if (!Directory.Exists(OutputFolder)) Directory.CreateDirectory(OutputFolder);
            var temp = new GameObject("VRCPhotoGuide");
            try
            {
                var g = temp.AddComponent<PhotoCompositionGuide>();
                g.recipes = PhotoRecipeCatalog.CreateAll12Recipes();
                PrefabUtility.SaveAsPrefabAsset(temp, $"{OutputFolder}/VRCPhotoGuide.prefab");
            }
            finally { Object.DestroyImmediate(temp); }
            AssetDatabase.Refresh();
        }
    }
}
