using UnityEditor;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// Unity エディタ上で「夕景・逆光」「スタジオポートレート」「ナイトネオン」の
    /// 美しい景観・ライティング環境をワンクリック生成し、構図ガイドの見え方を検証できるユーティリティ。
    /// </summary>
    public static class PhotoPreviewStudioUtility
    {
        private const string StudioRootName = "__VRCPhotoGuide_PreviewStudio";

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Preview Studio/Golden Hour Sunset (夕景・逆光)", false, 40)]
        public static void CreateGoldenHourStudio()
        {
            BuildStudio(
                "GoldenHour",
                keyColor: new Color(1.0f, 0.74f, 0.48f),
                keyIntensity: 1.45f,
                keyEuler: new Vector3(16f, -152f, 0f), // 逆光リムライト
                fillColor: new Color(0.55f, 0.68f, 0.95f),
                fillIntensity: 0.55f,
                fillEuler: new Vector3(28f, 35f, 0f),
                ambientSky: new Color(0.45f, 0.36f, 0.48f),
                ambientEquator: new Color(0.85f, 0.52f, 0.38f),
                ambientGround: new Color(0.14f, 0.12f, 0.16f),
                floorColor: new Color(0.14f, 0.13f, 0.16f));
        }

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Preview Studio/Soft Portrait Studio (スタジオ)", false, 41)]
        public static void CreateSoftPortraitStudio()
        {
            BuildStudio(
                "SoftPortrait",
                keyColor: new Color(1.0f, 0.96f, 0.92f),
                keyIntensity: 1.25f,
                keyEuler: new Vector3(32f, 38f, 0f),
                fillColor: new Color(0.78f, 0.88f, 1.0f),
                fillIntensity: 0.65f,
                fillEuler: new Vector3(20f, -145f, 0f),
                ambientSky: new Color(0.72f, 0.78f, 0.86f),
                ambientEquator: new Color(0.58f, 0.60f, 0.65f),
                ambientGround: new Color(0.24f, 0.25f, 0.28f),
                floorColor: new Color(0.20f, 0.21f, 0.24f));
        }

        [MenuItem("Tools/yushimatenjin/VRC Photo Guide/Preview Studio/Night Neon Overlook (ナイトネオン)", false, 42)]
        public static void CreateNightNeonStudio()
        {
            BuildStudio(
                "NightNeon",
                keyColor: new Color(0.32f, 0.82f, 1.0f),
                keyIntensity: 1.35f,
                keyEuler: new Vector3(22f, -140f, 0f),
                fillColor: new Color(1.0f, 0.35f, 0.75f),
                fillIntensity: 0.75f,
                fillEuler: new Vector3(18f, 52f, 0f),
                ambientSky: new Color(0.08f, 0.11f, 0.22f),
                ambientEquator: new Color(0.14f, 0.10f, 0.24f),
                ambientGround: new Color(0.04f, 0.04f, 0.07f),
                floorColor: new Color(0.07f, 0.08f, 0.12f));
        }

        private static void BuildStudio(
            string presetName,
            Color keyColor, float keyIntensity, Vector3 keyEuler,
            Color fillColor, float fillIntensity, Vector3 fillEuler,
            Color ambientSky, Color ambientEquator, Color ambientGround,
            Color floorColor)
        {
            var existing = GameObject.Find(StudioRootName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            var root = new GameObject(StudioRootName);
            Undo.RegisterCreatedObjectUndo(root, $"Create {presetName} Preview Studio");

            // キーライト（逆光 or メイン）
            CreateDirectionalLight(root.transform, "KeyLight", keyColor, keyIntensity, keyEuler, LightShadows.Soft);
            // フィルライト（顔の影を優しく起こす）
            CreateDirectionalLight(root.transform, "FillLight", fillColor, fillIntensity, fillEuler, LightShadows.None);

            // 反射床（ガイドの距離リングが映えるマットダークステージ）
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "StudioFloor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(9.0f, 0.05f, 9.0f);

            var floorMat = new Material(Shader.Find("Standard")) { name = $"PG_StudioFloor_{presetName}" };
            floorMat.color = floorColor;
            floorMat.SetFloat("_Metallic", 0.15f);
            floorMat.SetFloat("_Glossiness", 0.58f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            // 環境光（Trilight）を設定
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;

            Selection.activeGameObject = root;
            SceneView.RepaintAll();
        }

        private static void CreateDirectionalLight(
            Transform parent,
            string name,
            Color color,
            float intensity,
            Vector3 euler,
            LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
        }
    }
}
