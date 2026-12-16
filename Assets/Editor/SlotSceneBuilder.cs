using System;
using System.Collections.Generic;
using System.IO;
using RetroJackpotSlots.Audio;
using RetroJackpotSlots.Core;
using RetroJackpotSlots.Data;
using RetroJackpotSlots.Reels;
using RetroJackpotSlots.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RetroJackpotSlots.Editor
{
    public static class SlotSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainScene.unity";
        private const string PaytableAssetPath = "Assets/ScriptableObjects/DefaultPaytable.asset";
        private const string WebGLOutputDir = "Build/WebGL";

        [MenuItem("Tools/RetroJackpot/1. Setup Project & Scene")]
        public static void SetupProjectAndScene()
        {
            ConfigureTextures();
            PaytableConfig paytable = CreateOrLoadPaytable();
            AnimatorController cabinetAnim = CreateCabinetAnimation();

            GameObject symbolPrefab = BuildReelSymbolPrefab();
            GameObject reelPrefab = BuildReelColumnPrefab(symbolPrefab);
            BuildScene(paytable, reelPrefab, cabinetAnim);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotSceneBuilder] Project setup and MainScene generation complete.");
        }

        [MenuItem("Tools/RetroJackpot/2. Build WebGL")]
        public static void BuildWebGL()
        {
            SetupProjectAndScene();

            Directory.CreateDirectory(WebGLOutputDir);
            PlayerSettings.companyName = "LXFFY";
            PlayerSettings.productName = "Retro Jackpot Slots";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WebGLOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception($"WebGL build failed: {report.summary.result}");

            Debug.Log($"[SlotSceneBuilder] WebGL build succeeded ({report.summary.totalSize} bytes) -> {WebGLOutputDir}");
        }

        public static void BuildWebGLFromCli()
        {
            BuildWebGL();
        }

        private static void ConfigureTextures()
        {
            string[] singleSprites =
            {
                "Assets/UI/Background/bg_gradient.png",
                "Assets/UI/Cabinet/slot-machine1.png",
                "Assets/UI/Cabinet/slot-machine2.png",
                "Assets/UI/Cabinet/slot-machine3.png",
                "Assets/UI/Cabinet/slot-machine4.png",
                "Assets/UI/Cabinet/slot-machine5.png",
                "Assets/UI/Cabinet/slot_machine_Middle_box.png",
                "Assets/UI/Popups/popup.png",
                "Assets/UI/Symbols/slot-symbol1.png",
                "Assets/UI/Symbols/slot-symbol2.png",
                "Assets/UI/Symbols/slot-symbol3.png",
                "Assets/UI/Symbols/slot-symbol4.png"
            };

            foreach (string path in singleSprites)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = path.Contains("Symbols") || path.Contains("slot-machine")
                    ? FilterMode.Point
                    : FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            SliceVerticalQuadSheet("Assets/UI/Buttons/slot_machine_buttons-02.png", "close_btn");
            SliceVerticalQuadSheet("Assets/UI/Buttons/slot_machine_buttons-03.png", "arrow_right");
            SliceVerticalQuadSheet("Assets/UI/Buttons/slot_machine_buttons-04.png", "arrow_left");
            SliceYesNoSheet("Assets/UI/Buttons/Yes_No_Btn.png");
        }

        private static void SliceVerticalQuadSheet(string path, string prefix)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;

            string[] stateNames = { "normal", "hover", "pressed", "disabled" };
            var metas = new SpriteMetaData[4];
            for (int i = 0; i < 4; i++)
            {
                // Texture space y=0 is bottom; index 0 is top cell in the 256x1024 sheet.
                float y = (3 - i) * 256f;
                metas[i] = new SpriteMetaData
                {
                    name = $"{prefix}_{stateNames[i]}",
                    rect = new Rect(0f, y, 256f, 256f),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }

            importer.spritesheet = metas;
            importer.SaveAndReimport();
        }

        private static void SliceYesNoSheet(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;

            // Measured pixel bounds on 990x690 Yes_No_Btn.png (converted from top-down to bottom-up y).
            const int sheetHeight = 690;
            int[] topRows = { 80, 271, 462 };
            string[] states = { "normal", "hover", "pressed" };
            var metas = new List<SpriteMetaData>(6);

            for (int i = 0; i < 3; i++)
            {
                float y = sheetHeight - topRows[i] - 148f;
                metas.Add(new SpriteMetaData
                {
                    name = $"yes_{states[i]}",
                    rect = new Rect(66f, y, 378f, 148f),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
                metas.Add(new SpriteMetaData
                {
                    name = $"no_{states[i]}",
                    rect = new Rect(544f, y, 378f, 148f),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            }

            importer.spritesheet = metas.ToArray();
            importer.SaveAndReimport();
        }

        private static PaytableConfig CreateOrLoadPaytable()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PaytableAssetPath));
            var config = AssetDatabase.LoadAssetAtPath<PaytableConfig>(PaytableAssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<PaytableConfig>();
                AssetDatabase.CreateAsset(config, PaytableAssetPath);
            }

            Sprite sSeven = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol1.png");
            Sprite sCherry = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol2.png");
            Sprite sBell = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol3.png");
            Sprite sBar = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Symbols/slot-symbol4.png");

            config.SetSymbols(new List<SymbolConfig>
            {
                new SymbolConfig(SymbolId.Cherry, "Cherries", sCherry, weight: 52, multiplier: 4),
                new SymbolConfig(SymbolId.Bell, "Golden Bell", sBell, weight: 24, multiplier: 10),
                new SymbolConfig(SymbolId.Bar, "Triple BAR", sBar, weight: 14, multiplier: 20),
                new SymbolConfig(SymbolId.Seven, "Lucky 7", sSeven, weight: 10, multiplier: 50)
            });

            EditorUtility.SetDirty(config);
            return config;
        }

        private static AnimatorController CreateCabinetAnimation()
        {
            const string ctrlPath = "Assets/Animations/CabinetAnimator.controller";
            const string clipPath = "Assets/Animations/CabinetPulse.anim";

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "CabinetPulse" };
                var curveX = AnimationCurve.EaseInOut(0f, 1f, 1.5f, 1.008f);
                curveX.AddKey(3f, 1f);
                var curveY = AnimationCurve.EaseInOut(0f, 1f, 1.5f, 1.008f);
                curveY.AddKey(3f, 1f);
                clip.SetCurve(string.Empty, typeof(Transform), "m_LocalScale.x", curveX);
                clip.SetCurve(string.Empty, typeof(Transform), "m_LocalScale.y", curveY);

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                var rootState = controller.layers[0].stateMachine.AddState("IdlePulse");
                rootState.motion = clip;
                controller.layers[0].stateMachine.defaultState = rootState;
            }

            return controller;
        }

        private static GameObject BuildReelSymbolPrefab()
        {
            const string prefabPath = "Assets/Prefabs/ReelSymbol.prefab";
            var go = new GameObject("ReelSymbol", typeof(RectTransform), typeof(Image), typeof(ReelSymbolView));
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(74f, 74f);

            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            var view = go.GetComponent<ReelSymbolView>();
            view.Initialize(img);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildReelColumnPrefab(GameObject symbolPrefab)
        {
            const string prefabPath = "Assets/Prefabs/ReelColumn.prefab";
            var go = new GameObject("ReelColumn", typeof(RectTransform), typeof(RectMask2D), typeof(ReelColumn));
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(108f, 210f);

            var stripGo = new GameObject("SymbolStrip", typeof(RectTransform));
            stripGo.transform.SetParent(go.transform, false);
            var stripRt = stripGo.GetComponent<RectTransform>();
            stripRt.anchorMin = Vector2.zero;
            stripRt.anchorMax = Vector2.one;
            stripRt.sizeDelta = Vector2.zero;

            var views = new ReelSymbolView[5];
            for (int i = 0; i < 5; i++)
            {
                var symObj = (GameObject)PrefabUtility.InstantiatePrefab(symbolPrefab, stripGo.transform);
                symObj.name = $"Slot_{i}";
                views[i] = symObj.GetComponent<ReelSymbolView>();
            }

            var col = go.GetComponent<ReelColumn>();
            col.Configure(null, null, stripRt, views);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildScene(PaytableConfig paytable, GameObject reelPrefab, AnimatorController cabinetAnim)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font uiFont = LoadBuiltinFont();

            // Main Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.04f, 0.14f, 1f);
            cam.orthographic = true;

            // Event System
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // Canvas
            var canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Background
            CreateImage("Background", canvasGo.transform, "Assets/UI/Background/bg_gradient.png", Vector2.zero, new Vector2(1920f, 1080f), stretch: true);

            // Cabinet Root (scaled 1.48x from native 816x624 artwork, shifted slightly up to leave room for HUD)
            var cabinetRoot = new GameObject("CabinetRoot", typeof(RectTransform), typeof(Animator));
            cabinetRoot.transform.SetParent(canvasGo.transform, false);
            var cabinetRt = cabinetRoot.GetComponent<RectTransform>();
            cabinetRt.sizeDelta = new Vector2(816f, 624f);
            cabinetRt.anchoredPosition = new Vector2(0f, 75f);
            cabinetRt.localScale = Vector3.one * 1.42f;
            cabinetRoot.GetComponent<Animator>().runtimeAnimatorController = cabinetAnim;

            // Layer 1: Reel backing strips
            CreateImage("ReelBacking", cabinetRoot.transform, "Assets/UI/Cabinet/slot-machine5.png", Vector2.zero, new Vector2(816f, 624f));

            // Layer 2: 3 Masked Reel Columns aligned to exact transparent cutouts in slot-machine4.png
            float[] reelCenterX = { -125.5f, 4.5f, 134.5f };
            const float reelCenterY = -38.5f;
            var reelColumns = new ReelColumn[3];
            for (int i = 0; i < 3; i++)
            {
                var reelGo = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, cabinetRoot.transform);
                reelGo.name = $"Reel_{i + 1}";
                var rt = reelGo.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(reelCenterX[i], reelCenterY);
                reelColumns[i] = reelGo.GetComponent<ReelColumn>();
            }

            // Payline highlight bar across the center row
            var paylineGo = new GameObject("PaylineHighlight", typeof(RectTransform), typeof(Image));
            paylineGo.transform.SetParent(cabinetRoot.transform, false);
            var paylineRt = paylineGo.GetComponent<RectTransform>();
            paylineRt.anchoredPosition = new Vector2(4.5f, reelCenterY);
            paylineRt.sizeDelta = new Vector2(376f, 74f);
            var paylineImg = paylineGo.GetComponent<Image>();
            paylineImg.color = new Color(1f, 0.82f, 0.18f, 0.85f);
            paylineImg.raycastTarget = false;
            paylineImg.enabled = false;

            // Layer 3: Cabinet Frame (transparent cutouts mask reel edges)
            CreateImage("CabinetFrame", cabinetRoot.transform, "Assets/UI/Cabinet/slot-machine4.png", Vector2.zero, new Vector2(816f, 624f));

            // Layer 4: Lever Up / Down + Clickable Hitbox
            Image leverUp = CreateImage("LeverUp", cabinetRoot.transform, "Assets/UI/Cabinet/slot-machine2.png", Vector2.zero, new Vector2(816f, 624f));
            Image leverDown = CreateImage("LeverDown", cabinetRoot.transform, "Assets/UI/Cabinet/slot-machine3.png", Vector2.zero, new Vector2(816f, 624f));
            leverDown.enabled = false;

            var leverBtnGo = new GameObject("LeverHitbox", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LeverController));
            leverBtnGo.transform.SetParent(cabinetRoot.transform, false);
            var leverBtnRt = leverBtnGo.GetComponent<RectTransform>();
            leverBtnRt.anchoredPosition = new Vector2(310f, -135f);
            leverBtnRt.sizeDelta = new Vector2(120f, 340f);
            var leverHitImg = leverBtnGo.GetComponent<Image>();
            leverHitImg.color = new Color(1f, 1f, 1f, 0f);
            var leverCtrl = leverBtnGo.GetComponent<LeverController>();
            leverCtrl.Configure(leverUp, leverDown, leverBtnGo.GetComponent<Button>());

            // Bottom HUD Console using slot_machine_Middle_box.png
            var hudBar = CreateImage("HudConsole", canvasGo.transform, "Assets/UI/Cabinet/slot_machine_Middle_box.png", new Vector2(0f, -415f), new Vector2(1280f, 195f));
            Text creditsText = CreateText("CreditsText", hudBar.transform, uiFont, "CREDITS\n500", 28, new Vector2(-430f, 18f), new Vector2(220f, 95f), TextAnchor.MiddleCenter, Color.white);
            Text betText = CreateText("BetText", hudBar.transform, uiFont, "BET\n10", 28, new Vector2(-135f, 18f), new Vector2(150f, 95f), TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.45f, 1f));
            Text winText = CreateText("WinText", hudBar.transform, uiFont, "LAST WIN\n0", 28, new Vector2(145f, 18f), new Vector2(220f, 95f), TextAnchor.MiddleCenter, new Color(0.55f, 1f, 0.65f, 1f));
            Text statusText = CreateText("StatusText", hudBar.transform, uiFont, "PULL LEVER OR PRESS SPIN", 24, new Vector2(-115f, -52f), new Vector2(720f, 44f), TextAnchor.MiddleCenter, Color.white);

            // Bet Arrow Buttons from sliced sprites
            Sprite[] leftSprites = OrderStatesBySuffix(LoadSubSprites("Assets/UI/Buttons/slot_machine_buttons-04.png"), "arrow_left_");
            Sprite[] rightSprites = OrderStatesBySuffix(LoadSubSprites("Assets/UI/Buttons/slot_machine_buttons-03.png"), "arrow_right_");
            Button decBetBtn = CreateSpriteSwapButton("DecreaseBetButton", hudBar.transform, leftSprites, new Vector2(-245f, 18f), new Vector2(74f, 74f));
            Button incBetBtn = CreateSpriteSwapButton("IncreaseBetButton", hudBar.transform, rightSprites, new Vector2(-25f, 18f), new Vector2(74f, 74f));

            // Spin Button
            var spinGo = new GameObject("SpinButton", typeof(RectTransform), typeof(Image), typeof(Button));
            spinGo.transform.SetParent(hudBar.transform, false);
            var spinRt = spinGo.GetComponent<RectTransform>();
            spinRt.anchoredPosition = new Vector2(415f, 12f);
            spinRt.sizeDelta = new Vector2(230f, 88f);
            var spinImg = spinGo.GetComponent<Image>();
            spinImg.color = new Color(0.92f, 0.56f, 0.12f, 1f);
            var spinBtn = spinGo.GetComponent<Button>();
            Text spinLabel = CreateText("SpinLabel", spinGo.transform, uiFont, "SPIN", 32, Vector2.zero, new Vector2(220f, 76f), TextAnchor.MiddleCenter, Color.white);

            // Fever Streak Indicator (top-left of cabinet)
            var feverBox = CreateImage("FeverPanel", canvasGo.transform, "Assets/UI/Cabinet/slot_machine_Middle_box.png", new Vector2(-695f, 340f), new Vector2(360f, 140f));
            Text feverText = CreateText("FeverText", feverBox.transform, uiFont, "STREAK 0/3", 24, new Vector2(0f, 24f), new Vector2(300f, 42f), TextAnchor.MiddleCenter, Color.white);
            var pips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var pipGo = new GameObject($"FeverPip_{i + 1}", typeof(RectTransform), typeof(Image));
                pipGo.transform.SetParent(feverBox.transform, false);
                var pipRt = pipGo.GetComponent<RectTransform>();
                pipRt.anchoredPosition = new Vector2((i - 1) * 70f, -22f);
                pipRt.sizeDelta = new Vector2(52f, 22f);
                pips[i] = pipGo.GetComponent<Image>();
                pips[i].color = new Color(0.25f, 0.22f, 0.42f, 0.85f);
            }

            // Paytable & SFX Utility Buttons (top-right)
            Button paytableBtn = CreateUtilityButton("PaytableButton", canvasGo.transform, uiFont, "PAYTABLE", new Vector2(730f, 430f), new Vector2(220f, 64f));
            Button muteBtn = CreateUtilityButton("MuteButton", canvasGo.transform, uiFont, "SFX: ON", new Vector2(730f, 350f), new Vector2(220f, 64f));
            Text muteLabel = muteBtn.GetComponentInChildren<Text>();

            var hudView = hudBar.gameObject.AddComponent<SlotHudView>();
            hudView.Configure(creditsText, betText, winText, statusText, feverText, pips, paylineImg, decBetBtn, incBetBtn, spinBtn, spinLabel, paytableBtn, muteBtn, muteLabel);

            // Popup Dialog (Double-or-Nothing & Refill)
            Sprite[] yesNoSprites = LoadSubSprites("Assets/UI/Buttons/Yes_No_Btn.png");
            Sprite[] closeSprites = LoadSubSprites("Assets/UI/Buttons/slot_machine_buttons-02.png");
            PopupDialogView popupView = BuildPopupDialog(canvasGo.transform, uiFont, yesNoSprites, closeSprites);

            // Paytable Modal
            PaytableModalView paytableModal = BuildPaytableModal(canvasGo.transform, uiFont, closeSprites, paytable);

            // Audio Manager
            var audioGo = new GameObject("AudioManager", typeof(AudioSource), typeof(AudioManager));
            var audioSource = audioGo.GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var audioMgr = audioGo.GetComponent<AudioManager>();
            audioMgr.Configure(
                audioSource,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/button_click.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/lever_pull.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_tick.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/reel_stop.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/win_standard.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/win_jackpot.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/bonus_win.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/bonus_lose.wav"));

            // SlotMachineManager
            var managerGo = new GameObject("SlotMachineManager", typeof(SlotMachineManager));
            var manager = managerGo.GetComponent<SlotMachineManager>();
            manager.Configure(paytable, reelColumns, leverCtrl, hudView, popupView, paytableModal, audioMgr);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static PopupDialogView BuildPopupDialog(Transform parent, Font font, Sprite[] yesNoSprites, Sprite[] closeSprites)
        {
            var backdrop = new GameObject("PopupBackdrop", typeof(RectTransform), typeof(Image), typeof(PopupDialogView));
            backdrop.transform.SetParent(parent, false);
            var bdRt = backdrop.GetComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.sizeDelta = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.68f);

            var panel = CreateImage("PopupPanel", backdrop.transform, "Assets/UI/Popups/popup.png", Vector2.zero, new Vector2(920f, 470f));
            Text title = CreateText("PopupTitle", panel.transform, font, "BONUS ROUND", 42, new Vector2(0f, 145f), new Vector2(740f, 70f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f, 1f));
            Text body = CreateText("PopupBody", panel.transform, font, "Details", 30, new Vector2(0f, 20f), new Vector2(760f, 170f), TextAnchor.MiddleCenter, Color.white);

            Sprite[] yesSet = OrderStatesBySuffix(yesNoSprites, "yes_");
            Sprite[] noSet = OrderStatesBySuffix(yesNoSprites, "no_");
            Sprite[] orderedClose = OrderStatesBySuffix(closeSprites, "close_btn_");
            Button yesBtn = CreateSpriteSwapButton("YesButton", panel.transform, yesSet, new Vector2(-170f, -135f), new Vector2(250f, 96f));
            Button noBtn = CreateSpriteSwapButton("NoButton", panel.transform, noSet, new Vector2(170f, -135f), new Vector2(250f, 96f));
            Button closeBtn = CreateSpriteSwapButton("CloseButton", panel.transform, orderedClose, new Vector2(415f, 195f), new Vector2(68f, 68f));

            var view = backdrop.GetComponent<PopupDialogView>();
            view.Configure(backdrop, title, body, yesBtn, noBtn, closeBtn);
            PrefabUtility.SaveAsPrefabAsset(backdrop, "Assets/Prefabs/PopupDialog.prefab");
            return view;
        }

        private static PaytableModalView BuildPaytableModal(Transform parent, Font font, Sprite[] closeSprites, PaytableConfig paytable)
        {
            var backdrop = new GameObject("PaytableBackdrop", typeof(RectTransform), typeof(Image), typeof(PaytableModalView));
            backdrop.transform.SetParent(parent, false);
            var bdRt = backdrop.GetComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.sizeDelta = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            var panel = CreateImage("PaytablePanel", backdrop.transform, "Assets/UI/Popups/popup.png", Vector2.zero, new Vector2(980f, 560f));
            CreateText("PaytableTitle", panel.transform, font, "PAYTABLE & BONUS RULES", 38, new Vector2(0f, 205f), new Vector2(760f, 60f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f, 1f));

            float startY = 105f;
            for (int i = 0; i < paytable.Symbols.Count; i++)
            {
                SymbolConfig sym = paytable.Symbols[i];
                float y = startY - i * 74f;
                if (sym.Sprite != null)
                {
                    var iconGo = new GameObject($"RowIcon_{sym.Id}", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(panel.transform, false);
                    var iconRt = iconGo.GetComponent<RectTransform>();
                    iconRt.anchoredPosition = new Vector2(-230f, y);
                    iconRt.sizeDelta = new Vector2(58f, 58f);
                    var iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = sym.Sprite;
                    iconImg.preserveAspect = true;
                }

                CreateText(
                    $"RowText_{sym.Id}",
                    panel.transform,
                    font,
                    $"3x {sym.DisplayName.ToUpperInvariant()}  ->  {sym.ThreeOfAKindMultiplier}x BET",
                    28,
                    new Vector2(65f, y),
                    new Vector2(520f, 56f),
                    TextAnchor.MiddleLeft,
                    Color.white);
            }

            CreateText(
                "BonusSummary",
                panel.transform,
                font,
                "FEVER METER: 3 wins activate 2x payout on the next spin.\nDOUBLE OR NOTHING: Optional 50/50 gamble after standard wins.",
                21,
                new Vector2(0f, -195f),
                new Vector2(840f, 70f),
                TextAnchor.MiddleCenter,
                new Color(0.82f, 0.86f, 1f, 1f));

            Button closeBtn = CreateSpriteSwapButton("ClosePaytable", panel.transform, OrderStatesBySuffix(closeSprites, "close_btn_"), new Vector2(445f, 235f), new Vector2(68f, 68f));
            var modal = backdrop.GetComponent<PaytableModalView>();
            modal.Configure(backdrop, closeBtn);
            PrefabUtility.SaveAsPrefabAsset(backdrop, "Assets/Prefabs/PaytableModal.prefab");
            return modal;
        }

        private static Image CreateImage(string name, Transform parent, string assetPath, Vector2 pos, Vector2 size, bool stretch = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            if (stretch)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
            }
            else
            {
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }

            var img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, Vector2 pos, Vector2 size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateSpriteSwapButton(string name, Transform parent, Sprite[] states, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            if (states != null && states.Length > 0)
                img.sprite = states[0];

            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.SpriteSwap;
            if (states != null && states.Length >= 3)
            {
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = states[1],
                    pressedSprite = states[2],
                    selectedSprite = states[1],
                    disabledSprite = states.Length > 3 ? states[3] : states[0]
                };
            }

            return btn;
        }

        private static Button CreateUtilityButton(string name, Transform parent, Font font, string label, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = new Color(0.22f, 0.18f, 0.45f, 0.94f);
            CreateText("Label", go.transform, font, label, 24, Vector2.zero, size, TextAnchor.MiddleCenter, Color.white);
            return go.GetComponent<Button>();
        }

        private static Sprite[] LoadSubSprites(string path)
        {
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s)
                    list.Add(s);
            }
            return list.ToArray();
        }

        private static Sprite[] OrderStatesBySuffix(Sprite[] source, string prefix)
        {
            string[] order = { "normal", "hover", "pressed", "disabled" };
            var ordered = new List<Sprite>(4);
            for (int i = 0; i < order.Length; i++)
            {
                string expected = prefix + order[i];
                for (int j = 0; j < source.Length; j++)
                {
                    if (string.Equals(source[j].name, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        ordered.Add(source[j]);
                        break;
                    }
                }
            }
            return ordered.ToArray();
        }

        private static Font LoadBuiltinFont()
        {
            try
            {
                Font legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (legacy != null)
                    return legacy;
            }
            catch
            {
                // Older Unity versions use Arial.ttf instead of LegacyRuntime.ttf.
            }

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
