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

            // Force player scripts to recompile — incremental builds sometimes reuse a stale DLL.
            TryDeleteDir("Library/Bee/PlayerScriptAssemblies");
            TryDeleteFile("Builds/Windows/TapTheFrog_Data/Managed/Assembly-CSharp.dll");
            TryDeleteFile("Builds/Windows/TapTheFrog_Data/Managed/Assembly-CSharp.pdb");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Boot.unity" },
                locationPathName = WinOut,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.CleanBuildCache
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Windows build failed: " + report.summary.result);

            // Ensure runtime art is present next to the player (Resources bake can lag StreamingAssets).
            var dstDir = Path.Combine("Builds", "Windows", "TapTheFrog_Data", "StreamingAssets");
            Directory.CreateDirectory(dstDir);
            foreach (var name in new[]
                     {
                         "jump_rules_popup.png", "jump_rules_cta.png", "jump_timer.png", "frog_with_clock.png",
                         "frog_surprised.png", "frog_happy.png"
                     })
            {
                var src = Path.Combine("Assets", "_Project", "Resources", "Art", name);
                if (File.Exists(src))
                    File.Copy(src, Path.Combine(dstDir, name), true);
            }

            var musicSrc = Path.Combine("Assets", "StreamingAssets", "Lilypad_Leap.mp3");
            if (!File.Exists(musicSrc))
                musicSrc = Path.Combine("docs", "music", "jump-the-frog", "Lilypad_Leap.mp3");
            if (!File.Exists(musicSrc))
                musicSrc = Path.Combine("docs", "jump-the-frog", "music", "Lilypad_Leap.mp3");
            if (File.Exists(musicSrc))
                File.Copy(musicSrc, Path.Combine(dstDir, "Lilypad_Leap.mp3"), true);

            var splashSrc = Path.Combine("Assets", "StreamingAssets", "sfx_water_splash.mp3");
            if (!File.Exists(splashSrc))
                splashSrc = Path.Combine("docs", "music", "jump-the-frog",
                    "zapsplat_cartoon_slime_big_squelch_splash_48194.mp3");
            if (!File.Exists(splashSrc))
                splashSrc = Path.Combine("docs", "jump-the-frog", "music",
                    "zapsplat_cartoon_slime_big_squelch_splash_48194.mp3");
            if (File.Exists(splashSrc))
                File.Copy(splashSrc, Path.Combine(dstDir, "sfx_water_splash.mp3"), true);

            Debug.Log("Windows build OK: " + Path.GetFullPath(WinOut));
        }

        static void TryDeleteDir(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Could not delete " + path + ": " + e.Message);
            }
        }

        static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Could not delete " + path + ": " + e.Message);
            }
        }

        /// <summary>CI/batch: Unity.exe -batchmode -quit -projectPath . -executeMethod TapTheFrog.Editor.DevPlayBuild.BuildWindowsDev</summary>
        public static void BuildWindowsDevBatch()
        {
            BuildWindowsDev();
            EditorApplication.Exit(0);
        }
    }
}
