using UnityEditor;
using UnityEngine;

namespace TapTheFrog.Editor
{
    /// <summary>
    /// Headless CI:
    /// Unity.exe -quit -batchmode -projectPath . -executeMethod TapTheFrog.Editor.CommandLineBuild.BuildAndroidAab
    /// GameCI: buildMethod TapTheFrog.Editor.CommandLineBuild.BuildAndroidAabForCi
    /// </summary>
    public static class CommandLineBuild
    {
        public static void BuildAndroidAab()
        {
            var ok = AndroidBuildMenu.Build(true, true);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void BuildAndroidApk()
        {
            var ok = AndroidBuildMenu.Build(false, false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>GameCI-compatible entry (does not call EditorApplication.Exit).</summary>
        public static void BuildAndroidAabForCi()
        {
            if (!AndroidBuildMenu.Build(true, true))
                throw new System.Exception("Tap the Frog Android AAB build failed.");
        }
    }
}
