using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Baristack.Editor.Setup
{
    /// <summary>
    /// Reproducible Player Settings for Baristack (CL0.1).
    /// Menu: Baristack/Setup/Apply Project Settings
    /// Batchmode: -executeMethod Baristack.Editor.Setup.ApplyProjectSettings.Apply
    /// </summary>
    public static class ApplyProjectSettings
    {
        private const string PackageName = "com.barkahmauludi.baristack";

        [MenuItem("Baristack/Setup/Apply Project Settings")]
        public static void ApplyFromMenu()
        {
            Apply();
        }

        public static void Apply()
        {
            PlayerSettings.companyName = "Barkah Mauludi";
            PlayerSettings.productName = "Baristack";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.WebGL, PackageName);

            // Unity 6.3: Android API 24 enum is obsolete; platform minimum is 25 (still OK for AdMob/Firebase).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;

            SetPortraitOnlyAndInputHandler();
            BuildScenes.RefreshVersionLabels();

            AssetDatabase.SaveAssets();
            Debug.Log(
                "[Baristack] Apply Project Settings: Baristack / " + PackageName +
                " / portrait / Input System / Android min25 target35 IL2CPP ARM64+ARMv7");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        /// <summary>
        /// Portrait-only + Input System via SerializedObject (reliable in batchmode).
        /// defaultScreenOrientation: 1 = Portrait. activeInputHandler: 1 = Input System Package.
        /// </summary>
        private static void SetPortraitOnlyAndInputHandler()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[Baristack] Could not load ProjectSettings.asset.");
                return;
            }

            var so = new SerializedObject(assets[0]);
            SetInt(so, "defaultScreenOrientation", 1);
            SetBool(so, "allowedAutorotateToPortrait", true);
            SetBool(so, "allowedAutorotateToPortraitUpsideDown", false);
            SetBool(so, "allowedAutorotateToLandscapeLeft", false);
            SetBool(so, "allowedAutorotateToLandscapeRight", false);
            SetInt(so, "activeInputHandler", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            var prop = so.FindProperty(name);
            if (prop != null)
            {
                prop.intValue = value;
            }
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            var prop = so.FindProperty(name);
            if (prop != null)
            {
                prop.boolValue = value;
            }
        }
    }
}
