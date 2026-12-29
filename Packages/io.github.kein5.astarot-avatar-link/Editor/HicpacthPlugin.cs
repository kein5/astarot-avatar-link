using nadena.dev.ndmf;
using UnityEngine;

[assembly: ExportsPlugin(typeof(Hicpacth.Editor.HicpacthPlugin))]

namespace Hicpacth.Editor
{
    /// <summary>
    /// The build step of ASTAROT Avatar Link. Before Modular Avatar moves the anchors onto the
    /// bones, it fits them and the badges' size to the avatar (when the prefab asks for it), picks
    /// a chest bone the avatar has, and removes the editor-only marker.
    /// </summary>
    internal sealed class HicpacthPlugin : Plugin<HicpacthPlugin>
    {
        public override string QualifiedName => "io.github.kein5.astarot-avatar-link";
        public override string DisplayName => "ASTAROT Avatar Link";

        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving)
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Fit the ASTAROT badges to the avatar", context =>
                {
                    foreach (var badges in context.AvatarRootObject.GetComponentsInChildren<HicpacthBadges>(true))
                    {
                        BadgePlacement.Apply(context.AvatarRootTransform, badges);
                        if (badges.useParticles)
                        {
                            ParticleBadges.Apply(badges);
                        }
                        Object.DestroyImmediate(badges);
                    }
                });
        }
    }
}
