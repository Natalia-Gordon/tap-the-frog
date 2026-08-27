using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TapTheFrog.Editor
{
    public static class DevPlayBuild
    {
        const string WinOut = "Builds/Windows/TapTheFrog.exe";

        [MenuItem("Tap the Frog/Build Windows Standalone (Dev)")]
        public static void BuildWindowsDev()
        {
            Directory.CreateDirectory("Builds/Windows");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Boot.unity" },
                locationPathName = WinOut,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Windows build failed: " + report.summary.result);
            Debug.Log("Windows build OK: " + Path.GetFullPath(WinOut));
        }

        /// <summary>CI/batch: Unity.exe -batchmode -quit -projectPath . -executeMethod TapTheFrog.Editor.DevPlayBuild.BuildWindowsDev</summary>
        public static void BuildWindowsDevBatch()
        {
            BuildWindowsDev();
            EditorApplication.Exit(0);
        }
    }
}
