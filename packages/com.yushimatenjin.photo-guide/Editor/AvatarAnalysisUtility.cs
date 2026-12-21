using System;
using System.Collections.Generic;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    /// <summary>
    /// アバターの身長自動検出・表情メッシュ検出・ブレンドシェイプ自動マッピングを行うユーティリティ。
    /// </summary>
    public static class AvatarAnalysisUtility
    {
        private static readonly Dictionary<ExpressionType, string[]> ExpressionKeywords =
            new Dictionary<ExpressionType, string[]>
            {
                { ExpressionType.Smile, new[] { "smile", "joy", "happy", "laugh", "egao", "笑顔", "笑い", "にっこり", "ニコ" } },
                { ExpressionType.Wink, new[] { "wink", "blink_r", "blink_l", "ウインク", "ウィンク", "片目" } },
                { ExpressionType.Sleepy, new[] { "sleepy", "sleep", "jito", "drowsy", "眠", "ジト", "半目", "ねむ" } },
                { ExpressionType.Surprised, new[] { "surprise", "shock", "odoroki", "驚", "びっくり", "おどろき" } },
                { ExpressionType.Blush, new[] { "blush", "cheek", "tere", "shy", "赤面", "照れ", "チーク", "頬" } },
                { ExpressionType.Cool, new[] { "cool", "serious", "neutral", "smug", "すまし", "真顔", "クール" } }
            };

        /// <summary>
        /// アバターの身長 (m) をHumanoidボーンまたはMeshバウンディングボックスから推定する。
        /// </summary>
        public static float DetectAvatarHeight(GameObject avatarRoot)
        {
            if (avatarRoot == null) return PhotoGuideConstants.DefaultAvatarHeight;

            var animator = avatarRoot.GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);

                if (head != null && (leftFoot != null || rightFoot != null))
                {
                    float footY = leftFoot != null && rightFoot != null
                        ? Mathf.Min(leftFoot.position.y, rightFoot.position.y)
                        : (leftFoot != null ? leftFoot.position.y : rightFoot.position.y);

                    // Headボーンは頭頂より約10〜12%下にあるため補正
                    float estimated = (head.position.y - footY) * 1.12f;
                    if (estimated >= 0.4f && estimated <= 3.5f)
                    {
                        return Mathf.Round(estimated * 100f) / 100f;
                    }
                }
            }

            // フォールバック: SkinnedMeshRenderer 全体のバウンズから推定
            var renderers = avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    combined.Encapsulate(renderers[i].bounds);
                }
                float h = Mathf.Clamp(combined.size.y, 0.5f, 3.0f);
                return Mathf.Round(h * 100f) / 100f;
            }

            return PhotoGuideConstants.DefaultAvatarHeight;
        }

        /// <summary>
        /// 表情ブレンドシェイプを持つ可能性が最も高い SkinnedMeshRenderer（通常は Body）を検出する。
        /// </summary>
        public static SkinnedMeshRenderer DetectFaceMesh(GameObject avatarRoot)
        {
            if (avatarRoot == null) return null;

            SkinnedMeshRenderer best = null;
            int bestScore = -1;

            foreach (var smr in avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr == null || smr.sharedMesh == null) continue;
                int count = smr.sharedMesh.blendShapeCount;
                if (count == 0) continue;

                int score = count;
                string lower = smr.name.ToLowerInvariant();
                if (lower == "body" || lower.Contains("face") || lower.Contains("head"))
                {
                    score += 1000;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = smr;
                }
            }

            return best;
        }

        /// <summary>
        /// 検出されたフェイスメッシュのブレンドシェイプ名から各表情プリセットを自動マッピングする。
        /// </summary>
        public static List<ExpressionMapping> AutoMapExpressions(SkinnedMeshRenderer faceMesh)
        {
            var mappings = new List<ExpressionMapping>();
            var shapeNames = new List<string>();

            if (faceMesh != null && faceMesh.sharedMesh != null)
            {
                int count = faceMesh.sharedMesh.blendShapeCount;
                for (int i = 0; i < count; i++)
                {
                    shapeNames.Add(faceMesh.sharedMesh.GetBlendShapeName(i));
                }
            }

            foreach (var kv in ExpressionKeywords)
            {
                var mapping = new ExpressionMapping { expressionType = kv.Key };
                string matched = FindBestBlendShape(shapeNames, kv.Value);
                if (!string.IsNullOrEmpty(matched))
                {
                    mapping.blendShapes.Add(new ExpressionBlendShapeEntry
                    {
                        blendShapeName = matched,
                        weight = 100f
                    });
                }
                mappings.Add(mapping);
            }

            return mappings;
        }

        private static string FindBestBlendShape(List<string> shapeNames, string[] keywords)
        {
            foreach (string kw in keywords)
            {
                string kwLower = kw.ToLowerInvariant();
                foreach (string name in shapeNames)
                {
                    if (name.ToLowerInvariant().Contains(kwLower))
                    {
                        return name;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// アバター直下からの相対パスを取得する（AnimationClip の EditorCurveBinding 用）。
        /// </summary>
        public static string GetRelativePath(Transform root, Transform target)
        {
            if (root == null || target == null || root == target) return string.Empty;

            var parts = new List<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                parts.Add(current.name);
                current = current.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
