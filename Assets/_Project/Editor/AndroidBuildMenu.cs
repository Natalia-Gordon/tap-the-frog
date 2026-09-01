using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TapTheFrog.Editor
{
    public static class AndroidBuildMenu
    {
        const string OutputDir = "Builds/Android";

        [MenuItem("Tap the Frog/Build Android APK (Debug)")]
        public static void BuildApkDebug()
        {
            Build(false, false);
        }

        [MenuItem("Tap the Frog/Build Android AAB (Release)")]
        public static void BuildAabRelease()
        {
            Build(true, true);
        }

        // Used by CommandLineBuild / scripts/build-android.ps1

        [MenuItem("Tap the Frog/Configure Android Player Settings")]
        public static void ConfigureAndroid()
        {
            PlayerSettings.companyName = "NataliaGordon";
            PlayerSettings.productName = "Tap the Frog";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.nataliagordon.tapthefrog");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.buildAppBundle = true;
            Debug.Log("Android player settings configured for Tap the Frog.");
        }

        public static bool Build(bool appBundle, bool release)
        {
            ConfigureAndroid();
            AndroidSdkSetup.ApplyExternalToolPaths();
            if (release)
                AndroidSigning.TryApplyReleaseSigning();

            Directory.CreateDirectory(OutputDir);
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

            var ext = appBundle ? "aab" : "apk";
            var path = Path.Combine(OutputDir, $"TapTheFrog_1.0.0.{ext}");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Boot.unity" },
                locationPathName = path,
                target = BuildTarget.Android,
                options = release ? BuildOptions.None : BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Android build succeeded: {path}");
                return true;
            }

            Debug.LogError($"Android build failed: {report.summary.result}");
            return false;
        }
    }
}
