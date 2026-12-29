using UnityEditor;

namespace Hicpacth.Editor
{
    [CustomEditor(typeof(HicpacthBadges))]
    internal sealed class HicpacthBadgesEditor : UnityEditor.Editor
    {
        private const string Help =
            "Shows ASTAROT's state as badges: translating, text to speech speaking and the voice changer. " +
            "Turn on Settings > Experimental > \"Link with your avatar's parameters\" in ASTAROT 0.8.0 or later.\n" +
            "ASTAROT の状態（翻訳中、読み上げ中、ボイスチェンジャー）をバッジで表示します。" +
            "ASTAROT 0.8.0 以降の「設定」→「実験的機能」→「アバターのパラメーターと連携する」をオンにしてください。";

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(Help, MessageType.Info);
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.placeAutomatically)));
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.size)));
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.useParticles)));
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.anchorHead)));
                EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.anchorChest)));
                EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.anchorWrist)));
                EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(HicpacthBadges.badges)));
            }
            serializedObject.ApplyModifiedProperties();
        }
    }
}
