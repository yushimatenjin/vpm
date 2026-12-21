using System.Collections.Generic;
using UnityEngine;

namespace Yushimatenjin.PhotoGuide.Editor
{
    public static class AvatarAnalysisUtility
    {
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
                    float estimated = (head.position.y - footY) * 1.12f;
                    if (estimated >= 0.4f && estimated <= 3.5f) return Mathf.Round(estimated * 100f) / 100f;
                }
            }
            var renderers = avatarRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);
                return Mathf.Round(Mathf.Clamp(combined.size.y, 0.5f, 3.0f) * 100f) / 100f;
            }
            return PhotoGuideConstants.DefaultAvatarHeight;
        }

        public static string GetRelativePath(Transform root, Transform target)
        {
            if (root == null || target == null || root == target) return string.Empty;
            var parts = new List<string>();
            Transform current = target;
            while (current != null && current != root) { parts.Add(current.name); current = current.parent; }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
