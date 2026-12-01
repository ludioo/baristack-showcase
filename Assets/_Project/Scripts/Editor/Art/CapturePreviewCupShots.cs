using System.IO;
using Baristack.Game.Content;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Art
{
    /// <summary>
    /// Composites a preview cup (glass + 4 tinted liquid layers + drink symbols + shadow/glow) straight
    /// from the sprites <see cref="SpriteGenerator"/> wrote, and saves it at phone resolutions. Pure CPU
    /// bitmap compositing (<see cref="SdfCanvas.Blit"/>), so it works in <c>-nographics</c> batchmode
    /// without needing a scene or a camera render.
    /// </summary>
    public static class CapturePreviewCupShots
    {
        private const string OutDir = "artifacts/epic-8/12/shots";

        private static readonly Color[] FallbackPalette =
        {
            new Color(0.42f, 0.26f, 0.15f), new Color(0.50f, 0.70f, 0.28f),
            new Color(0.96f, 0.56f, 0.69f), new Color(0.61f, 0.48f, 0.84f)
        };

        private static readonly string[] FallbackSymbols = { "circle", "triangle", "heart", "diamond" };

        [MenuItem("Baristack/Art/Capture Preview Shots")]
        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            var catalog = AssetDatabase.LoadAssetAtPath<DrinkCatalog>(SpriteGenerator.DrinkCatalogPath);

            RenderAt(1080, 1920, catalog, Path.Combine(OutDir, "preview-cup-1080x1920.png"));
            RenderAt(720, 1600, catalog, Path.Combine(OutDir, "preview-cup-720x1600.png"));

            Debug.Log("[Baristack] CapturePreviewCupShots: wrote previews to " + OutDir);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static void RenderAt(int width, int height, DrinkCatalog catalog, string path)
        {
            var canvas = new SdfCanvas(width, height);
            var scale = width / 1080f; // reference width, docs/design-system.md §3

            canvas.Blit(Load("bg_gradient"), 0, 0, width, height, Color.white);

            var counterH = Mathf.RoundToInt(height * 0.16f);
            canvas.Blit(Load("counter"), 0, 0, width, counterH, Color.white);

            var cupW = Mathf.RoundToInt(150 * scale);
            var cupH = Mathf.RoundToInt(330 * scale);
            var cupX = (width - cupW) / 2;
            var cupY = counterH + Mathf.RoundToInt(24 * scale);

            var shadowW = Mathf.RoundToInt(cupW * 1.1f);
            var shadowH = Mathf.RoundToInt(shadowW * 0.4f);
            canvas.Blit(Load("shadow"), cupX + (cupW - shadowW) / 2, cupY - shadowH / 3, shadowW, shadowH,
                Color.white);

            var glowSize = Mathf.RoundToInt(cupW * 1.6f);
            canvas.Blit(Load("glow"), cupX + (cupW - glowSize) / 2, cupY + (cupH - glowSize) / 2, glowSize,
                glowSize, new Color(0.18f, 0.64f, 0.61f, 0.5f)); // brand/accent teal, soft selection glow

            canvas.Blit(Load("cup_body"), cupX, cupY, cupW, cupH, Color.white);
            DrawLiquidLayers(canvas, catalog, cupX, cupY, cupW, cupH);
            canvas.Blit(Load("cup_highlight"), cupX, cupY, cupW, cupH, Color.white);
            canvas.Blit(Load("cup_outline"), cupX, cupY, cupW, cupH, Color.white);

            canvas.SaveAsPng(path);
        }

        private static void DrawLiquidLayers(SdfCanvas canvas, DrinkCatalog catalog, int cupX, int cupY, int cupW,
            int cupH)
        {
            var marginX = Mathf.RoundToInt(cupW * 0.1f);
            var interiorW = cupW - marginX * 2;
            var interiorBottom = cupY + Mathf.RoundToInt(cupH * 0.05f);
            var interiorH = Mathf.RoundToInt(cupH * 0.9f);
            var layerH = interiorH / 4;

            var liquidBottom = Load("liquid_bottom");
            var liquidMid = Load("liquid_mid");

            for (var i = 0; i < 4; i++)
            {
                var drink = catalog != null && catalog.Drinks != null && catalog.Drinks.Length > i
                    ? catalog.Drinks[i]
                    : null;
                var tint = drink != null ? drink.color : FallbackPalette[i];
                var layerY = interiorBottom + layerH * i;

                canvas.Blit(i == 0 ? liquidBottom : liquidMid, cupX + marginX, layerY, interiorW, layerH, tint);

                var symbolTex = drink != null && drink.symbol != null
                    ? drink.symbol.texture
                    : Load("symbol_" + FallbackSymbols[i]);
                var symbolSize = Mathf.RoundToInt(layerH * 0.6f);
                canvas.Blit(symbolTex, cupX + marginX + (interiorW - symbolSize) / 2,
                    layerY + (layerH - symbolSize) / 2, symbolSize, symbolSize, new Color(1f, 1f, 1f, 0.7f));
            }
        }

        private static Texture2D Load(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(SpriteGenerator.OutDir + "/" + name + ".png");
    }
}
