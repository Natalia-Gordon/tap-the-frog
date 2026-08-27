using UnityEditor;
using UnityEngine;

namespace TapTheFrog.Editor
{
    [InitializeOnLoad]
    public static class AutoConfigureAndroid
    {
        static AutoConfigureAndroid()
        {
            EditorApplication.delayCall += ApplyOnce;
        }

        static void ApplyOnce()
        {
            ForceBothInputBackends();

            if (EditorPrefs.GetBool("TapTheFrog.AndroidConfigured", false))
                return;

            AndroidBuildMenu.ConfigureAndroid();
            EditorPrefs.SetBool("TapTheFrog.AndroidConfigured", true);
            Debug.Log("Tap the Frog: Android player settings applied on first open.");
        }

        static void ForceBothInputBackends()
        {
            // Unity 6 may not expose PlayerSettings.activeInputHandler; edit via SerializedObject.
            // 0 = Input Manager, 1 = Input System, 2 = Both
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets == null || assets.Length == 0)
                    return;

                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue != 2)
                {
                    prop.intValue = 2;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("Tap the Frog: activeInputHandler set to Both via SerializedObject.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Tap the Frog: could not set activeInputHandler: " + e.Message);
            }
        }
    }
}
