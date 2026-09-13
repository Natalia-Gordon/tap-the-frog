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
    /// 2. Env: ANDROID_KEYSTORE_* (GameCI) / TAPTHEFROG_* + keystore path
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

            // Prefer explicit CLI pass; fall back to GameCI/env store pass.
            var storePass = FirstNonEmpty(
                GetArg(args, "androidKeystorePass"),
                Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS"),
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PASS"));
            if (string.IsNullOrWhiteSpace(storePass))
            {
                Debug.LogWarning("GameCI androidKeystoreName set but store password missing.");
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

            var alias = FirstNonEmpty(
                GetArg(args, "androidKeyaliasName"),
                Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME"),
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_ALIAS"),
                DefaultAlias);

            // Empty TAPTHEFROG_KEY_PASS is common in CI — always fall back to store password.
            var keyPass = FirstNonEmpty(
                GetArg(args, "androidKeyaliasPass"),
                Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS"),
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_PASS"),
                storePass);

            ApplySigning(keystorePath, storePass, alias, keyPass);
            Debug.Log(
                "Android release signing (GameCI args): " + keystorePath +
                " alias=" + alias +
                " bytes=" + new FileInfo(keystorePath).Length);
            return true;
        }

        static bool TryApplyFromEnvAndLocalKeystore()
        {
            var projectRoot = Directory.GetCurrentDirectory();
            var keystorePath = FirstNonEmpty(
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PATH"),
                Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_NAME"));
            if (string.IsNullOrEmpty(keystorePath))
                keystorePath = Path.Combine(projectRoot, DefaultKeystoreRel);
            else if (!Path.IsPathRooted(keystorePath))
                keystorePath = Path.GetFullPath(Path.Combine(projectRoot, keystorePath));

            keystorePath = Path.GetFullPath(keystorePath);
            if (!File.Exists(keystorePath))
                return false;

            var storePass = FirstNonEmpty(
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEYSTORE_PASS"),
                Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS"));
            if (string.IsNullOrEmpty(storePass))
                return false;

            var keyPass = FirstNonEmpty(
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_PASS"),
                Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS"),
                storePass);
            var alias = FirstNonEmpty(
                Environment.GetEnvironmentVariable("TAPTHEFROG_KEY_ALIAS"),
                Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME"),
                DefaultAlias);

            ApplySigning(keystorePath, storePass, alias, keyPass);
            Debug.Log(
                "Android release signing (local/env): " + keystorePath +
                " alias=" + alias +
                " bytes=" + new FileInfo(keystorePath).Length);
            return true;
        }

        static void ApplySigning(string keystorePath, string storePass, string alias, string keyPass)
        {
            if (string.IsNullOrWhiteSpace(storePass))
                throw new InvalidOperationException("Android keystore password is empty.");
            if (string.IsNullOrWhiteSpace(keyPass))
                keyPass = storePass;
            if (string.IsNullOrWhiteSpace(alias))
                alias = DefaultAlias;

            var info = new FileInfo(keystorePath);
            if (!info.Exists || info.Length < 64)
                throw new InvalidOperationException(
                    "Android keystore missing or too small at " + keystorePath +
                    " (check TAPTHEFROG_KEYSTORE_BASE64).");

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = keyPass;
        }

        static string GetArg(Dictionary<string, string> args, string key) =>
            args.TryGetValue(key, out var value) ? value : null;

        static string FirstNonEmpty(params string[] values)
        {
            if (values == null)
                return null;
            foreach (var v in values)
            {
                if (!string.IsNullOrWhiteSpace(v) &&
                    !string.Equals(v, "null", StringComparison.OrdinalIgnoreCase))
                    return v;
            }

            return null;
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
