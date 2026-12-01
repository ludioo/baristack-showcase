using System;
using System.IO;
using Baristack.Editor.Art;
using Baristack.Game.Boot;
using Baristack.Game.Content;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    /// <summary>
    /// Builds Boot.unity and Main.unity under Assets/_Project/Scenes.
    /// Menu: Baristack/Setup/Build Scenes
    /// Batchmode: -executeMethod Baristack.Editor.Setup.BuildScenes.Build
    /// </summary>
    public static class BuildScenes
    {
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string BootPath = ScenesDir + "/Boot.unity";
        private const string MainPath = ScenesDir + "/Main.unity";
        private const string PrefabDir = "Assets/_Project/Prefabs";
        private const string CupPrefabPath = PrefabDir + "/CupView.prefab";
        private const string LevelCatalogPath = "Assets/_Project/Content/Levels/LevelCatalog.asset";
        private const string DrinkCatalogPath = "Assets/_Project/Content/DrinkCatalog.asset";
        private const string ArtDir = "Assets/_Project/Art/Generated";

        [MenuItem("Baristack/Setup/Build Scenes")]
        public static void BuildFromMenu()
        {
            Build();
        }

        public static void Build()
        {
            Directory.CreateDirectory(ScenesDir.Replace('\\', '/'));
            Directory.CreateDirectory(PrefabDir.Replace('\\', '/'));
            EnsureCupPrefab();
            SpriteGenerator.ConfigureGameplayAtlas();
            BuildBoot();
            BuildMain();
            SetBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Baristack] Build Scenes: Boot + Main ready.");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        internal static void RefreshVersionLabels()
        {
            UpdateMainScene(scene =>
            {
                var version = UiText.Version(PlayerSettings.bundleVersion);
                var changed = false;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        if (label.name == "Version" && label.text != version)
                        {
                            label.text = version;
                            changed = true;
                        }
                    }
                }

                return changed;
            });
        }

        [MenuItem("Baristack/Setup/Separate Gameplay Background")]
        public static void SeparateGameplayBackground()
        {
            UpdateMainScene(scene =>
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    var gameplay = root.GetComponentInChildren<GameplayPanel>(true);
                    if (gameplay != null)
                    {
                        return ConfigureStaticBackground(gameplay.transform.Find("Background").GetComponent<Image>());
                    }
                }

                throw new InvalidOperationException("Gameplay panel is missing from Main.");
            });
        }

        private static void UpdateMainScene(Func<Scene, bool> update)
        {
            var scene = SceneManager.GetSceneByPath(MainPath);
            var closeAfterSave = !scene.isLoaded;
            if (closeAfterSave)
            {
                scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Additive);
            }

            try
            {
                if (scene.isDirty)
                {
                    throw new InvalidOperationException("Save Main before updating its setup.");
                }

                if (update(scene))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                    {
                        throw new IOException("Could not save Main.");
                    }
                }
            }
            finally
            {
                if (closeAfterSave)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        internal static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiStyle.Cream;
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            var bootGo = new GameObject("Bootstrap");
            var bootstrap = bootGo.AddComponent<Bootstrap>();
            var settings = new SerializedObject(bootstrap);
            ProgressionSetup.Set(settings, "_configDefaults", EconomySetup.EnsureDefaults());
            ProgressionSetup.Set(settings, "_adsConfig", AndroidAdsSetup.EnsureAdsConfig());
            AudioSetup.Bind(bootGo, settings);
            settings.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, BootPath);
        }

        public static void BuildMain()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiStyle.Cream;
            cam.orthographic = true;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();

            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRect = safeGo.AddComponent<RectTransform>();
            StretchFull(safeRect);
            safeGo.AddComponent<SafeAreaFitter>();

            var routerGo = new GameObject("ScreenRouter");
            routerGo.transform.SetParent(safeGo.transform, false);
            var routerRect = routerGo.AddComponent<RectTransform>();
            StretchFull(routerRect);
            var router = routerGo.AddComponent<ScreenRouter>();

            var menuGo = CreateMainMenu(safeGo.transform, router);
            var gameplayGo = CreateGameplay(safeGo.transform);
            var levelSelect = ProgressionSetup.CreateLevelSelect(safeGo.transform);
            var levelComplete = ProgressionSetup.CreateLevelComplete(safeGo.transform);
            var shop = AdsSetup.CreateShop(safeGo.transform);
            var demoAd = AdsSetup.CreateDemo(safeGo.transform);
            var menu = menuGo.GetComponent<MainMenuPanel>();
            var gameplay = gameplayGo.GetComponent<GameplayPanel>();

            var so = new SerializedObject(router);
            so.FindProperty("_mainMenu").objectReferenceValue = menu;
            so.FindProperty("_gameplay").objectReferenceValue = gameplay;
            so.FindProperty("_levelSelect").objectReferenceValue = levelSelect;
            so.FindProperty("_levelComplete").objectReferenceValue = levelComplete;
            ShellSetup.Bind(safeGo.transform, router, so);
            so.FindProperty("_toast").objectReferenceValue = ProgressionSetup.CreateToast(safeGo.transform);
            ProgressionSetup.Set(so, "_shop", shop);
            ProgressionSetup.Set(so, "_demoAd", demoAd);
            so.ApplyModifiedPropertiesWithoutUndo();

            gameplay.BindRouter(router);
            gameplayGo.SetActive(false);

            DevOverlaySetup.Create(safeGo.transform, router);
            foreach (var button in safeGo.GetComponentsInChildren<FeedbackButton>(true))
            {
                var feedback = new SerializedObject(button);
                ProgressionSetup.Set(feedback, "_router", router);
                feedback.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.SaveScene(scene, MainPath);
        }

        private static GameObject CreateMainMenu(Transform parent, ScreenRouter router)
        {
            var root = new GameObject("MainMenuPanel");
            root.transform.SetParent(parent, false);
            var rootRect = root.AddComponent<RectTransform>();
            StretchFull(rootRect);
            var panel = root.AddComponent<MainMenuPanel>();

            var background = ProgressionSetup.AddImage(ProgressionSetup.FullRect(root.transform, "Background"),
                UiStyle.Cream, false);
            background.sprite = LoadSprite("bg_gradient");
            var title = CreateText(root.transform, "Title", UiText.Title, 110,
                new Vector2(0.08f, 0.71f), new Vector2(0.92f, 0.82f), TextAnchor.MiddleCenter);
            title.color = UiStyle.Ink;

            CreateMenuCup(root.transform);
            var playButton = ProgressionSetup.Action(root.transform, "PlayButton", UiText.Play,
                new Vector2(0.5f, 0.330f), Vector2.zero, new Vector2(520f, 140f), UiStyle.Primary, Color.white);
            var playLabel = playButton.GetComponentInChildren<TMP_Text>();
            UiStyle.Icon(playButton, "play", 48f);
            var levelsButton = ProgressionSetup.Action(root.transform, "LevelsButton", UiText.Levels,
                new Vector2(0.5f, 0.256f), Vector2.zero, new Vector2(420f, 120f), UiStyle.Accent, UiStyle.Ink);
            UiStyle.Icon(levelsButton, "levels", 40f);

            var shopButton = ProgressionSetup.Action(root.transform, "ShopButton", UiText.Shop,
                new Vector2(0.5f, 0.164f), new Vector2(-126f, 0f), new Vector2(232f, 120f),
                UiStyle.Cream, UiStyle.Ink);
            var settingsButton = ProgressionSetup.Action(root.transform, "SettingsButton", UiText.Settings,
                new Vector2(0.5f, 0.164f), new Vector2(126f, 0f), new Vector2(232f, 120f),
                UiStyle.Cream, UiStyle.Ink);
            UiStyle.Icon(settingsButton, "settings", 35f);
            var coins = EconomySetup.CreateCounter(root.transform, "Balance", new Vector2(0.83f, 0.929f));

            var version = CreateText(root.transform, "Version", UiText.Version(PlayerSettings.bundleVersion), 36,
                new Vector2(0.1f, 0.043f), new Vector2(0.9f, 0.095f), TextAnchor.MiddleCenter);
            version.color = UiStyle.Ink;

            var panelSo = new SerializedObject(panel);
            panelSo.FindProperty("_playButton").objectReferenceValue = playButton;
            panelSo.FindProperty("_playLabel").objectReferenceValue = playLabel;
            panelSo.FindProperty("_levelsButton").objectReferenceValue = levelsButton;
            ProgressionSetup.Set(panelSo, "_shopButton", shopButton);
            ProgressionSetup.Set(panelSo, "_settingsButton", settingsButton);
            ProgressionSetup.Set(panelSo, "_coins", coins);
            panelSo.FindProperty("_router").objectReferenceValue = router;
            panelSo.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static void CreateMenuCup(Transform parent)
        {
            var cup = ProgressionSetup.Rect(parent, "CupIllustration");
            cup.anchorMin = cup.anchorMax = new Vector2(0.5f, 0.55f);
            cup.sizeDelta = new Vector2(245f, 356f);
            cup.localRotation = Quaternion.Euler(0f, 0f, -9f);
            AddCupArt(cup, "cup_body", Vector2.zero, Vector2.one, Color.white);
            AddCupArt(cup, "liquid_bottom", new Vector2(0.07f, 0.135f), new Vector2(0.93f, 0.31f), UiStyle.Wood);
            AddCupArt(cup, "liquid_mid", new Vector2(0.065f, 0.306f), new Vector2(0.935f, 0.48f), UiStyle.Accent);
            AddCupArt(cup, "liquid_mid", new Vector2(0.06f, 0.476f), new Vector2(0.94f, 0.65f), UiStyle.Latte);
            AddCupArt(cup, "cup_outline", Vector2.zero, Vector2.one, Color.white);
            AddCupArt(cup, "cup_highlight", Vector2.zero, Vector2.one, Color.white);
        }

        private static void AddCupArt(Transform parent, string sprite, Vector2 min, Vector2 max, Color tint)
        {
            var rect = ProgressionSetup.FullRect(parent, sprite);
            rect.anchorMin = min;
            rect.anchorMax = max;
            var image = ProgressionSetup.AddImage(rect, tint, false);
            image.sprite = LoadSprite(sprite);
        }

        private static GameObject CreateGameplay(Transform parent)
        {
            var root = new GameObject("GameplayPanel");
            root.transform.SetParent(parent, false);
            var rootRect = root.AddComponent<RectTransform>();
            StretchFull(rootRect);
            var panel = root.AddComponent<GameplayPanel>();

            var bg = new GameObject("Background");
            bg.transform.SetParent(root.transform, false);
            var bgRect = bg.AddComponent<RectTransform>();
            StretchFull(bgRect);
            var bgImage = bg.AddComponent<Image>();
            bgImage.sprite = LoadSprite("bg_gradient");
            bgImage.color = Color.white;
            ConfigureStaticBackground(bgImage);
            if (bgImage.sprite == null)
            {
                bgImage.color = new Color(1f, 0.957f, 0.89f);
            }

            var pause = ProgressionSetup.Action(root.transform, "PauseButton", UiText.Pause,
                new Vector2(0f, 1f), new Vector2(120f, -88f), new Vector2(172f, 120f),
                UiStyle.Latte, UiStyle.Ink);
            UiStyle.Icon(pause, "pause", 32f);
            var levelLabel = CreateText(root.transform, "LevelLabel", UiText.Level(1), 52,
                new Vector2(0.27f, 0.92f), new Vector2(0.64f, 0.99f), TextAnchor.MiddleLeft);
            var movesLabel = CreateText(root.transform, "MovesLabel", UiText.MovesAndPar(0, 3), 36,
                new Vector2(0.49f, 0.92f), new Vector2(0.94f, 0.98f), TextAnchor.MiddleRight);

            var boardArea = new GameObject("BoardArea");
            boardArea.transform.SetParent(root.transform, false);
            var boardAreaRect = boardArea.AddComponent<RectTransform>();
            boardAreaRect.anchorMin = new Vector2(0.04f, 0.28f);
            boardAreaRect.anchorMax = new Vector2(0.96f, 0.88f);
            boardAreaRect.offsetMin = Vector2.zero;
            boardAreaRect.offsetMax = Vector2.zero;

            var cupsRootGo = new GameObject("CupsRoot");
            cupsRootGo.transform.SetParent(boardArea.transform, false);
            var cupsRoot = cupsRootGo.AddComponent<RectTransform>();
            StretchFull(cupsRoot);

            var boardView = boardArea.AddComponent<BoardView>();
            var cupPrefab = AssetDatabase.LoadAssetAtPath<CupView>(CupPrefabPath);
            var boardSo = new SerializedObject(boardView);
            boardSo.FindProperty("_cupsRoot").objectReferenceValue = cupsRoot;
            boardSo.FindProperty("_cupPrefab").objectReferenceValue = cupPrefab;
            JuiceSetup.BindBoard(boardSo, boardArea.transform);
            boardSo.ApplyModifiedPropertiesWithoutUndo();

            var pourAnimator = root.AddComponent<PourAnimator>();
            var pourSo = new SerializedObject(pourAnimator);
            pourSo.FindProperty("_boardView").objectReferenceValue = boardView;
            pourSo.ApplyModifiedPropertiesWithoutUndo();

            var undoBtn = CreateButton(root.transform, "UndoButton", UiText.Undo,
                new Vector2(0.06f, 0.13f), new Vector2(0.225f, 0.13f),
                UiStyle.Accent);
            var restartBtn = CreateButton(root.transform, "RestartButton", UiText.Restart,
                new Vector2(0.236f, 0.13f), new Vector2(0.401f, 0.13f),
                UiStyle.Primary);
            var menuBtn = CreateButton(root.transform, "MenuButton", UiText.Menu,
                new Vector2(0.766f, 0.13f), new Vector2(0.937f, 0.13f),
                UiStyle.Wood);

            ((RectTransform)undoBtn.transform).sizeDelta = new Vector2(0f, 144f);
            ((RectTransform)restartBtn.transform).sizeDelta = new Vector2(0f, 144f);
            ((RectTransform)menuBtn.transform).sizeDelta = new Vector2(0f, 144f);

            var stuck = CreateBanner(root.transform, "StuckBanner", UiText.Stuck, UiStyle.Gold);
            stuck.SetActive(false);

            var restartDialog = CreateRestartDialog(root.transform, out var confirm, out var cancel);
            restartDialog.SetActive(false);

            var levelCatalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
            var drinkCatalog = AssetDatabase.LoadAssetAtPath<DrinkCatalog>(DrinkCatalogPath);

            var panelSo = new SerializedObject(panel);
            panelSo.FindProperty("_levelCatalog").objectReferenceValue = levelCatalog;
            panelSo.FindProperty("_drinkCatalog").objectReferenceValue = drinkCatalog;
            panelSo.FindProperty("_boardView").objectReferenceValue = boardView;
            panelSo.FindProperty("_pourAnimator").objectReferenceValue = pourAnimator;
            panelSo.FindProperty("_levelLabel").objectReferenceValue = levelLabel;
            panelSo.FindProperty("_movesLabel").objectReferenceValue = movesLabel;
            panelSo.FindProperty("_undoButton").objectReferenceValue = undoBtn;
            panelSo.FindProperty("_restartButton").objectReferenceValue = restartBtn;
            panelSo.FindProperty("_menuButton").objectReferenceValue = menuBtn;
            ProgressionSetup.Set(panelSo, "_pauseButton", pause);
            panelSo.FindProperty("_stuckBanner").objectReferenceValue = stuck;
            panelSo.FindProperty("_restartDialog").objectReferenceValue = restartDialog;
            panelSo.FindProperty("_restartConfirm").objectReferenceValue = confirm;
            panelSo.FindProperty("_restartCancel").objectReferenceValue = cancel;
            panelSo.FindProperty("_liquidBottom").objectReferenceValue = LoadSprite("liquid_bottom");
            panelSo.FindProperty("_liquidMid").objectReferenceValue = LoadSprite("liquid_mid");
            ProgressionSetup.Set(panelSo, "_tutorial", TutorialSetup.Create(root.transform));
            AdsSetup.BindExtraCup(panelSo, root.transform);
            EconomySetup.BindGameplay(panelSo, root.transform, boardArea.transform);
            restartDialog.transform.SetAsLastSibling();
            panelSo.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static bool ConfigureStaticBackground(Image background)
        {
            var changed = background.raycastTarget;
            background.raycastTarget = false;
            if (!background.TryGetComponent<Canvas>(out _))
            {
                background.gameObject.AddComponent<Canvas>();
                changed = true;
            }

            return changed;
        }

        private static void EnsureCupPrefab()
        {
            var root = new GameObject("CupView");
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(150f, 330f);

            var glow = CreateCupImage(root.transform, "SelectionGlow", LoadSprite("glow"), UiStyle.Gold, 0);
            glow.preserveAspect = false;
            glow.enabled = false;
            var body = CreateCupImage(root.transform, "Body", LoadSprite("cup_body"), new Color(1f, 1f, 1f, 0.35f), 1);
            var outline = CreateCupImage(root.transform, "Outline", LoadSprite("cup_outline"), Color.white, 2);
            var highlight = CreateCupImage(root.transform, "Highlight", LoadSprite("cup_highlight"), Color.white, 3);

            var layersRootGo = new GameObject("Layers");
            layersRootGo.transform.SetParent(root.transform, false);
            var layersRoot = layersRootGo.AddComponent<RectTransform>();
            layersRoot.anchorMin = new Vector2(0.5f, 0f);
            layersRoot.anchorMax = new Vector2(0.5f, 0f);
            layersRoot.pivot = new Vector2(0.5f, 0f);
            layersRoot.anchoredPosition = new Vector2(0f, CupView.LayersBottomInset);
            layersRoot.sizeDelta = new Vector2(CupView.LayerWidth, CupView.LayerHeight * 4f);

            var fills = new Image[4];
            var symbols = new Image[4];
            for (var i = 0; i < 4; i++)
            {
                var layerGo = new GameObject("Layer_" + i);
                layerGo.transform.SetParent(layersRoot, false);
                var layerRt = layerGo.AddComponent<RectTransform>();
                layerRt.anchorMin = new Vector2(0.5f, 0f);
                layerRt.anchorMax = new Vector2(0.5f, 0f);
                layerRt.pivot = new Vector2(0.5f, 0f);
                layerRt.anchoredPosition = new Vector2(0f, i * CupView.LayerHeight);
                layerRt.sizeDelta = new Vector2(CupView.LayerWidth, CupView.LayerHeight);
                var fill = layerGo.AddComponent<Image>();
                fill.raycastTarget = false;
                fill.enabled = false;
                fills[i] = fill;

                var symGo = new GameObject("Symbol");
                symGo.transform.SetParent(layerGo.transform, false);
                var symRt = symGo.AddComponent<RectTransform>();
                StretchFull(symRt);
                symRt.offsetMin = new Vector2(20f, 10f);
                symRt.offsetMax = new Vector2(-20f, -10f);
                var sym = symGo.AddComponent<Image>();
                sym.preserveAspect = true;
                sym.raycastTarget = false;
                sym.enabled = false;
                symbols[i] = sym;
            }

            // Invisible hit target covering the cup.
            var hit = root.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.01f);

            var view = root.AddComponent<CupView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = rootRt;
            so.FindProperty("_body").objectReferenceValue = body;
            so.FindProperty("_outline").objectReferenceValue = outline;
            so.FindProperty("_highlight").objectReferenceValue = highlight;
            so.FindProperty("_selectionGlow").objectReferenceValue = glow;
            so.FindProperty("_layersRoot").objectReferenceValue = layersRoot;
            var fillsProp = so.FindProperty("_layerFills");
            fillsProp.arraySize = 4;
            var symbolsProp = so.FindProperty("_layerSymbols");
            symbolsProp.arraySize = 4;
            for (var i = 0; i < 4; i++)
            {
                fillsProp.GetArrayElementAtIndex(i).objectReferenceValue = fills[i];
                symbolsProp.GetArrayElementAtIndex(i).objectReferenceValue = symbols[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, CupPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static Image CreateCupImage(Transform parent, string name, Sprite sprite, Color color, int sibling)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(sibling);
            var rt = go.AddComponent<RectTransform>();
            StretchFull(rt);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        internal static TextMeshProUGUI CreateText(Transform parent, string name, string value, int size,
            Vector2 anchorMin, Vector2 anchorMax, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            UiStyle.Text(text, value, size, align);
            return text;
        }

        internal static Button CreateButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = CreateButtonSurface(rt, color);
            var button = go.AddComponent<FeedbackButton>();
            button.targetGraphic = image;
            UiStyle.ButtonFeedback(button);
            var text = CreateText(image.transform, "Label", label, 36,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            text.color = UiStyle.LabelOn(color);
            return button;
        }

        internal static Image CreateButtonSurface(RectTransform hitArea, Color color)
        {
            ProgressionSetup.AddImage(hitArea, new Color(1f, 1f, 1f, 0.01f), true);
            var visual = ProgressionSetup.FullRect(hitArea, "Visuals");
            var image = ProgressionSetup.AddImage(visual, color, false);
            UiStyle.Skin(image);
            return image;
        }

        private static GameObject CreateBanner(Transform parent, string name, string message, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.1f, 0.2f);
            rt.anchorMax = new Vector2(0.9f, 0.26f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            UiStyle.Skin(image);
            var text = CreateText(go.transform, "Label", message, 36,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            text.color = UiStyle.LabelOn(color);
            return go;
        }

        private static GameObject CreateRestartDialog(Transform parent, out Button confirm, out Button cancel)
        {
            var go = new GameObject("RestartDialog");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            StretchFull(rt);
            var dim = go.AddComponent<Image>();
            dim.color = UiStyle.Dim;

            var card = new GameObject("Card");
            card.transform.SetParent(go.transform, false);
            var cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(860f, 420f);
            UiStyle.Card(cardRt, UiStyle.Cream);

            CreateText(card.transform, "Title", UiText.RestartQuestion, 52,
                new Vector2(0.08f, 0.55f), new Vector2(0.92f, 0.9f), TextAnchor.MiddleCenter);

            confirm = CreateButton(card.transform, "Confirm", UiText.Restart,
                new Vector2(0.08f, 0.12f), new Vector2(0.46f, 0.4f),
                UiStyle.Primary);
            cancel = CreateButton(card.transform, "Cancel", UiText.Cancel,
                new Vector2(0.54f, 0.12f), new Vector2(0.92f, 0.4f),
                UiStyle.Accent);
            return go;
        }

        internal static Sprite LoadSprite(string fileNameWithoutExt)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + fileNameWithoutExt + ".png");
        }

        internal static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootPath, true),
                new EditorBuildSettingsScene(MainPath, true)
            };
        }
    }
}
