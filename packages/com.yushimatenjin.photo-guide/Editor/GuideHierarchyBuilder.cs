using System.Collections.Generic;
using UnityEngine;
#if VRC_SDK_AVATARS
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.Dynamics;
#endif

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// ビルド時に生成された3Dガイドオブジェクト群と、NDMF AssetSaver へ登録すべきアセット一覧。
    /// 単一オブジェクト駆動アーキテクチャにより、12レシピ有効時でも MeshRenderer を 5〜6 個に抑制する。
    /// </summary>
    public class GeneratedGuideObjects
    {
        public GameObject Root;
        public GameObject DistanceRingObject;
        public GameObject GridObject;
        public GameObject HeightMarkerRoot;
        public GameObject HeightPoleObject;
        public GameObject HeightBarObject;
        public GameObject InstructionPlateRoot;
        public Dictionary<int, GameObject> RecipeTextObjects = new Dictionary<int, GameObject>();
        public GameObject CountdownRoot;
        public GameObject Countdown3;
        public GameObject Countdown2;
        public GameObject Countdown1;
        public GameObject CountdownSnap;
        public GameObject TwoShotSyncRoot;
        public GameObject TwoShotSenderObject;
        public GameObject SleepDimmerObject;

        // NDMF AssetSaver で保存する動的アセット
        public List<Object> GeneratedAssets = new List<Object>();
    }

    /// <summary>
    /// 柱2: フォト撮影サポート（構図ガイド）の3Dオブジェクト階層をアバター配下に非破壊で構築する。
    /// 12レシピ分のオブジェクトを複製せず、各パーツ1セットのみ生成してアニメーションで位置・スケール・シェーダーパラメータを切り替える。
    /// </summary>
    public static class GuideHierarchyBuilder
    {
        public const string GeneratedRootName = "__PhotoGuide_Runtime";
        public const string TwoShotRootName = "__PhotoGuide_TwoShotSync";

        public static GeneratedGuideObjects Build(
            Transform avatarRoot,
            PhotoCompositionGuide guide,
            float avatarHeight)
        {
            var result = new GeneratedGuideObjects();
            var rootGo = new GameObject(GeneratedRootName);
            rootGo.transform.SetParent(avatarRoot, false);
            rootGo.SetActive(false); // デフォルト非表示（IsLocal && PG_GuideShow 時に表示）
            result.Root = rootGo;

            // 1. 足元の距離リング (0.8m / 1.5m / 3.0m) - 1 Mesh / 1 Material
            if (guide.enableDistanceRing)
            {
                BuildDistanceRing(rootGo.transform, guide, result);
            }

            // 2. 単一の三分割グリッド板 - 1 Mesh / 1 Material（アニメーションで位置・サイズ・_Aspect・_FocusPointを切替）
            if (guide.enableRuleOfThirdsGrid)
            {
                BuildSingleRuleOfThirdsGrid(rootGo.transform, guide, result);
            }

            // 3. 単一の高さマーカー（グリッド左脇に配置・軽量6角柱 24 tris・1 Shared Material）
            if (guide.enableHeightMarker)
            {
                BuildSingleHeightMarker(rootGo.transform, guide, result);
            }

            // 4. 単一の指示プレート（Questモードでは TextMesh 非生成）
            if (guide.enableInstructionPlate && !guide.questSimplifiedMode)
            {
                BuildSingleInstructionPlate(rootGo.transform, guide, result);
            }

            // 5. カウントダウン表示（Questモードでは TextMesh 非生成）
            if (guide.enableCountdown && !guide.questSimplifiedMode)
            {
                BuildCountdownVisuals(rootGo.transform, avatarHeight, guide.highlightColor, result);
            }

            // 6. ツーショット同期Contact（リモート側でも動作するよう __PhotoGuide_Runtime から独立して常時Active配置）
            if (guide.enableCountdown && guide.enableTwoShotSync)
            {
                BuildTwoShotSyncContacts(avatarRoot, result);
            }

            return result;
        }

        /// <summary>
        /// VR睡眠用のローカル視界明るさ調整ディマー（わずか 12 tris の内向き Cube）を Head ボーン配下に生成する。
        /// </summary>
        public static GameObject BuildSleepDimmer(
            Transform avatarRoot,
            bool questSimplifiedMode,
            List<Object> generatedAssets)
        {
            Transform parent = avatarRoot;
            var animator = avatarRoot.GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (head != null) parent = head;
            }

            var dimmerGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dimmerGo.name = "__PhotoGuide_SleepDimmer";
            Object.DestroyImmediate(dimmerGo.GetComponent<Collider>());
            dimmerGo.transform.SetParent(parent, false);
            dimmerGo.transform.localPosition = Vector3.zero;
            dimmerGo.transform.localRotation = Quaternion.identity;
            dimmerGo.transform.localScale = Vector3.one * 0.45f;
            dimmerGo.SetActive(false);

            string shaderName = questSimplifiedMode
                ? "VRChat/Mobile/Particles/Alpha Blended"
                : "Yushimatenjin/PhotoGuide/SleepDimmer";
            Shader shader = Shader.Find(shaderName) ?? Shader.Find("Unlit/Transparent");
            var mat = new Material(shader) { name = "PG_SleepDimmer_Mat" };
            if (!questSimplifiedMode && mat.HasProperty("_Dimmer"))
            {
                mat.SetFloat("_Dimmer", 0f);
            }
            generatedAssets.Add(mat);

            var mr = dimmerGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            DisableLightingOverhead(mr);

            return dimmerGo;
        }

        private static void BuildDistanceRing(
            Transform parent,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects result)
        {
            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ringGo.name = "DistanceRing";
            Object.DestroyImmediate(ringGo.GetComponent<Collider>());
            ringGo.transform.SetParent(parent, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ringGo.transform.localScale = new Vector3(6.4f, 6.4f, 1f);

            string shaderName = guide.questSimplifiedMode
                ? "VRChat/Mobile/Particles/Additive"
                : "Yushimatenjin/PhotoGuide/DistanceRing";

            var mat = CreateShaderMaterial(shaderName, "PG_DistanceRing_Mat", result);
            if (!guide.questSimplifiedMode)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", guide.ringBaseColor);
                if (mat.HasProperty("_HighlightColor")) mat.SetColor("_HighlightColor", ToHdrColor(guide.highlightColor, 1.35f));
                if (mat.HasProperty("_MaxRadius")) mat.SetFloat("_MaxRadius", 3.2f);
                if (mat.HasProperty("_ActiveTier")) mat.SetFloat("_ActiveTier", 1f);
            }

            var mr = ringGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            DisableLightingOverhead(mr);

            result.DistanceRingObject = ringGo;
        }

        private static void BuildSingleRuleOfThirdsGrid(
            Transform parent,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects result)
        {
            var gridGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            gridGo.name = "RuleOfThirdsGrid";
            Object.DestroyImmediate(gridGo.GetComponent<Collider>());
            gridGo.transform.SetParent(parent, false);
            gridGo.transform.localPosition = new Vector3(0f, 1.25f, PhotoGuideConstants.DistanceMid);
            gridGo.transform.localRotation = Quaternion.identity;
            gridGo.transform.localScale = new Vector3(0.506f, 0.9f, 1f);

            string shaderName = guide.questSimplifiedMode
                ? "VRChat/Mobile/Particles/Additive"
                : "Yushimatenjin/PhotoGuide/RuleOfThirdsGrid";

            var mat = CreateShaderMaterial(shaderName, "PG_RuleOfThirdsGrid_Mat", result);
            if (!guide.questSimplifiedMode)
            {
                if (mat.HasProperty("_GridColor")) mat.SetColor("_GridColor", ToHdrColor(guide.gridColor, 1.15f));
                if (mat.HasProperty("_HighlightColor")) mat.SetColor("_HighlightColor", ToHdrColor(guide.highlightColor, 1.40f));
                if (mat.HasProperty("_Aspect")) mat.SetFloat("_Aspect", 9f / 16f);
                if (mat.HasProperty("_FocusPoint")) mat.SetFloat("_FocusPoint", (float)GridFocusPoint.UpperCenter);
            }

            var mr = gridGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            DisableLightingOverhead(mr);

            result.GridObject = gridGo;
        }

        private static void BuildSingleHeightMarker(
            Transform parent,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects result)
        {
            var markerRoot = new GameObject("HeightMarker");
            markerRoot.transform.SetParent(parent, false);
            result.HeightMarkerRoot = markerRoot;

            string shaderName = guide.questSimplifiedMode
                ? "VRChat/Mobile/Particles/Additive"
                : "Yushimatenjin/PhotoGuide/HeightMarker";

            var sharedMat = CreateShaderMaterial(shaderName, "PG_HeightMarker_SharedMat", result);
            if (!guide.questSimplifiedMode && sharedMat.HasProperty("_Color"))
            {
                sharedMat.SetColor("_Color", ToHdrColor(guide.highlightColor, 1.35f));
            }

            // 80 tris の Cylinder の代わりに軽量6角柱 (24 tris) を生成して共有
            Mesh hexPrism = CreateHexPrismMesh("PG_HexBeamMesh");
            result.GeneratedAssets.Add(hexPrism);

            var pole = CreateMeshObject("OpticalBeamPole", markerRoot.transform, hexPrism, sharedMat);
            pole.transform.localPosition = new Vector3(-0.35f, 0.6f, PhotoGuideConstants.DistanceMid);
            pole.transform.localScale = new Vector3(0.014f, 1.2f, 0.014f);
            result.HeightPoleObject = pole;

            // 水平ティックバー（Z軸90度回転でUV向きを長軸方向に一致）
            var bar = CreateMeshObject("CameraHeightBar", markerRoot.transform, hexPrism, sharedMat);
            bar.transform.localPosition = new Vector3(-0.35f, 1.2f, PhotoGuideConstants.DistanceMid);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bar.transform.localScale = new Vector3(0.014f, 0.14f, 0.014f);
            result.HeightBarObject = bar;
        }

        private static void BuildSingleInstructionPlate(
            Transform parent,
            PhotoCompositionGuide guide,
            GeneratedGuideObjects result)
        {
            var plateRoot = new GameObject("InstructionPlate");
            plateRoot.transform.SetParent(parent, false);
            plateRoot.transform.localPosition = new Vector3(0f, 0.65f, PhotoGuideConstants.DistanceMid);
            result.InstructionPlateRoot = plateRoot;

            var bgMat = CreateShaderMaterial("Yushimatenjin/PhotoGuide/InstructionPlate", "PG_InstructionPlate_Mat", result);
            if (bgMat.HasProperty("_AccentColor")) bgMat.SetColor("_AccentColor", ToHdrColor(guide.highlightColor, 1.3f));
            if (bgMat.HasProperty("_Aspect")) bgMat.SetFloat("_Aspect", 0.78f / 0.25f);

            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "FrostedPlateBG";
            Object.DestroyImmediate(bg.GetComponent<Collider>());
            bg.transform.SetParent(plateRoot.transform, false);
            bg.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            bg.transform.localScale = new Vector3(0.78f, 0.25f, 1f);
            var bgMr = bg.GetComponent<MeshRenderer>();
            bgMr.sharedMaterial = bgMat;
            DisableLightingOverhead(bgMr);

            // 有効レシピのテキストのみ生成（正立 Quaternion.identity・高精細 fontSize=84）
            foreach (var recipe in guide.GetEnabledRecipes())
            {
                var textGo = new GameObject($"Text_{recipe.id:00}");
                textGo.transform.SetParent(plateRoot.transform, false);
                textGo.transform.localPosition = new Vector3(0f, -0.008f, -0.004f);
                textGo.transform.localRotation = Quaternion.identity; // アバター側(-Z)から見て正立
                textGo.transform.localScale = Vector3.one * 0.0075f;
                textGo.SetActive(false);

                var tm = textGo.AddComponent<TextMesh>();
                tm.text = $"[{recipe.displayName}]  {recipe.GetTargetDistance():0.0}m\n{recipe.instructionText}";
                tm.fontSize = 84;
                tm.characterSize = 0.22f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.96f, 0.99f, 1f, 1f);

                result.RecipeTextObjects[recipe.id] = textGo;
            }
        }

        private static void BuildCountdownVisuals(
            Transform parent,
            float avatarHeight,
            Color highlightColor,
            GeneratedGuideObjects result)
        {
            var cdRoot = new GameObject("CountdownVisuals");
            cdRoot.transform.SetParent(parent, false);
            cdRoot.transform.localPosition = new Vector3(0f, avatarHeight + 0.30f, 0.75f);
            result.CountdownRoot = cdRoot;

            result.Countdown3 = CreateCountdownText(cdRoot.transform, "CD_3", "3", highlightColor);
            result.Countdown2 = CreateCountdownText(cdRoot.transform, "CD_2", "2", highlightColor);
            result.Countdown1 = CreateCountdownText(cdRoot.transform, "CD_1", "1", new Color(1f, 0.85f, 0.25f, 1f));
            result.CountdownSnap = CreateCountdownText(cdRoot.transform, "CD_Snap", "SNAP!", new Color(0.35f, 1f, 0.65f, 1f));
        }

        private static GameObject CreateCountdownText(Transform parent, string name, string label, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.identity; // アバター側(-Z)から見て正立
            go.transform.localScale = Vector3.one * 0.025f;
            go.SetActive(false);

            var tm = go.AddComponent<TextMesh>();
            tm.text = label;
            tm.fontSize = 96;
            tm.characterSize = 0.25f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            return go;
        }

        private static void BuildTwoShotSyncContacts(Transform avatarRoot, GeneratedGuideObjects result)
        {
#if VRC_SDK_AVATARS
            // ローカル限定ルートから独立して配置し、リモート側でも SyncSender が機能するようにする
            var syncRoot = new GameObject(TwoShotRootName);
            syncRoot.transform.SetParent(avatarRoot, false);
            syncRoot.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            result.TwoShotSyncRoot = syncRoot;

            var senderGo = new GameObject("SyncSender");
            senderGo.transform.SetParent(syncRoot.transform, false);
            senderGo.SetActive(false);

            var sender = senderGo.AddComponent<VRCContactSender>();
            sender.shapeType = ContactBase.ShapeType.Sphere;
            sender.radius = 3.5f;
            sender.collisionTags = new List<string> { PhotoGuideConstants.TwoShotContactTag };
            result.TwoShotSenderObject = senderGo;

            var receiverGo = new GameObject("SyncReceiver");
            receiverGo.transform.SetParent(syncRoot.transform, false);

            var receiver = receiverGo.AddComponent<VRCContactReceiver>();
            receiver.shapeType = ContactBase.ShapeType.Sphere;
            receiver.radius = 3.5f;
            receiver.collisionTags = new List<string> { PhotoGuideConstants.TwoShotContactTag };
            receiver.allowSelf = false;
            receiver.allowOthers = true;
            receiver.localOnly = true;
            receiver.receiverType = ContactReceiver.ReceiverType.Constant;
            receiver.parameter = PhotoGuideConstants.ParamTwoShotReceived;
#endif
        }

        /// <summary>
        /// 高さ1.0・半径0.5の軽量6角柱メッシュ（側面のみ・12トライアングル）を生成する。
        /// </summary>
        private static Mesh CreateHexPrismMesh(string meshName)
        {
            const int sides = 6;
            var mesh = new Mesh { name = meshName };
            var verts = new Vector3[(sides + 1) * 2];
            var normals = new Vector3[(sides + 1) * 2];
            var uvs = new Vector2[(sides + 1) * 2];
            var tris = new int[sides * 6];

            for (int i = 0; i <= sides; i++)
            {
                float t = i / (float)sides;
                float rad = t * Mathf.PI * 2f;
                float x = Mathf.Cos(rad) * 0.5f;
                float z = Mathf.Sin(rad) * 0.5f;
                Vector3 n = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));

                verts[i * 2] = new Vector3(x, -0.5f, z);
                normals[i * 2] = n;
                uvs[i * 2] = new Vector2(t, 0f);

                verts[i * 2 + 1] = new Vector3(x, 0.5f, z);
                normals[i * 2 + 1] = n;
                uvs[i * 2 + 1] = new Vector2(t, 1f);
            }

            int ti = 0;
            for (int i = 0; i < sides; i++)
            {
                int b0 = i * 2;
                int t0 = b0 + 1;
                int b1 = b0 + 2;
                int t1 = b0 + 3;

                tris[ti++] = b0; tris[ti++] = t0; tris[ti++] = b1;
                tris[ti++] = b1; tris[ti++] = t0; tris[ti++] = t1;
            }

            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            DisableLightingOverhead(mr);
            return go;
        }

        private static Material CreateShaderMaterial(string shaderName, string matName, GeneratedGuideObjects result)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                shader = Shader.Find("VRChat/Mobile/Particles/Additive")
                      ?? Shader.Find("Unlit/Transparent")
                      ?? Shader.Find("Standard");
            }
            var mat = new Material(shader) { name = matName };
            result.GeneratedAssets.Add(mat);
            return mat;
        }

        private static Color ToHdrColor(Color c, float intensity)
        {
            return new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);
        }

        private static void DisableLightingOverhead(Renderer r)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }
}
