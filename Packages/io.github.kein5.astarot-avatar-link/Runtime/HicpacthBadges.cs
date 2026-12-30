using UnityEngine;
using VRC.SDKBase;

namespace Hicpacth
{
    /// <summary>
    /// Marks the root of the ASTAROT Avatar Link prefab and holds its settings. It only exists in
    /// the editor: the build places the badges with it and then removes it (IEditorOnly), so it
    /// never reaches the uploaded avatar.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ASTAROT Avatar Link/ASTAROT Avatar Link Badges")]
    [HelpURL("https://github.com/kein5/astarot-avatar-link#readme")]
    public sealed class HicpacthBadges : MonoBehaviour, IEditorOnly
    {
        /// <summary>
        /// On, the build puts the three anchors (above the head, on the chest, on the left wrist)
        /// where they fit this avatar, from its bones and view position, and sizes the badges to
        /// its height. Off, the anchors stay where they were placed by hand.
        /// </summary>
        [Tooltip("On: the anchors and the badges' size are fitted to the avatar when it is built. Off: the anchors stay where you put them.")]
        public bool placeAutomatically = true;

        /// <summary>The badges' size, as a factor on the fitted size (1 is the default).</summary>
        [Tooltip("The badges' size, as a factor of the fitted size.")]
        [Range(0.25f, 4f)]
        public float size = 1f;

        [Tooltip("Build each badge as one view-aligned mesh particle. Check the resulting performance rank in the VRChat SDK.")]
        public bool useParticles;

        public enum Installation { Switchable, AboveHead, Chest, LeftWrist, PhrasesOnly }

        [Tooltip("Choose the position at build time, keep the position menu, or install only the phrase buttons.")]
        public Installation installation;

        [Tooltip("Use four ordinary mesh renderers instead of one skinned mesh.")]
        public bool separateMeshes;

        /// <summary>The objects the build works on, set in the prefab.</summary>
        public Transform anchorHead;
        public Transform anchorChest;
        public Transform anchorWrist;
        public Transform badges;
    }
}
