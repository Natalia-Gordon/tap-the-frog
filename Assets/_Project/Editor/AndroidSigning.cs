using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TapTheFrog.Editor
{
    /// <summary>
    /// Release signing for Google Play upload key.
    /// Sources (first match wins):
    /// 1. GameCI command-line args: -androidKeystoreName, -androidKeystorePass, etc.
    /// 2. Env vars TAPTHEFROG_* + keystore at tools/tapthefrog-release.keystore
    /// </summary>
    public static class AndroidSigning
    {
        const string DefaultKeystoreRel = "tools/tapthefrog-release.keystore";
        const string DefaultAlias = "tapthefrog";

        static readonly string[] SecretArgNames =
        {
            "androidKeystorePass", "androidKeyaliasName", "androidKeyaliasPass"
        };

        public static bool TryApplyReleaseSigning(bool required = false)
        {
            if (TryApplyFromCommandLineArgs())
                return true;

            if (TryApplyFromEnvAndLocalKeystore())
                return true;

            PlayerSettings.Android.useCustomKeystore = false;

            var message =
                "Android release keystore not configured. Google Play rejects debug-signed AABs. " +
                "Set TAPTHEFROG_KEYSTORE_PASS locally, or GameCI secrets TAPTHEFROG_KEYSTORE_BASE64 + TAPTHEFROG_KEYSTORE_PASS.";

            if (required)
                throw new InvalidOperationException(message);

            Debug.LogWarning(message);
            return false;
        }

        static bool TryApplyFromCommandLineArgs()
        {
            var args = ParseAndroidKeystoreArguments();
            if (!args.TryGetValue("androidKeystoreName", out var keystoreName) ||
                string.IsNullOrWhiteSpace(keystoreName))
                return false;

            if (!args.TryGetValue("androidKeystorePass", out var storePass) ||
                string.IsNullOrWhiteSpace(storePass))
            {
                Debug.LogWarning("GameCI androidKeystoreName set but androidKeystorePass missing.");
                return false;
            }

            var projectRoot = Directory.GetCurrentDirectory();
            var keystorePath = Path.IsPathRooted(keystoreName)
                ? keystoreName
                : Path.GetFullPath(Path.Combine(projectRoot, keystoreName));

            if (!File.Exists(keystorePath))
            {
                Debug.LogWarning("GameCI keystore not found at " + keystorePath);
                return false;
            }

            args.TryGetValue("androidKeyaliasName", out var alias);
            args.TryGetValue("androidKeyaliasPass", out var keyPass);

            ApplySigning(keystorePath, storePass, alias, keyPass);
            Debug.Log("Android release signing (GameCI args): " + keystorePath);
            return true;
        }

        static bool TryApplyFromEnvAndLocalKeystore()
        {
            var projectRoot = Directory.GetCurrentDirectory();
            var keystorePath = Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PATH");
            if (string.IsNullOrEmpty(keystorePath))
                keystorePath = Path.Combine(projectRoot, DefaultKeystoreRel);

            keystorePath = Path.GetFullPath(keystorePath);
            if (!File.Exists(keystorePath))
                return false;

            var storePass = Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PASS");
            if (string.IsNullOrEmpty(storePass))
                return false;

            var keyPass = Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_PASS") ?? storePass;
            var alias = Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_ALIAS") ?? DefaultAlias;

            ApplySigning(keystorePath, storePass, alias, keyPass);
            Debug.Log("Android release signing (local/env): " + keystorePath + " alias=" + alias);
            return true;
        }

        static void ApplySigning(string keystorePath, string storePass, string alias, string keyPass)
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = string.IsNullOrWhiteSpace(alias) ? DefaultAlias : alias;
            PlayerSettings.Android.keyaliasPass = string.IsNullOrWhiteSpace(keyPass) ? storePass : keyPass;
        }

        static Dictionary<string, string> ParseAndroidKeystoreArguments()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "androidKeystoreName", "androidKeystorePass", "androidKeyaliasName", "androidKeyaliasPass"
            };
            var cliArgs = Environment.GetCommandLineArgs();

            for (var i = 0; i < cliArgs.Length; i++)
            {
                var token = cliArgs[i];
                if (!token.StartsWith("-", StringComparison.Ordinal))
                    continue;

                var flag = token.TrimStart('-');
                if (!wanted.Contains(flag))
                    continue;

                var hasValue = i + 1 < cliArgs.Length && !cliArgs[i + 1].StartsWith("-", StringComparison.Ordinal);
                var value = hasValue ? cliArgs[++i] : string.Empty;

                if (Array.IndexOf(SecretArgNames, flag) >= 0)
                    Debug.Log("Found GameCI signing flag \"" + flag + "\" (hidden).");
                else
                    Debug.Log("Found GameCI signing flag \"" + flag + "\" = \"" + value + "\".");

                result[flag] = value;
            }

            return result;
        }
    }
}
