using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TapTheFrog.Editor
{
    public static class AndroidBuildMenu
    {
        const string OutputDir = "Builds/Android";
        const string DefaultVersionName = "1.0.1";
        const int DefaultVersionCode = 2;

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
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nataliagordon.tapthefrog");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            // Large-screen / foldable support (Google Play recommendation):
            // allow all orientations and resizable multi-window activity.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.resizeableActivity = true;
            ApplyVersion();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            // R8 minify (Java/Kotlin DEX). Pair with shrinkResources in launcherTemplate.gradle.
            PlayerSettings.Android.minifyRelease = true;
            PlayerSettings.Android.minifyDebug = false;
            // Strip unused managed / engine code (complements R8; most game code is IL2CPP native).
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            EnableCustomAndroidBuildTemplates();
            // Public symbol table zip for Google Play Android Vitals (native / IL2CPP crashes).
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
            EditorUserBuildSettings.buildAppBundle = true;
            Debug.Log(
                "Android player settings configured for Tap the Frog. " +
                "versionName=" + PlayerSettings.bundleVersion +
                " versionCode=" + PlayerSettings.Android.bundleVersionCode +
                " minifyRelease=true shrinkResources=template managedStrip=High" +
                " createSymbols=Public");
        }

        /// <summary>
        /// Turns on custom Gradle/ProGuard templates under Assets/Plugins/Android
        /// (needed for shrinkResources + R8 full-mode properties).
        /// </summary>
        static void EnableCustomAndroidBuildTemplates()
        {
            var playerSettings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            if (playerSettings == null)
            {
                Debug.LogWarning("Could not load PlayerSettings asset to enable custom Android templates.");
                return;
            }

            var so = new SerializedObject(playerSettings);
            SetBool(so, "useCustomLauncherGradleManifest", true);
            SetBool(so, "useCustomMainGradleTemplate", true);
            SetBool(so, "useCustomGradlePropertiesTemplate", true);
            SetBool(so, "useCustomProguardFile", true);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(SerializedObject so, string propertyName, bool value)
        {
            var prop = so.FindProperty(propertyName);
            if (prop == null || prop.propertyType != SerializedPropertyType.Boolean)
            {
                Debug.LogWarning("Missing PlayerSettings bool: " + propertyName);
                return;
            }

            prop.boolValue = value;
        }

        /// <summary>
        /// Version sources (first match wins for overrides):
        /// 1. Env TAPTHEFROG_VERSION_NAME / TAPTHEFROG_VERSION_CODE (CI)
        /// 2. Env VERSION / ANDROID_VERSION_CODE (game-ci unity-builder)
        /// 3. Existing ProjectSettings values when already set
        /// 4. Defaults for a fresh project
        /// </summary>
        static void ApplyVersion()
        {
            var name = FirstNonEmptyEnv("TAPTHEFROG_VERSION_NAME", "VERSION");
            if (!string.IsNullOrWhiteSpace(name))
                PlayerSettings.bundleVersion = name.Trim();
            else if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion) ||
                     PlayerSettings.bundleVersion == "0.0.1" ||
                     PlayerSettings.bundleVersion == "0.1.0")
                PlayerSettings.bundleVersion = DefaultVersionName;

            var codeEnv = FirstNonEmptyEnv("TAPTHEFROG_VERSION_CODE", "ANDROID_VERSION_CODE");
            if (int.TryParse(codeEnv, out var code) && code > 0)
                PlayerSettings.Android.bundleVersionCode = code;
            else if (PlayerSettings.Android.bundleVersionCode < DefaultVersionCode)
                PlayerSettings.Android.bundleVersionCode = DefaultVersionCode;
        }

        static string FirstNonEmptyEnv(params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = Environment.GetEnvironmentVariable(key);
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            }

            return null;
        }

        public static bool Build(bool appBundle, bool release)
        {
            ConfigureAndroid();
            AndroidSdkSetup.ApplyExternalToolPaths();
            if (release)
                AndroidSigning.TryApplyReleaseSigning(required: true);

            Directory.CreateDirectory(OutputDir);
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

            var version = PlayerSettings.bundleVersion;
            var versionCode = PlayerSettings.Android.bundleVersionCode;
            var ext = appBundle ? "aab" : "apk";
            var path = Path.Combine(OutputDir, $"TapTheFrog_{version}.{ext}");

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
                if (release)
                    CollectPlayConsoleArtifacts(version, versionCode);
                return true;
            }

            Debug.LogError($"Android build failed: {report.summary.result}");
            return false;
        }

        /// <summary>
        /// Copies R8 mapping.txt + native symbols zip next to the AAB for Play Console / CI upload.
        /// </summary>
        static void CollectPlayConsoleArtifacts(string version, int versionCode)
        {
            Directory.CreateDirectory(OutputDir);

            var mappingSrc = FindNewestFile(
                Path.Combine("Library", "Bee", "Android", "Prj", "IL2CPP", "Gradle"),
                "mapping.txt");
            if (mappingSrc != null)
            {
                var mappingDest = Path.Combine(OutputDir, "mapping.txt");
                File.Copy(mappingSrc, mappingDest, true);
                Debug.Log("Play Console R8 mapping: " + mappingDest);
            }
            else
            {
                Debug.LogWarning("R8 mapping.txt not found — Play may warn about missing deobfuscation file.");
            }

            // Unity naming: <product>-<version>-v<code>-IL2CPP.symbols.zip (or similar) under output dir.
            var symbolCandidates = Directory.GetFiles(OutputDir, "*.symbols.zip");
            if (symbolCandidates.Length == 0)
                symbolCandidates = Directory.GetFiles(OutputDir, "*symbols*.zip");

            if (symbolCandidates.Length > 0)
            {
                string newest = null;
                var bestTime = DateTime.MinValue;
                foreach (var candidate in symbolCandidates)
                {
                    var time = File.GetLastWriteTimeUtc(candidate);
                    if (time >= bestTime)
                    {
                        bestTime = time;
                        newest = candidate;
                    }
                }

                var dest = Path.Combine(OutputDir, $"TapTheFrog_{version}-v{versionCode}-IL2CPP.symbols.zip");
                if (newest != null &&
                    !string.Equals(Path.GetFullPath(newest), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                    File.Copy(newest, dest, true);
                Debug.Log("Play Console native symbols: " + dest);
            }
            else
            {
                Debug.LogWarning(
                    "Native symbols zip not found in " + OutputDir +
                    ". Ensure EditorUserBuildSettings.androidCreateSymbols = Public.");
            }
        }

        static string FindNewestFile(string root, string fileName)
        {
            if (!Directory.Exists(root))
                return null;

            string best = null;
            DateTime bestTime = DateTime.MinValue;
            foreach (var path in Directory.GetFiles(root, fileName, SearchOption.AllDirectories))
            {
                var time = File.GetLastWriteTimeUtc(path);
                if (time >= bestTime)
                {
                    bestTime = time;
                    best = path;
                }
            }

            return best;
        }
    }
}
