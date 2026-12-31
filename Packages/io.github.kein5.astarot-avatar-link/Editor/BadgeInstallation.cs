using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Dynamics.Constraint.Components;
using Installation = Hicpacth.HicpacthBadges.Installation;

namespace Hicpacth.Editor
{
    internal static class BadgeInstallation
    {
        private const string Place = "ASTAROT/Badges/Place";

        public static void Apply(Transform root, HicpacthBadges marker)
        {
            var parameters = marker.GetComponent<ModularAvatarParameters>();
            var merge = marker.GetComponent<ModularAvatarMergeAnimator>();
            if (marker.installation == Installation.PhrasesOnly)
            {
                parameters.parameters.RemoveAll(p => p.nameOrPrefix != "ASTAROT/Phrase");
                Object.DestroyImmediate(merge);
                Object.DestroyImmediate(marker.transform.Find("Menu/Show badges").gameObject);
                Object.DestroyImmediate(marker.transform.Find("Menu/Badge position").gameObject);
                Object.DestroyImmediate(marker.badges.gameObject);
                Object.DestroyImmediate(marker.transform.Find("Anchors").gameObject);
                return;
            }

            BadgePlacement.Apply(root, marker);
            if (marker.installation != Installation.Switchable)
            {
                parameters.parameters.RemoveAll(p => p.nameOrPrefix == Place);
                Object.DestroyImmediate(marker.transform.Find("Menu/Badge position").gameObject);
                var controller = Object.Instantiate((AnimatorController)merge.animator);
                controller.layers = controller.layers.Where(l => l.name != "ASTAROT Badges: Place").ToArray();
                controller.parameters = controller.parameters.Where(p => p.name != Place).ToArray();
                merge.animator = controller;
                Object.DestroyImmediate(marker.badges.GetComponent<VRCParentConstraint>());

                // Keep the relative animation paths intact until MA processes the bone proxy.
                var anchor = marker.installation == Installation.AboveHead ? marker.anchorHead :
                    marker.installation == Installation.Chest ? marker.anchorChest : marker.anchorWrist;
                marker.badges.SetPositionAndRotation(anchor.position, anchor.rotation);
                var proxy = marker.badges.gameObject.AddComponent<ModularAvatarBoneProxy>();
                proxy.boneReference = anchor.GetComponent<ModularAvatarBoneProxy>().boneReference;
                proxy.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose;
                Object.DestroyImmediate(marker.transform.Find("Anchors").gameObject);
            }

            if (marker.useParticles) ParticleBadges.Apply(marker);
            else if (!marker.separateMeshes) CombinedBadges.Apply(marker);
        }
    }
}
