using System;
using System.IO;
using System.Linq;
using Baristack.Services.Ads;
using GooglePlayServices;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace Baristack.Editor.Setup
{
    /// <summary>Rebuilds the demo configuration and checks Android scripts without creating a player.</summary>
    public static class AndroidAdsSetup
    {
        private const string AdsConfigPath = "Assets/_Project/Content/AdsConfig.asset";
        private const string GmaSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

        internal static AdsConfig EnsureAdsConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<AdsConfig>(AdsConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<AdsConfig>();
                AssetDatabase.CreateAsset(config, AdsConfigPath);
            }

            return config;
        }

        [MenuItem("Baristack/Setup/Configure Android Ads")]
        public static void Configure()
        {
            var ads = EnsureAdsConfig();
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(GmaSettingsPath);
            if (settings == null)
            {
                var type = TypeCache.GetTypesDerivedFrom<ScriptableObject>()
                    .Single(candidate => candidate.FullName == "GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                settings = ScriptableObject.CreateInstance(type);
                Directory.CreateDirectory(Path.GetDirectoryName(GmaSettingsPath));
                AssetDatabase.CreateAsset(settings, GmaSettingsPath);
            }

            var google = new SerializedObject(settings);
            google.FindProperty("adMobAndroidAppId").stringValue = ads.AndroidAppId;
            google.FindProperty("enableExternalDependencyManager").boolValue = true;
            google.ApplyModifiedPropertiesWithoutUndo();

            var main = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            main.FindProperty("useCustomMainGradleTemplate").boolValue = true;
            main.FindProperty("useCustomGradlePropertiesTemplate").boolValue = true;
            main.FindProperty("useCustomGradleSettingsTemplate").boolValue = true;
            main.ApplyModifiedPropertiesWithoutUndo();

            const string directory = "Assets/Plugins/Android";
            Directory.CreateDirectory(directory);
            var templates = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines/AndroidPlayer/Tools/GradleTemplates");
            CopyTemplate("mainTemplate.gradle");
            CopyTemplate("gradleTemplate.properties");
            CopyTemplate("settingsTemplate.gradle");
            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();

            void CopyTemplate(string filename)
            {
                var output = Path.Combine(directory, filename);
                if (!File.Exists(output))
                {
                    File.Copy(Path.Combine(templates, filename), output);
                }
            }
        }

        [MenuItem("Baristack/Setup/Resolve Android Ads Dependencies")]
        public static void Resolve()
        {
            Configure();
            EditorApplication.ExecuteMenuItem("Assets/External Dependency Manager/Change To Unity's EDM");
            if (!PlayServicesResolver.ResolveSync(forceResolution: true))
            {
                throw new InvalidOperationException("Unity EDM could not resolve Android dependencies.");
            }

            Debug.Log("[Baristack] Unity EDM resolved Android dependencies.");
        }

        public static void VerifyAndroidSetup()
        {
            Resolve();
            BuildScenes.BuildBoot();
            AssetDatabase.SaveAssets();
            CompileAndroidScripts();
        }

        public static void CompileAndroidScripts()
        {
            const string output = "artifacts/epic-20/android-player-scripts";
            Directory.CreateDirectory(output);
            var settings = new ScriptCompilationSettings
            {
                group = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = ScriptCompilationOptions.DevelopmentBuild,
            };
            var result = PlayerBuildInterface.CompilePlayerScripts(settings, output);
            if (!result.assemblies.Any(path => Path.GetFileName(path) == "Baristack.Services.dll"))
            {
                throw new InvalidOperationException("Android player script output is missing Baristack.Services.");
            }

            Debug.Log("[Baristack] Android script compilation included Baristack.Services.");
        }
    }
}
