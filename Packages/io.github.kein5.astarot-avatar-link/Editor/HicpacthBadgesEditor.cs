using UnityEditor;

namespace Hicpacth.Editor
{
    [CustomEditor(typeof(HicpacthBadges))]
    internal sealed class HicpacthBadgesEditor : UnityEditor.Editor
    {
        private const string Help =
            "Enable the Avatar Link node in ASTAROT 0.11.0 or later. Choose Installation before uploading.\n" +
            "ASTAROT 0.11.0 以降で Avatar Link ノードを有効にしてください。アップロード前に Installation で表示方法を選べます。";

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(Help, MessageType.Info);
            serializedObject.Update();
            var installation = serializedObject.FindProperty(nameof(HicpacthBadges.installation));
            EditorGUILayout.PropertyField(installation);
            if (installation.enumValueIndex != (int)HicpacthBadges.Installation.PhrasesOnly)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.placeAutomatically)));
                EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.size)));
                var particles = serializedObject.FindProperty(nameof(HicpacthBadges.useParticles));
                EditorGUILayout.PropertyField(particles);
                if (!particles.boolValue)
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.separateMeshes)));
                }
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
