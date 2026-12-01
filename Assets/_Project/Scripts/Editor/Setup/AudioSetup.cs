using System.IO;
using Baristack.Services.Audio;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Setup
{
    internal static class AudioSetup
    {
        private const string AudioDirectory = "Assets/_Project/Audio/";
        private const string LibraryPath = AudioDirectory + "SoundEffects.asset";

        internal static void Bind(GameObject owner, SerializedObject bootstrap)
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SfxLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            var clips = new SerializedObject(library);
            SetClip(clips, "_tap", "Sfx/tap");
            SetClip(clips, "_pour", "Sfx/pour");
            SetClip(clips, "_invalid", "Sfx/invalid");
            SetClip(clips, "_cupComplete", "Sfx/cup-complete");
            SetClip(clips, "_win", "Jingles/win");
            SetClip(clips, "_star", "Jingles/star");
            SetClip(clips, "_coin", "Sfx/coin");
            SetClip(clips, "_button", "Sfx/button");
            SetClip(clips, "_panelOpen", "Sfx/panel-open");
            clips.ApplyModifiedPropertiesWithoutUndo();
            ProgressionSetup.Set(bootstrap, "_sfxLibrary", library);

            var voices = bootstrap.FindProperty("_voices");
            voices.arraySize = 8;
            for (var i = 0; i < voices.arraySize; i++)
            {
                var voice = owner.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.volume = 0.7f;
                voices.GetArrayElementAtIndex(i).objectReferenceValue = voice;
            }
        }

        private static void SetClip(SerializedObject library, string property, string relativePath)
        {
            var path = AudioDirectory + relativePath + ".ogg";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                throw new FileNotFoundException("Missing imported sound for " + property, path);
            }

            ProgressionSetup.Set(library, property, clip);
        }
    }
}
