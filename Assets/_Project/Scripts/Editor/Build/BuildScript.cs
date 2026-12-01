using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Baristack.Editor.Build
{
    /// <summary>Batchmode + menu entry points for WebGL and Android player builds.</summary>
    public static class BuildScript
    {
        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Boot.unity",
            "Assets/_Project/Scenes/Main.unity"
        };

        [MenuItem("Baristack/Build/WebGL")]
        public static void BuildWebGLMenu() => BuildWebGL();

        [MenuItem("Baristack/Build/Android Dev")]
        public static void BuildAndroidDevMenu() => BuildAndroidDev();

        [MenuItem("Baristack/Build/Android Release")]
        public static void BuildAndroidMenu() => BuildAndroid();

        public static void BuildWebGL()
        {
            ApplyWebGlPlayerSettings();
            var outDir = Path.Combine("Builds", "WebGL");
            Directory.CreateDirectory(outDir);
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.DetailedBuildReport
            };
            var report = BuildWebGlPlayer(options);
            FailIfBad(report, "WebGL");
            ExitBatch(0);
        }

        public static void BuildAndroid()
        {
            var keystore = Environment.GetEnvironmentVariable("BARISTACK_KEYSTORE_PATH");
            var password = Environment.GetEnvironmentVariable("BARISTACK_KEYSTORE_PASS");
            var alias = Environment.GetEnvironmentVariable("BARISTACK_KEYALIAS_NAME");
            var aliasPassword = Environment.GetEnvironmentVariable("BARISTACK_KEYALIAS_PASS");
            if (string.IsNullOrWhiteSpace(keystore) || !File.Exists(keystore) ||
                string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(alias) ||
                string.IsNullOrEmpty(aliasPassword))
            {
                throw new BuildFailedException(
                    "Android release requires all BARISTACK_KEYSTORE_* and BARISTACK_KEYALIAS_* inputs and an existing keystore. See docs/env-setup.md §10.");
            }

            ConfigureAndroidCommon(development: false);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            var version = PlayerSettings.bundleVersion;
            var apk = Path.Combine("Builds", "Android", $"baristack-{version}.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var useCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            var previousKeystore = PlayerSettings.Android.keystoreName;
            var previousAlias = PlayerSettings.Android.keyaliasName;
            var previousPassword = PlayerSettings.Android.keystorePass;
            var previousAliasPassword = PlayerSettings.Android.keyaliasPass;
            var previousStripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android);
            var previousMinify = PlayerSettings.Android.minifyRelease;
            var previousIl2CppArgs = PlayerSettings.GetAdditionalIl2CppArgs();

            BuildReport report;
            try
            {
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
                PlayerSettings.Android.minifyRelease = true;
                PlayerSettings.SetAdditionalIl2CppArgs((previousIl2CppArgs + " --compiler-flags=-Oz").Trim());
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = password;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = aliasPassword;
                report = BuildAndroidPlayer(options);
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = useCustomKeystore;
                PlayerSettings.Android.keystoreName = previousKeystore;
                PlayerSettings.Android.keystorePass = previousPassword;
                PlayerSettings.Android.keyaliasName = previousAlias;
                PlayerSettings.Android.keyaliasPass = previousAliasPassword;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, previousStripping);
                PlayerSettings.Android.minifyRelease = previousMinify;
                PlayerSettings.SetAdditionalIl2CppArgs(previousIl2CppArgs);
            }

            FailIfBad(report, "Android");
            ExitBatch(0);
        }

        public static void BuildAndroidDev()
        {
            ConfigureAndroidCommon(development: true);
            var apk = Path.Combine("Builds", "Android", "baristack-dev.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.ConnectWithProfiler
            };
            var report = BuildAndroidPlayer(options);
            FailIfBad(report, "AndroidDev");
            ExitBatch(0);
        }

        private static BuildReport BuildAndroidPlayer(BuildPlayerOptions options)
        {
            var target = options.target;
            var automaticGraphics = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            var previousGraphics = PlayerSettings.GetGraphicsAPIs(target);
            try
            {
                // BlueStacks Pie64 can exit during Vulkan startup.
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLES3 });
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(target, previousGraphics);
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, automaticGraphics);
            }
        }

        private static BuildReport BuildWebGlPlayer(BuildPlayerOptions options)
        {
            var paths = new[]
            {
                "Assets/google-services.json",
                "Assets/google-services.json.meta",
                "Assets/StreamingAssets/google-services-desktop.json",
                "Assets/StreamingAssets/google-services-desktop.json.meta",
            };
            var holding = Path.Combine("artifacts", "Baristack-WebGL-Firebase-" + Guid.NewGuid().ToString("N"));
            var moved = new List<(string Original, string Staged)>();
            try
            {
                foreach (var path in paths.Where(File.Exists))
                {
                    Directory.CreateDirectory(holding);
                    var staged = Path.Combine(holding, Path.GetFileName(path));
                    File.Move(path, staged);
                    moved.Add((path, staged));
                }

                if (moved.Count > 0)
                {
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }

                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result == BuildResult.Succeeded)
                {
                    CheckWebGlReport(report, options.locationPathName);
                }

                return report;
            }
            finally
            {
                foreach (var entry in Enumerable.Reverse(moved))
                {
                    File.Move(entry.Staged, entry.Original);
                }

                if (moved.Count > 0)
                {
                    Directory.Delete(holding);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
            }
        }

        private static void CheckWebGlReport(BuildReport report, string output)
        {
            var packedAssets = report.packedAssets.SelectMany(asset => asset.contents);
            var packedConfig = packedAssets.Any(asset => ContainsVendorConfig(asset.sourceAssetPath));
            var outputFiles = report.GetFiles();
            if (packedConfig || outputFiles.Any(file => ContainsVendorConfig(file.path)) ||
                Directory.EnumerateFiles(output, "google-services*.json", SearchOption.AllDirectories).Any())
            {
                throw new InvalidOperationException("Firebase configuration was included in WebGL.");
            }

            Debug.Log($"[Baristack] WebGL report inspected {outputFiles.Length} output files. No Firebase configuration.");
            foreach (var group in packedAssets.Where(asset => !string.IsNullOrEmpty(asset.sourceAssetPath))
                         .GroupBy(asset => asset.sourceAssetPath)
                         .Select(assets => (Path: assets.Key, Bytes: assets.Sum(asset => (long)asset.packedSize)))
                         .OrderByDescending(asset => asset.Bytes).Take(12))
            {
                Debug.Log($"[Baristack] WebGL packed asset {group.Bytes} bytes: {group.Path}");
            }
        }

        private static bool ContainsVendorConfig(string path)
            => path?.IndexOf("google-services", StringComparison.OrdinalIgnoreCase) >= 0;

        private static void ApplyWebGlPlayerSettings()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            EditorUserBuildSettings.SetPlatformSettings(NamedBuildTarget.WebGL.TargetName, "CodeOptimization", "disksizelto");
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:BaristackPortrait";
        }

        private static void ConfigureAndroidCommon(bool development)
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = development;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        }

        private static void FailIfBad(BuildReport report, string label)
        {
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Baristack] {label} build OK size={report.summary.totalSize}");
                return;
            }

            Debug.LogError($"[Baristack] {label} build failed: {report.summary.result}");
            foreach (var step in report.steps.SelectMany(s => s.messages)
                         .Where(m => m.type == LogType.Error || m.type == LogType.Exception))
            {
                Debug.LogError(step.content);
            }

            ExitBatch(1);
        }

        private static void ExitBatch(int code)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
            else if (code != 0)
            {
                throw new Exception($"Build failed with code {code}");
            }
        }
    }
}
