using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Hicpacth.Editor
{
    internal static class AddToAvatarMenu
    {
        private const string MenuPath = "GameObject/ASTAROT Avatar Link/Add to Avatar";
        private const string PrefabGuid = "2fe37e38c3634867380ee79c32168a81";

        private static VRCAvatarDescriptor FindTarget(MenuCommand command)
        {
            var selected = command.context as GameObject ?? Selection.activeGameObject;
            if (selected == null || EditorUtility.IsPersistent(selected)) return null;

            var avatar = selected.GetComponentInParent<VRCAvatarDescriptor>(true);
            if (avatar == null || avatar.GetComponentInChildren<HicpacthBadges>(true) != null) return null;
            return avatar;
        }

        [MenuItem(MenuPath, true)]
        private static bool Validate(MenuCommand command) => FindTarget(command) != null;

        [MenuItem(MenuPath, false, 10)]
        private static void AddToAvatar(MenuCommand command)
        {
            var avatar = FindTarget(command);
            if (avatar == null) return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(PrefabGuid));
            if (prefab == null)
            {
                Debug.LogError("Could not find the ASTAROT Avatar Link prefab.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Add ASTAROT Avatar Link");
            Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(avatar.gameObject.scene);
        }
    }
}
