using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace TapTheFrog.Editor
{
    /// <summary>
    /// Point Unity at SDK/JDK from install-android-sdk.ps1 or Unity Hub modules.
    /// Env: TAPTHEFROG_ANDROID_SDK, TAPTHEFROG_ANDROID_JDK, TAPTHEFROG_ANDROID_NDK
    /// </summary>
    public static class AndroidSdkSetup
    {
        public static void ApplyExternalToolPaths()
        {
            var sdk = FirstExisting(
                Environment.GetEnvironmentVariable("TAPTHEFROG_ANDROID_SDK"),
                Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"),
                Environment.GetEnvironmentVariable("ANDROID_HOME"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android", "Sdk"));

            var jdk = FirstExisting(
                Environment.GetEnvironmentVariable("TAPTHEFROG_ANDROID_JDK"),
                Environment.GetEnvironmentVariable("JAVA_HOME"),
                Path.Combine(Directory.GetCurrentDirectory(), "tools", "openjdk-17"),
                UnityBundledOpenJdk());

            var ndk = FirstExisting(
                Environment.GetEnvironmentVariable("TAPTHEFROG_ANDROID_NDK"),
                sdk != null ? Path.Combine(sdk, "ndk", "27.2.12479018") : null,
                sdk != null ? FindNewestNdkUnder(sdk) : null);

            if (!string.IsNullOrEmpty(jdk) && File.Exists(Path.Combine(jdk, "bin", "java.exe")))
            {
                AndroidExternalToolsSettings.jdkRootPath = jdk;
                Debug.Log("Android JDK: " + jdk);
            }
            else
            {
                Debug.LogWarning("Android JDK not found. Run scripts/install-android-sdk.ps1");
            }

            if (!string.IsNullOrEmpty(sdk) && Directory.Exists(sdk))
            {
                AndroidExternalToolsSettings.sdkRootPath = sdk;
                Debug.Log("Android SDK: " + sdk);
            }
            else
            {
                Debug.LogWarning("Android SDK not found. Run scripts/install-android-sdk.ps1");
            }

            if (!string.IsNullOrEmpty(ndk) && Directory.Exists(ndk))
            {
                AndroidExternalToolsSettings.ndkRootPath = ndk;
                Debug.Log("Android NDK: " + ndk);
            }
        }

        static string UnityBundledOpenJdk()
        {
            var editor = EditorApplication.applicationContentsPath;
            var bundled = Path.GetFullPath(Path.Combine(editor, "PlaybackEngines", "AndroidPlayer", "OpenJDK"));
            return Directory.Exists(bundled) ? bundled : null;
        }

        static string FindNewestNdkUnder(string sdkRoot)
        {
            var ndkRoot = Path.Combine(sdkRoot, "ndk");
            if (!Directory.Exists(ndkRoot))
                return null;
            string best = null;
            foreach (var dir in Directory.GetDirectories(ndkRoot))
            {
                if (best == null || string.Compare(dir, best, StringComparison.Ordinal) > 0)
                    best = dir;
            }

            return best;
        }

        static string FirstExisting(params string[] paths)
        {
            if (paths == null)
                return null;
            foreach (var p in paths)
            {
                if (string.IsNullOrWhiteSpace(p))
                    continue;
                var full = Path.GetFullPath(p);
                if (Directory.Exists(full) || File.Exists(full))
                    return full;
            }

            return null;
        }
    }
}
