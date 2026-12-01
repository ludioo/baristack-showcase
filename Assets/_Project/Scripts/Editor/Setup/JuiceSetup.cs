using Baristack.Game.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class JuiceSetup
    {
        internal static void BindBoard(SerializedObject board, Transform parent)
        {
            ProgressionSetup.Set(board, "_cupSparkle", MakeBurst(parent, "CupSparkle", "spark", "star",
                UiStyle.Gold, UiStyle.Primary, UiStyle.Accent));
            ProgressionSetup.Set(board, "_winStars", MakeBurst(parent, "WinConfettiStars", "star", null,
                UiStyle.Gold, UiStyle.Primary, UiStyle.Accent));
            ProgressionSetup.Set(board, "_winCircles", MakeBurst(parent, "WinConfettiCircles", "circle", null,
                UiStyle.Accent, UiStyle.Gold, UiStyle.Primary));
        }

        internal static void BindReward(SerializedObject result, Transform card, Transform counter)
        {
            var flight = ProgressionSetup.FullRect(card, "CoinFlight");
            var coins = result.FindProperty("_rewardCoins");
            coins.arraySize = 6;
            for (var i = 0; i < coins.arraySize; i++)
            {
                var rect = ProgressionSetup.Rect(flight, "Coin" + (i + 1));
                ProgressionSetup.Place(rect, Vector2.one * 0.5f, Vector2.zero, new Vector2(38f, 38f));
                var image = ProgressionSetup.AddImage(rect, Color.white, false);
                image.sprite = BuildScenes.LoadSprite("coin");
                image.preserveAspect = true;
                rect.gameObject.SetActive(false);
                coins.GetArrayElementAtIndex(i).objectReferenceValue = rect;
            }

            ProgressionSetup.Set(result, "_coinLanding", counter.Find("Coin"));
        }

        private static ParticleBurst MakeBurst(Transform parent, string name, string texture, string secondaryTexture,
            params Color[] palette)
        {
            var rect = ProgressionSetup.FullRect(parent, name);
            var system = rect.gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.maxParticles = ParticleBurst.Capacity;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            system.GetComponent<ParticleSystemRenderer>().enabled = false;

            var burst = rect.gameObject.AddComponent<ParticleBurst>();
            var settings = new SerializedObject(burst);
            ProgressionSetup.Set(settings, "_system", system);
            ProgressionSetup.Set(settings, "_area", rect);
            var asset = LoadParticleTexture(texture);
            var secondary = secondaryTexture != null ? LoadParticleTexture(secondaryTexture) : null;

            var quads = settings.FindProperty("_quads");
            quads.arraySize = ParticleBurst.Capacity;
            for (var i = 0; i < quads.arraySize; i++)
            {
                var particleRect = ProgressionSetup.Rect(rect, "Particle" + (i + 1));
                ProgressionSetup.Place(particleRect, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
                var quad = particleRect.gameObject.AddComponent<RawImage>();
                quad.texture = secondary != null && i % 3 != 0 ? secondary : asset;
                quad.raycastTarget = false;
                quad.enabled = false;
                quads.GetArrayElementAtIndex(i).objectReferenceValue = quad;
            }

            var colors = settings.FindProperty("_palette");
            colors.arraySize = palette.Length;
            for (var i = 0; i < colors.arraySize; i++)
            {
                colors.GetArrayElementAtIndex(i).colorValue = palette[i];
            }

            settings.ApplyModifiedPropertiesWithoutUndo();
            rect.gameObject.SetActive(false);
            return burst;
        }

        private static Texture2D LoadParticleTexture(string name)
        {
            var path = $"Assets/_Project/Art/Particles/{name}.png";
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path) ??
                throw new System.IO.FileNotFoundException("Import the Kenney particle texture before building scenes.", path);
        }
    }
}
