using System.Collections.Generic;
using UnityEngine;
#if VRC_SDK_VRCSDK3
using VRC.SDKBase;
#endif

namespace Yushimatenjin.PhotoGuide
{
    /// <summary>
    /// 柱2: フォト撮影サポート（構図ガイド、MA / NDMF 非破壊セットアップ用コンポーネント）。
    /// 構図レシピを選ぶと三分割グリッド板・距離リング・高さマーカー・指示プレート・カウントダウンを
    /// ローカル限定（IsLocal）で同時表示する。
    /// </summary>
    [AddComponentMenu("yushimatenjin/VRC Photo Guide/Photo Composition Guide")]
    [DisallowMultipleComponent]
    public class PhotoCompositionGuide : MonoBehaviour
#if VRC_SDK_VRCSDK3
        , IEditorOnly
#endif
    {
        [Header("構図レシピ一覧")]
        public List<CompositionRecipe> recipes = new List<CompositionRecipe>();

        [Header("ガイド表示パーツ")]
        [Tooltip("自分にだけ見えるローカル表示（IsLocalパラメータで他者には非表示）")]
        public bool localOnly = true;

        [Tooltip("三分割グリッド板（カメラ想定位置に浮かぶ枠）")]
        public bool enableRuleOfThirdsGrid = true;

        [Tooltip("距離リング（足元に0.8m / 1.5m / 3.0mの輪を表示し、推奨距離が光る）")]
        public bool enableDistanceRing = true;

        [Tooltip("高さマーカー（顔/胸/腰/ローアングル等のカメラ推奨高さ）")]
        public bool enableHeightMarker = true;

        [Tooltip("指示プレート（短い撮影アドバイスをローカル表示）")]
        public bool enableInstructionPlate = true;

        [Header("カウントダウン & ツーショット同期")]
        [Tooltip("3-2-1カウントダウンでポーズ・表情・揺れ物を固定")]
        public bool enableCountdown = true;

        [Tooltip("ツーショット用に周囲の同ツール使用者とContactで3-2-1同期")]
        public bool enableTwoShotSync = true;

        [Header("見た目・互換性設定")]
        [Tooltip("Quest向け簡略化モード（シェーダーや指示プレートを軽量化）")]
        public bool questSimplifiedMode = false;

        public Color gridColor = new Color(1f, 1f, 1f, 0.85f);
        public Color highlightColor = new Color(0.25f, 0.9f, 1f, 0.95f);
        public Color ringBaseColor = new Color(1f, 1f, 1f, 0.35f);

        [Header("SceneView プレビュー")]
        [Tooltip("UnityのSceneビュー上でプレビュー表示するレシピインデックス (0始まり)")]
        public int previewRecipeIndex = 0;

        public bool showSceneGizmos = true;

        private void Reset()
        {
            if (recipes == null || recipes.Count == 0)
            {
                recipes = PhotoRecipeCatalog.CreateAll12Recipes();
            }
        }

        public List<CompositionRecipe> GetEnabledRecipes()
        {
            var result = new List<CompositionRecipe>();
            if (recipes == null) return result;
            foreach (var r in recipes)
            {
                if (r != null && r.enabled)
                {
                    result.Add(r);
                }
            }
            return result;
        }

        /// <summary>
        /// このコンポーネントが消費する Synced Expression Parameter のビット数を見積もる。
        /// ガイド表示ON/OFF系はすべて Local 専用（0 bit）に抑える。
        /// </summary>
        public int EstimateSyncedParameterBits()
        {
            int bits = 8; // PG_Recipe (Int)
            if (enableCountdown) bits += 1; // PG_Countdown (Bool)
            return bits;
        }

        private void OnDrawGizmosSelected()
        {
            if (!showSceneGizmos || recipes == null || recipes.Count == 0) return;

            int idx = Mathf.Clamp(previewRecipeIndex, 0, recipes.Count - 1);
            var recipe = recipes[idx];
            if (recipe == null) return;

            var avatarController = GetComponentInParent<PhotoAvatarController>();
            if (avatarController == null) avatarController = GetComponent<PhotoAvatarController>();
            float avatarHeight = avatarController != null ? avatarController.avatarHeight : PhotoGuideConstants.DefaultAvatarHeight;

            Transform root = transform.root;
            Vector3 origin = root.position;
            Vector3 forward = root.forward;
            Vector3 right = root.right;
            Vector3 up = Vector3.up;

            // 1. 距離リング (0.8m / 1.5m / 3.0m)
            if (enableDistanceRing)
            {
                DrawGizmoCircle(origin + up * 0.02f, PhotoGuideConstants.DistanceNear,
                    recipe.distanceTier == DistanceTier.Near08m ? highlightColor : ringBaseColor);
                DrawGizmoCircle(origin + up * 0.02f, PhotoGuideConstants.DistanceMid,
                    recipe.distanceTier == DistanceTier.Mid15m ? highlightColor : ringBaseColor);
                DrawGizmoCircle(origin + up * 0.02f, PhotoGuideConstants.DistanceFar,
                    recipe.distanceTier == DistanceTier.Far30m ? highlightColor : ringBaseColor);
            }

            float targetDist = recipe.GetTargetDistance();
            float camHeight = recipe.GetCameraHeightMeters(avatarHeight);
            Vector3 guideCenter = origin + forward * targetDist + up * camHeight;

            // 2. 三分割グリッド板プレビュー
            if (enableRuleOfThirdsGrid)
            {
                Vector2 dim = recipe.GetGridDimensions();
                float hw = dim.x * 0.5f;
                float hh = dim.y * 0.5f;

                Gizmos.color = gridColor;
                Vector3 tl = guideCenter - right * hw + up * hh;
                Vector3 tr = guideCenter + right * hw + up * hh;
                Vector3 bl = guideCenter - right * hw - up * hh;
                Vector3 br = guideCenter + right * hw - up * hh;

                // 外枠
                Gizmos.DrawLine(tl, tr);
                Gizmos.DrawLine(tr, br);
                Gizmos.DrawLine(br, bl);
                Gizmos.DrawLine(bl, tl);

                // 三分割線
                float thirdW = dim.x / 3f;
                float thirdH = dim.y / 3f;
                Gizmos.DrawLine(tl + right * thirdW, bl + right * thirdW);
                Gizmos.DrawLine(tl + right * (thirdW * 2f), bl + right * (thirdW * 2f));
                Gizmos.DrawLine(tl - up * thirdH, tr - up * thirdH);
                Gizmos.DrawLine(tl - up * (thirdH * 2f), tr - up * (thirdH * 2f));
            }

            // 3. 高さマーカープレビュー
            if (enableHeightMarker)
            {
                Gizmos.color = highlightColor;
                Vector3 markerBase = origin + forward * targetDist;
                Gizmos.DrawLine(markerBase, guideCenter);
                Gizmos.DrawWireSphere(guideCenter, 0.05f);
            }
        }

        private static void DrawGizmoCircle(Vector3 center, float radius, Color color)
        {
            Gizmos.color = color;
            const int segments = 48;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
