using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TapTheFrog.Editor
{
    public static class PlayModeLauncher
    {
        const string BootScene = "Assets/_Project/Scenes/Boot.unity";

        [MenuItem("Tap the Frog/Play Boot Scene")]
        public static void PlayBootScene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(BootScene);
            EditorApplication.isPlaying = true;
        }

        /// <summary>
        /// Launch: Unity.exe -projectPath . -executeMethod TapTheFrog.Editor.PlayModeLauncher.EnterPlayMode
        /// (no -quit, so the Editor stays open in Play mode)
        /// </summary>
        public static void EnterPlayMode()
        {
            EditorApplication.delayCall += () =>
            {
                var scene = EditorSceneManager.OpenScene(BootScene);
                if (!scene.IsValid())
                {
                    Debug.LogError("Failed to open Boot.unity");
                    return;
                }

                EditorApplication.isPlaying = true;
                Debug.Log("Tap the Frog: entered Play mode on Boot scene.");
            };
        }
    }
}
