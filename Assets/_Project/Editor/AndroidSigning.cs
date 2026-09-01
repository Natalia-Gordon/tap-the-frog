using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TapTheFrog.Editor
{
    /// <summary>
  /// Release signing for Google Play upload key.
  /// Set env vars before batch build, or place keystore at tools/tapthefrog-release.keystore
  /// and set TAPTHEFROG_KEYSTORE_PASS / TAPTHEFROG_KEY_PASS (same value is fine).
  /// </summary>
    public static class AndroidSigning
    {
        const string DefaultKeystoreRel = "tools/tapthefrog-release.keystore";
        const string DefaultAlias = "tapthefrog";

        public static bool TryApplyReleaseSigning()
        {
            var projectRoot = Directory.GetCurrentDirectory();
            var keystorePath = Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PATH");
            if (string.IsNullOrEmpty(keystorePath))
                keystorePath = Path.Combine(projectRoot, DefaultKeystoreRel);

            keystorePath = Path.GetFullPath(keystorePath);
            if (!File.Exists(keystorePath))
            {
                Debug.LogWarning(
                    "Android release keystore not found at " + keystorePath +
                    ". Build will use Unity debug keystore (OK for local APK; Google Play needs upload key).");
                PlayerSettings.Android.useCustomKeystore = false;
                return false;
            }

            var storePass = Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PASS");
            var keyPass = Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_PASS") ?? storePass;
            var alias = Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_ALIAS") ?? DefaultAlias;

            if (string.IsNullOrEmpty(storePass))
            {
                Debug.LogWarning("TAPTHEFROG_KEYSTORE_PASS not set — cannot use custom keystore.");
                PlayerSettings.Android.useCustomKeystore = false;
                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = keyPass ?? storePass;
            Debug.Log("Android release signing: " + keystorePath + " alias=" + alias);
            return true;
        }
    }
}
