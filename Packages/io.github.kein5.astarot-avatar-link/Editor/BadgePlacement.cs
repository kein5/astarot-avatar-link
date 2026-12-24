using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Hicpacth.Editor
{
    /// <summary>
    /// Where the badges go on a given avatar. The anchors keep their world pose when Modular Avatar
    /// puts them on their bones (Bone Proxy, keep world pose), so placing them here, in the
    /// avatar's pose at build time, places them on the avatar.
    /// </summary>
    internal static class BadgePlacement
    {
        /// <summary>The eye height the sizes below are drawn for, in meters.</summary>
        internal const float ReferenceEyeHeight = 1.25f;
        /// <summary>The row's center above the eyes.</summary>
        internal const float HeadClearance = 0.24f;
        /// <summary>From the chest bone toward the neck, as a fraction of the way.</summary>
        internal const float ChestRise = 0.3f;
        /// <summary>In front of the chest bone.</summary>
        internal const float ChestDepth = 0.17f;
        /// <summary>From the wrist toward the elbow.</summary>
        internal const float WristBack = 0.07f;
        /// <summary>Above the wrist, over the back of the hand in a T or A pose, clear of the forearm.</summary>
        internal const float WristLift = 0.1f;

        public static void Apply(Transform avatarRoot, HicpacthBadges badges)
        {
            var animator = avatarRoot.GetComponent<Animator>();
            var human = animator != null && animator.avatar != null && animator.isHuman;
            var chestBone = HumanBodyBones.Chest;
            if (human)
            {
                chestBone = FirstPresent(animator, HumanBodyBones.UpperChest, HumanBodyBones.Chest, HumanBodyBones.Spine);
                SetBone(badges.anchorChest, chestBone);
            }

            if (!badges.placeAutomatically || !human)
            {
                if (badges.placeAutomatically)
                {
                    Debug.LogWarning("[ASTAROT Avatar Link] The avatar has no humanoid rig, so the badges are not fitted to it.", badges);
                }
                if (badges.badges != null)
                {
                    badges.badges.localScale = Vector3.one * badges.size;
                }
                return;
            }

            var up = avatarRoot.up;
            var forward = avatarRoot.forward;
            var origin = avatarRoot.position;
            float Height(Vector3 point) => Vector3.Dot(point - origin, up);

            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var eyeHeight = EyeHeight(avatarRoot, head, Height);
            var k = Mathf.Clamp(eyeHeight / ReferenceEyeHeight, 0.1f, 10f);

            if (badges.anchorHead != null && head != null)
            {
                var abovePosition = head.position + up * (eyeHeight - Height(head.position) + HeadClearance * k);
                Place(badges.anchorHead, abovePosition, avatarRoot.rotation);
                SetBone(badges.anchorHead, HumanBodyBones.Head);
            }

            var chest = animator.GetBoneTransform(chestBone);
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            if (neck == null)
            {
                neck = head;
            }
            if (badges.anchorChest != null && chest != null && neck != null)
            {
                var chestPosition = Vector3.Lerp(chest.position, neck.position, ChestRise) + forward * (ChestDepth * k);
                Place(badges.anchorChest, chestPosition, avatarRoot.rotation);
            }

            var lowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (badges.anchorWrist != null && lowerArm != null && hand != null)
            {
                var towardElbow = (lowerArm.position - hand.position).normalized;
                var wristPosition = hand.position + towardElbow * (WristBack * k) + up * (WristLift * k);
                Place(badges.anchorWrist, wristPosition, avatarRoot.rotation);
                SetBone(badges.anchorWrist, HumanBodyBones.LeftLowerArm);
            }

            if (badges.badges != null)
            {
                var parentScale = badges.badges.parent != null ? badges.badges.parent.lossyScale.y : 1f;
                badges.badges.localScale = Vector3.one * (k * badges.size / Mathf.Max(parentScale, 1e-4f));
            }
        }

        /// <summary>
        /// The eye height above the avatar's root: the descriptor's view position, or, without
        /// one, a little above the head bone.
        /// </summary>
        private static float EyeHeight(Transform avatarRoot, Transform head, System.Func<Vector3, float> height)
        {
            var descriptor = avatarRoot.GetComponent<VRCAvatarDescriptor>();
            if (descriptor != null)
            {
                // A distance in the world, so the root's scale is already in it.
                var eye = descriptor.ViewPosition.y;
                if (eye > 0.01f)
                {
                    return eye;
                }
            }
            return head != null ? Mathf.Max(height(head.position) * 1.08f, 0.01f) : ReferenceEyeHeight;
        }

        private static HumanBodyBones FirstPresent(Animator animator, params HumanBodyBones[] bones)
        {
            foreach (var bone in bones)
            {
                if (animator.GetBoneTransform(bone) != null)
                {
                    return bone;
                }
            }
            return bones[bones.Length - 1];
        }

        private static void Place(Transform anchor, Vector3 position, Quaternion rotation)
        {
            anchor.SetPositionAndRotation(position, rotation);
        }

        private static void SetBone(Transform anchor, HumanBodyBones bone)
        {
            if (anchor == null || !anchor.TryGetComponent<ModularAvatarBoneProxy>(out var proxy))
            {
                return;
            }
            proxy.boneReference = bone;
            proxy.subPath = "";
            proxy.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose;
        }
    }
}
