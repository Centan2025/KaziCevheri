using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using KaziCevheri.Grid;
using KaziCevheri.Input;
using KaziCevheri.Core;
using KaziCevheri.DebugTools;
using KaziCevheri.Generation;
using KaziCevheri.UI;
using KaziCevheri.UI.Screens;
using KaziCevheri.Onboarding;
using KaziCevheri.Idle;
using KaziCevheri.Merge;

namespace KaziCevheri.EditorTools
{
    public static class SetupGameplayScene
    {
        [MenuItem("Tools/Setup Gameplay Scene")]
        public static void SetupScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string scenePath = "Assets/Scenes/Gameplay.unity";

            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Configure Camera
            Camera camera = Camera.main;
            CameraController cameraController = null;
            if (camera != null)
            {
                camera.orthographic = true;
                camera.orthographicSize = 7.5f;
                camera.backgroundColor = new Color(0.1f, 0.1f, 0.1f, 1f); // Dark background
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.transform.position = new Vector3(0f, -3.5f, -10f);

                // Add CameraController
                cameraController = camera.gameObject.AddComponent<CameraController>();
            }

            // Remove default light
            Light light = Object.FindObjectOfType<Light>();
            if (light != null)
            {
                Object.DestroyImmediate(light.gameObject);
            }

            // Create EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            // Create GridSystem
            GameObject gridGo = new GameObject("GridSystem");
            GridSystem gridSystem = gridGo.AddComponent<GridSystem>();
            gridGo.transform.position = Vector3.zero;

            // Create InputController
            GameObject inputGo = new GameObject("InputController");
            InputController inputController = inputGo.AddComponent<InputController>();

            // Create PlayerCharacter
            GameObject playerGo = new GameObject("PlayerCharacter");
            PlayerCharacter playerCharacter = playerGo.AddComponent<PlayerCharacter>();

            // Create Managers
            GameObject managersGo = new GameObject("Managers");
            GameManager gameManager = managersGo.AddComponent<GameManager>();
            SaveManager saveManager = managersGo.AddComponent<SaveManager>();
            MergeBoard mergeBoard = managersGo.AddComponent<MergeBoard>();
            IdleManager idleManager = managersGo.AddComponent<IdleManager>();

            // Create UI Canvas
            GameObject canvasGo = new GameObject("UICanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            canvasGo.AddComponent<GraphicRaycaster>();

            // Add UIManager
            UIManager uiManager = canvasGo.AddComponent<UIManager>();
            canvasGo.AddComponent<UIDebugger>();

            // UI Font Setup
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // --- 1. Canvas Structure Layers ---
            GameObject safeArea = new GameObject("SafeArea");
            safeArea.transform.SetParent(canvasGo.transform, false);
            RectTransform saRect = safeArea.AddComponent<RectTransform>();
            saRect.anchorMin = Vector2.zero;
            saRect.anchorMax = Vector2.one;
            saRect.sizeDelta = Vector2.zero;

            GameObject uiGlobal = new GameObject("UI_Global");
            uiGlobal.transform.SetParent(safeArea.transform, false);
            RectTransform globalRect = uiGlobal.AddComponent<RectTransform>();
            globalRect.anchorMin = Vector2.zero;
            globalRect.anchorMax = Vector2.one;
            globalRect.sizeDelta = Vector2.zero;

            GameObject screensParent = new GameObject("Screens");
            screensParent.transform.SetParent(safeArea.transform, false);
            RectTransform screensRect = screensParent.AddComponent<RectTransform>();
            screensRect.anchorMin = Vector2.zero;
            screensRect.anchorMax = Vector2.one;
            screensRect.sizeDelta = Vector2.zero;

            GameObject overlayParent = new GameObject("Overlay");
            overlayParent.transform.SetParent(canvasGo.transform, false);
            RectTransform overlayRect = overlayParent.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.sizeDelta = Vector2.zero;

            // --- 2. Overlay Layer ---
            GameObject darkOverlay = CreateUIPanel(overlayParent, "DarkBackground", new Color(0, 0, 0, 0.6f));
            darkOverlay.SetActive(false);

            // --- 3. UI Global Layer ---
            GameObject topBar = new GameObject("TopBar");
            topBar.transform.SetParent(uiGlobal.transform, false);
            SetRectAnchor(topBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(1000, 120));

            List<MonoBehaviour> screenList = new List<MonoBehaviour>();

            // --- 4. MainMenuScreen ---
            GameObject menuPanel = CreateUIPanel(screensParent, "MainMenuScreen", new Color(0.05f, 0.05f, 0.08f, 0.98f));

            GameObject titleTextGo = CreateUIText(menuPanel, "TitleText", "KAZI CEVHERİ\nCore MVP", 64, Color.white, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(titleTextGo, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), Vector2.zero, new Vector2(800, 200));

            GameObject playBtnGo = CreateUIButton(menuPanel, "PlayButton", "OYNA", defaultFont);
            SetRectAnchor(playBtnGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(350, 110));

            GameObject menuGemsTextGo = CreateUIText(menuPanel, "MenuGemsText", "0", 36, Color.teal, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(menuGemsTextGo, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(-150, 0), new Vector2(250, 80));

            GameObject menuLevelTextGo = CreateUIText(menuPanel, "MenuLevelText", "0", 36, Color.yellow, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(menuLevelTextGo, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(150, 0), new Vector2(250, 80));

            GameObject bottomNav = new GameObject("BottomNavigation");
            bottomNav.transform.SetParent(menuPanel.transform, false);
            SetRectAnchor(bottomNav, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), Vector2.zero, new Vector2(900, 100));

            GameObject dailyBtnGo = CreateUIButton(bottomNav, "DailyButton", "Günlük", defaultFont);
            SetRectAnchor(dailyBtnGo, new Vector2(0.1f, 0.5f), new Vector2(0.1f, 0.5f), Vector2.zero, new Vector2(150, 80));
            GameObject vaultBtnGo = CreateUIButton(bottomNav, "VaultButton", "Kasa", defaultFont);
            SetRectAnchor(vaultBtnGo, new Vector2(0.3f, 0.5f), new Vector2(0.3f, 0.5f), Vector2.zero, new Vector2(150, 80));
            GameObject mergeBtnGo = CreateUIButton(bottomNav, "MergeButton", "Merge", defaultFont);
            SetRectAnchor(mergeBtnGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 80));
            GameObject shopBtnGo = CreateUIButton(bottomNav, "ShopButton", "Mağaza", defaultFont);
            SetRectAnchor(shopBtnGo, new Vector2(0.7f, 0.5f), new Vector2(0.7f, 0.5f), Vector2.zero, new Vector2(150, 80));
            GameObject settingsBtnGo = CreateUIButton(bottomNav, "SettingsButton", "Ayarlar", defaultFont);
            SetRectAnchor(settingsBtnGo, new Vector2(0.9f, 0.5f), new Vector2(0.9f, 0.5f), Vector2.zero, new Vector2(150, 80));

            MainMenuUI mainMenuController = menuPanel.AddComponent<MainMenuUI>();
            screenList.Add(mainMenuController);

            SerializedObject serializedMenu = new SerializedObject(mainMenuController);
            serializedMenu.FindProperty("diamondCountText").objectReferenceValue = menuGemsTextGo.GetComponent<Text>();
            serializedMenu.FindProperty("goldCountText").objectReferenceValue = menuLevelTextGo.GetComponent<Text>();
            serializedMenu.FindProperty("playButton").objectReferenceValue = playBtnGo.GetComponent<Button>();
            serializedMenu.FindProperty("dailyButton").objectReferenceValue = dailyBtnGo.GetComponent<Button>();
            serializedMenu.FindProperty("vaultButton").objectReferenceValue = vaultBtnGo.GetComponent<Button>();
            serializedMenu.FindProperty("mergeButton").objectReferenceValue = mergeBtnGo.GetComponent<Button>();
            serializedMenu.FindProperty("shopButton").objectReferenceValue = shopBtnGo.GetComponent<Button>();
            serializedMenu.FindProperty("bottomSettingsButton").objectReferenceValue = settingsBtnGo.GetComponent<Button>();
            serializedMenu.ApplyModifiedProperties();

            // --- 5. GameplayScreen ---
            GameObject hudPanel = CreateUIPanel(screensParent, "GameplayScreen", Color.clear);
            Object.DestroyImmediate(hudPanel.GetComponent<Image>());

            GameObject hud = new GameObject("HUD");
            hud.transform.SetParent(hudPanel.transform, false);
            SetRectAnchor(hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(1000, 200));

            GameObject shaftTextGo = CreateUIText(hud, "ShaftText", "Şaft 1", 36, Color.white, defaultFont, TextAnchor.MiddleLeft);
            SetRectAnchor(shaftTextGo, new Vector2(0.1f, 0.5f), new Vector2(0.1f, 0.5f), Vector2.zero, new Vector2(250, 60));

            GameObject gemCounterGo = CreateUIText(hud, "GemCounterText", "0/10 ELMAS", 36, Color.teal, defaultFont, TextAnchor.MiddleRight);
            SetRectAnchor(gemCounterGo, new Vector2(0.9f, 0.5f), new Vector2(0.9f, 0.5f), Vector2.zero, new Vector2(250, 60));

            GameObject comboPanel = CreateUIPanel(hud, "ComboMeter", new Color(0, 0, 0, 0.6f));
            SetRectAnchor(comboPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 60));
            comboPanel.SetActive(false);
            GameObject comboTextGo = CreateUIText(comboPanel, "ComboText", "1x Combo", 28, Color.cyan, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(comboTextGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 60));

            GameObject dirControls = new GameObject("DirectionControls");
            dirControls.transform.SetParent(hudPanel.transform, false);
            SetRectAnchor(dirControls, new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(1000, 200));

            GameObject leftBtnGo = CreateUIButton(dirControls, "LeftDigButton", "SOL KAZ", defaultFont);
            SetRectAnchor(leftBtnGo, new Vector2(0.2f, 0.5f), new Vector2(0.2f, 0.5f), Vector2.zero, new Vector2(250, 100));
            GameObject downBtnGo = CreateUIButton(dirControls, "DownDigButton", "AŞAĞI KAZ", defaultFont);
            SetRectAnchor(downBtnGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 100));
            GameObject rightBtnGo = CreateUIButton(dirControls, "RightDigButton", "SAĞ KAZ", defaultFont);
            SetRectAnchor(rightBtnGo, new Vector2(0.8f, 0.5f), new Vector2(0.8f, 0.5f), Vector2.zero, new Vector2(250, 100));

            GameplayUI hudController = hudPanel.AddComponent<GameplayUI>();
            screenList.Add(hudController);

            SerializedObject serializedHUD = new SerializedObject(hudController);
            serializedHUD.FindProperty("shaftText").objectReferenceValue = shaftTextGo.GetComponent<Text>();
            serializedHUD.FindProperty("gemCounterText").objectReferenceValue = gemCounterGo.GetComponent<Text>();
            serializedHUD.FindProperty("comboMeter").objectReferenceValue = comboPanel;
            serializedHUD.FindProperty("comboText").objectReferenceValue = comboTextGo.GetComponent<Text>();
            serializedHUD.FindProperty("leftDigButton").objectReferenceValue = leftBtnGo.GetComponent<Button>();
            serializedHUD.FindProperty("downDigButton").objectReferenceValue = downBtnGo.GetComponent<Button>();
            serializedHUD.FindProperty("rightDigButton").objectReferenceValue = rightBtnGo.GetComponent<Button>();
            serializedHUD.ApplyModifiedProperties();

            // --- 6. End Of Level Screen (Remains Old Script / Mapped to LevelComplete in hierarchy) ---
            GameObject eolGo = CreateUIPanel(screensParent, "LevelCompleteScreen", new Color(0.15f, 0.15f, 0.15f, 0.95f));
            eolGo.SetActive(false);

            GameObject eolTextGo = CreateUIText(eolGo, "GemsEarnedText", "LEVEL COMPLETE!\nGems Earned: 0", 52, Color.green, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(eolTextGo, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(800, 200));

            GameObject previewImageGo = new GameObject("PreviewPlaceholder");
            previewImageGo.transform.SetParent(eolGo.transform);
            Image eolPreviewImg = previewImageGo.AddComponent<Image>();
            eolPreviewImg.color = new Color(0.3f, 0.3f, 0.3f, 0.3f);
            SetRectAnchor(previewImageGo, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(200, 200));

            GameObject continueBtnGo = CreateUIButton(eolGo, "ContinueButton", "DEVAM ET", defaultFont);
            SetRectAnchor(continueBtnGo, new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(350, 90));

            EndOfLevelScreen endOfLevelScreen = eolGo.AddComponent<EndOfLevelScreen>();
            SerializedObject serializedEOL = new SerializedObject(endOfLevelScreen);
            serializedEOL.FindProperty("continueButton").objectReferenceValue = continueBtnGo.GetComponent<Button>();
            serializedEOL.FindProperty("gemsEarnedText").objectReferenceValue = eolTextGo.GetComponent<Text>();
            serializedEOL.FindProperty("previewPlaceholder").objectReferenceValue = eolPreviewImg;
            serializedEOL.ApplyModifiedProperties();

            // --- 7. Vault Screen Panel ---
            GameObject vaultPanel = CreateUIPanel(screensParent, "VaultScreen", new Color(0.1f, 0.1f, 0.18f, 0.98f));
            vaultPanel.SetActive(false);

            GameObject vaultTitleTextGo = CreateUIText(vaultPanel, "VaultTitle", "GİZEMLİ KASA", 56, Color.yellow, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(vaultTitleTextGo, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600, 80));

            GameObject keyCountTextGo = CreateUIText(vaultPanel, "KeyCountText", "0 / 3 Keys", 36, Color.white, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(keyCountTextGo, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(800, 80));

            GameObject openVaultBtnGo = CreateUIButton(vaultPanel, "OpenButton", "Kasayı Aç (3 Anahtar)", defaultFont);
            SetRectAnchor(openVaultBtnGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 100));

            GameObject closeVaultBtnGo = CreateUIButton(vaultPanel, "CloseButton", "Kapat", defaultFont);
            SetRectAnchor(closeVaultBtnGo, new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(250, 95));

            VaultUI vaultScreen = vaultPanel.AddComponent<VaultUI>();
            screenList.Add(vaultScreen);

            SerializedObject serializedVault = new SerializedObject(vaultScreen);
            serializedVault.FindProperty("keyCounterText").objectReferenceValue = keyCountTextGo.GetComponent<Text>();
            serializedVault.FindProperty("openButton").objectReferenceValue = openVaultBtnGo.GetComponent<Button>();
            serializedVault.ApplyModifiedProperties();

            // --- 8. Daily Reward Screen Panel ---
            GameObject dailyPanel = CreateUIPanel(screensParent, "DailyRewardScreen", new Color(0.15f, 0.1f, 0.1f, 0.98f));
            dailyPanel.SetActive(false);

            GameObject dailyTitleTextGo = CreateUIText(dailyPanel, "DailyTitle", "GÜNLÜK ÖDÜL", 56, Color.yellow, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(dailyTitleTextGo, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600, 80));

            GameObject daysContainer = new GameObject("DaysContainer");
            daysContainer.transform.SetParent(dailyPanel.transform, false);
            SetRectAnchor(daysContainer, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(950, 250));

            GridLayoutGroup dailyLayout = daysContainer.AddComponent<GridLayoutGroup>();
            dailyLayout.cellSize = new Vector2(120, 220);
            dailyLayout.spacing = new Vector2(12, 12);
            dailyLayout.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            dailyLayout.constraintCount = 1;
            dailyLayout.childAlignment = TextAnchor.MiddleCenter;

            GameObject[] dayCards = new GameObject[7];
            for (int i = 0; i < 7; i++)
            {
                dayCards[i] = new GameObject($"Day_{i + 1}");
                dayCards[i].transform.SetParent(daysContainer.transform, false);
                dayCards[i].AddComponent<Image>().color = new Color(0.3f, 0.3f, 0.3f);
            }

            GameObject streakBarGo = new GameObject("StreakBar");
            streakBarGo.transform.SetParent(dailyPanel.transform, false);
            SetRectAnchor(streakBarGo, new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(600, 30));
            Slider streakSlider = streakBarGo.AddComponent<Slider>();

            GameObject claimBtnGo = CreateUIButton(dailyPanel, "ClaimButton", "Ödülü Al", defaultFont);
            SetRectAnchor(claimBtnGo, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(250, 90));

            DailyRewardUI dailyScreen = dailyPanel.AddComponent<DailyRewardUI>();
            screenList.Add(dailyScreen);

            SerializedObject serializedDaily = new SerializedObject(dailyScreen);
            SerializedProperty propDayCards = serializedDaily.FindProperty("dayCards");
            propDayCards.arraySize = 7;
            for (int i = 0; i < 7; i++)
            {
                propDayCards.GetArrayElementAtIndex(i).objectReferenceValue = dayCards[i];
            }
            serializedDaily.FindProperty("streakBar").objectReferenceValue = streakSlider;
            serializedDaily.FindProperty("claimButton").objectReferenceValue = claimBtnGo.GetComponent<Button>();
            serializedDaily.ApplyModifiedProperties();

            // --- 9. Merge Screen Panel ---
            GameObject mergePanel = CreateUIPanel(screensParent, "MergeScreen", new Color(0.12f, 0.12f, 0.12f, 0.98f));
            mergePanel.SetActive(false);

            GameObject mergeTitleTextGo = CreateUIText(mergePanel, "MergeTitle", "BİRLEŞTİRME", 56, Color.yellow, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(mergeTitleTextGo, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600, 80));

            GameObject gridContainer = new GameObject("GridContainer");
            gridContainer.transform.SetParent(mergePanel.transform, false);
            SetRectAnchor(gridContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(800, 800));

            GridLayoutGroup gridLayout = gridContainer.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(175, 175);
            gridLayout.spacing = new Vector2(20, 20);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 4;
            gridLayout.childAlignment = TextAnchor.MiddleCenter;

            GameObject[] mergeSlots = new GameObject[16];
            for (int i = 0; i < 16; i++)
            {
                mergeSlots[i] = new GameObject($"Slot_{i}");
                mergeSlots[i].transform.SetParent(gridContainer.transform, false);
                mergeSlots[i].AddComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f);
            }

            GameObject buyPartBtnGo = CreateUIButton(mergePanel, "AutoMergeButton", "Otomatik Birleştir", defaultFont);
            SetRectAnchor(buyPartBtnGo, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(300, 95));

            MergeUI mergeScreen = mergePanel.AddComponent<MergeUI>();
            screenList.Add(mergeScreen);

            SerializedObject serializedMergeScreen = new SerializedObject(mergeScreen);
            SerializedProperty propSlots = serializedMergeScreen.FindProperty("mergeSlots");
            propSlots.arraySize = 16;
            for (int i = 0; i < 16; i++)
            {
                propSlots.GetArrayElementAtIndex(i).objectReferenceValue = mergeSlots[i];
            }
            serializedMergeScreen.FindProperty("autoMergeButton").objectReferenceValue = buyPartBtnGo.GetComponent<Button>();
            serializedMergeScreen.ApplyModifiedProperties();

            // --- 10. Shop Screen Panel ---
            GameObject shopPanel = CreateUIPanel(screensParent, "ShopScreen", new Color(0.1f, 0.18f, 0.15f, 0.98f));
            shopPanel.SetActive(false);

            GameObject shopTitleTextGo = CreateUIText(shopPanel, "ShopTitle", "DÜKKAN", 56, Color.yellow, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(shopTitleTextGo, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600, 80));

            GameObject shopTabs = new GameObject("Tabs");
            shopTabs.transform.SetParent(shopPanel.transform, false);
            SetRectAnchor(shopTabs, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), Vector2.zero, new Vector2(900, 80));

            GameObject packsBtn = CreateUIButton(shopTabs, "PacksTabButton", "Paketler", defaultFont);
            SetRectAnchor(packsBtn, new Vector2(0.25f, 0.5f), new Vector2(0.25f, 0.5f), Vector2.zero, new Vector2(200, 70));
            GameObject gemsBtn = CreateUIButton(shopTabs, "GemsTabButton", "Elmas", defaultFont);
            SetRectAnchor(gemsBtn, new Vector2(0.75f, 0.5f), new Vector2(0.75f, 0.5f), Vector2.zero, new Vector2(200, 70));

            ShopUI shopScreen = shopPanel.AddComponent<ShopUI>();
            screenList.Add(shopScreen);

            SerializedObject serializedShop = new SerializedObject(shopScreen);
            serializedShop.FindProperty("packsTabButton").objectReferenceValue = packsBtn.GetComponent<Button>();
            serializedShop.FindProperty("gemsTabButton").objectReferenceValue = gemsBtn.GetComponent<Button>();
            serializedShop.ApplyModifiedProperties();

            // --- 11. Settings Screen Panel ---
            GameObject settingsPanel = CreateUIPanel(screensParent, "SettingsScreen", new Color(0.15f, 0.15f, 0.2f, 0.98f));
            settingsPanel.SetActive(false);

            GameObject settingsTitleTextGo = CreateUIText(settingsPanel, "SettingsTitle", "AYARLAR", 56, Color.yellow, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(settingsTitleTextGo, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600, 80));

            GameObject settingsContainer = new GameObject("SettingsContainer");
            settingsContainer.transform.SetParent(settingsPanel.transform, false);
            SetRectAnchor(settingsContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(900, 300));

            VerticalLayoutGroup settingsLayout = settingsContainer.AddComponent<VerticalLayoutGroup>();
            settingsLayout.spacing = 20;

            CreateUIToggle(settingsContainer, "NotificationsToggle", "Bildirimler", defaultFont, out Toggle notificationsToggle);
            CreateUIToggle(settingsContainer, "HapticsToggle", "Titreşim (Haptic)", defaultFont, out Toggle hapticsToggle);

            GameObject closeSettingsBtnGo = CreateUIButton(settingsPanel, "CloseButton", "Kapat", defaultFont);
            SetRectAnchor(closeSettingsBtnGo, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(250, 90));

            SettingsUI settingsScreen = settingsPanel.AddComponent<SettingsUI>();
            screenList.Add(settingsScreen);

            SerializedObject serializedSettings = new SerializedObject(settingsScreen);
            serializedSettings.FindProperty("notificationsToggle").objectReferenceValue = notificationsToggle;
            serializedSettings.FindProperty("hapticsToggle").objectReferenceValue = hapticsToggle;
            serializedSettings.FindProperty("closeButton").objectReferenceValue = closeSettingsBtnGo.GetComponent<Button>();
            serializedSettings.ApplyModifiedProperties();

            // --- 12. Pause Screen Panel ---
            GameObject pausePanel = CreateUIPanel(screensParent, "PauseScreen", new Color(0, 0, 0, 0.85f));
            pausePanel.SetActive(false);

            GameObject pauseTitleTextGo = CreateUIText(pausePanel, "PauseTitle", "DURAKLATILDI", 56, Color.white, defaultFont, TextAnchor.MiddleCenter);
            SetRectAnchor(pauseTitleTextGo, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(800, 100));

            GameObject resumeBtnGo = CreateUIButton(pausePanel, "ResumeButton", "Devam Et", defaultFont);
            SetRectAnchor(resumeBtnGo, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(300, 80));
            GameObject retryBtnGo = CreateUIButton(pausePanel, "RetryButton", "Yeniden Dene", defaultFont);
            SetRectAnchor(retryBtnGo, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(300, 80));
            GameObject menuBtnGo = CreateUIButton(pausePanel, "MenuButton", "Ana Menü", defaultFont);
            SetRectAnchor(menuBtnGo, new Vector2(0.5f, 0.35f), new Vector2(0.5f, 0.35f), Vector2.zero, new Vector2(300, 80));

            PauseUI pauseScreen = pausePanel.AddComponent<PauseUI>();
            screenList.Add(pauseScreen);

            SerializedObject serializedPause = new SerializedObject(pauseScreen);
            serializedPause.FindProperty("resumeButton").objectReferenceValue = resumeBtnGo.GetComponent<Button>();
            serializedPause.FindProperty("retryButton").objectReferenceValue = retryBtnGo.GetComponent<Button>();
            serializedPause.FindProperty("menuButton").objectReferenceValue = menuBtnGo.GetComponent<Button>();
            serializedPause.ApplyModifiedProperties();

            // --- 13. UIManager Setup ---
            SerializedObject serializedUIManager = new SerializedObject(uiManager);
            serializedUIManager.FindProperty("darkOverlay").objectReferenceValue = darkOverlay;
            SerializedProperty screensProp = serializedUIManager.FindProperty("screens");
            screensProp.arraySize = screenList.Count;
            for (int i = 0; i < screenList.Count; i++)
            {
                screensProp.GetArrayElementAtIndex(i).objectReferenceValue = screenList[i];
            }
            serializedUIManager.ApplyModifiedProperties();

            // --- 14. PrototypeController Setup ---
            GameObject protoGo = new GameObject("PrototypeController");
            PrototypeController prototypeController = protoGo.AddComponent<PrototypeController>();

            // Generate or load ShaftConfig ScriptableObject
            string configDir = "Assets/_Project/ScriptableObjects";
            if (!System.IO.Directory.Exists(configDir))
            {
                System.IO.Directory.CreateDirectory(configDir);
            }

            string configPath = configDir + "/DefaultShaftConfig.asset";
            ShaftConfig config = AssetDatabase.LoadAssetAtPath<ShaftConfig>(configPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<ShaftConfig>();
                AssetDatabase.CreateAsset(config, configPath);
                AssetDatabase.SaveAssets();
            }

            // Wire all PrototypeController references
            SerializedObject serializedProto = new SerializedObject(prototypeController);
            serializedProto.FindProperty("gridSystem").objectReferenceValue = gridSystem;
            serializedProto.FindProperty("inputController").objectReferenceValue = inputController;
            serializedProto.FindProperty("shaftConfig").objectReferenceValue = config;
            serializedProto.FindProperty("playerCharacter").objectReferenceValue = playerCharacter;
            serializedProto.FindProperty("cameraController").objectReferenceValue = cameraController;
            
            serializedProto.FindProperty("mainMenuPanel").objectReferenceValue = menuPanel;
            serializedProto.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            serializedProto.FindProperty("endOfLevelScreen").objectReferenceValue = endOfLevelScreen;
            serializedProto.FindProperty("mergeScreenPanel").objectReferenceValue = mergePanel;
            serializedProto.FindProperty("dailyRewardScreenPanel").objectReferenceValue = dailyPanel;
            serializedProto.FindProperty("vaultScreenPanel").objectReferenceValue = vaultPanel;
            serializedProto.FindProperty("shopScreenPanel").objectReferenceValue = shopPanel;
            serializedProto.FindProperty("settingsScreenPanel").objectReferenceValue = settingsPanel;
            serializedProto.ApplyModifiedProperties();

            // --- 15. Debug Tools ---
            GameObject debugGo = new GameObject("DebugScenarioSpawner");
            DebugScenarioSpawner debugSpawner = debugGo.AddComponent<DebugScenarioSpawner>();
            SerializedObject serializedDebug = new SerializedObject(debugSpawner);
            serializedDebug.FindProperty("gridSystem").objectReferenceValue = gridSystem;
            serializedDebug.FindProperty("prototypeController").objectReferenceValue = prototypeController;
            serializedDebug.ApplyModifiedProperties();

            // Save the scene
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"<color=green><b>Gameplay Scene Setup Completed!</b></color> Saved and wired all UI and Managers to {scenePath}.");
        }

        // Programmatic UI helpers
        private static GameObject CreateUIPanel(GameObject parent, string name, Color color)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent.transform, false);
            
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = panel.AddComponent<Image>();
            img.color = color;
            
            return panel;
        }

        private static GameObject CreateUIText(GameObject parent, string name, string textContent, int fontSize, Color color, Font font, TextAnchor alignment)
        {
            GameObject textGo = new GameObject(name);
            textGo.transform.SetParent(parent.transform, false);

            RectTransform rect = textGo.AddComponent<RectTransform>();
            Text txt = textGo.AddComponent<Text>();
            txt.text = textContent;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            return textGo;
        }

        private static GameObject CreateUIButton(GameObject parent, string name, string buttonText, Font font)
        {
            GameObject btnGo = new GameObject(name);
            btnGo.transform.SetParent(parent.transform, false);

            RectTransform rect = btnGo.AddComponent<RectTransform>();
            Image img = btnGo.AddComponent<Image>();
            img.color = new Color(0.8f, 0.8f, 0.8f, 1f);

            Button btn = btnGo.AddComponent<Button>();
            
            GameObject textGo = CreateUIText(btnGo, "Text", buttonText, 32, Color.black, font, TextAnchor.MiddleCenter);
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return btnGo;
        }

        private static void SetRectAnchor(GameObject go, Vector2 min, Vector2 max, Vector2 anchoredPos, Vector2 size)
        {
            RectTransform rect = go.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.anchoredPosition = anchoredPos;
                rect.sizeDelta = size;
            }
        }

        private static GameObject CreateShopRow(GameObject parent, string name, string labelText, Font font, out Button button, out Text priceText)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent.transform, false);
            
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            GameObject titleGo = CreateUIText(row, "Label", labelText, 32, Color.white, font, TextAnchor.MiddleLeft);
            titleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 60);

            priceText = CreateUIText(row, "PriceText", "$0.00", 32, Color.green, font, TextAnchor.MiddleRight).GetComponent<Text>();
            priceText.gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(150, 60);

            GameObject btnGo = CreateUIButton(row, "BuyButton", "Satın Al", font);
            btnGo.GetComponent<RectTransform>().sizeDelta = new Vector2(180, 60);
            button = btnGo.GetComponent<Button>();

            return row;
        }

        private static GameObject CreateUIToggle(GameObject parent, string name, string labelText, Font font, out Toggle toggle)
        {
            GameObject toggleGo = new GameObject(name);
            toggleGo.transform.SetParent(parent.transform, false);
            
            HorizontalLayoutGroup layout = toggleGo.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            GameObject titleGo = CreateUIText(toggleGo, "Label", labelText, 32, Color.white, font, TextAnchor.MiddleLeft);
            titleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 60);

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(toggleGo.transform, false);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = Color.gray;
            bgGo.GetComponent<RectTransform>().sizeDelta = new Vector2(60, 60);

            GameObject checkGo = new GameObject("Checkmark");
            checkGo.transform.SetParent(bgGo.transform, false);
            Image checkImg = checkGo.AddComponent<Image>();
            checkImg.color = Color.green;
            RectTransform checkRect = checkGo.GetComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0.2f, 0.2f);
            checkRect.anchorMax = new Vector2(0.8f, 0.8f);
            checkRect.offsetMin = Vector2.zero;
            checkRect.offsetMax = Vector2.zero;

            toggle = toggleGo.AddComponent<Toggle>();
            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;

            return toggleGo;
        }

        private static GameObject CreateUIDropdown(GameObject parent, string name, string labelText, Font font, out Dropdown dropdown)
        {
            GameObject dropdownGo = new GameObject(name);
            dropdownGo.transform.SetParent(parent.transform, false);

            HorizontalLayoutGroup layout = dropdownGo.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            GameObject titleGo = CreateUIText(dropdownGo, "Label", labelText, 32, Color.white, font, TextAnchor.MiddleLeft);
            titleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 60);

            GameObject container = new GameObject("DropdownContainer");
            container.transform.SetParent(dropdownGo.transform, false);
            Image containerImg = container.AddComponent<Image>();
            containerImg.color = Color.white;
            container.GetComponent<RectTransform>().sizeDelta = new Vector2(250, 60);

            GameObject captionTextGo = CreateUIText(container, "Label", "TR", 32, Color.black, font, TextAnchor.MiddleCenter);
            RectTransform captionRect = captionTextGo.GetComponent<RectTransform>();
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = Vector2.zero;
            captionRect.offsetMax = Vector2.zero;

            dropdown = container.AddComponent<Dropdown>();
            dropdown.captionText = captionTextGo.GetComponent<Text>();

            dropdown.options.Add(new Dropdown.OptionData("TR"));
            dropdown.options.Add(new Dropdown.OptionData("EN"));

            GameObject templateGo = new GameObject("Template");
            templateGo.transform.SetParent(container.transform, false);
            templateGo.SetActive(false);
            RectTransform tempRect = templateGo.AddComponent<RectTransform>();
            tempRect.anchorMin = new Vector2(0, 0);
            tempRect.anchorMax = new Vector2(1, 0);
            tempRect.anchoredPosition = new Vector2(0, -100);
            tempRect.sizeDelta = new Vector2(0, 150);
            Image tempImg = templateGo.AddComponent<Image>();
            tempImg.color = Color.darkGray;
            ScrollRect sr = templateGo.AddComponent<ScrollRect>();

            GameObject viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(templateGo.transform, false);
            RectTransform vpRect = viewportGo.AddComponent<RectTransform>();
            vpRect.anchorMin = Vector2.zero;
            vpRect.anchorMax = Vector2.one;
            vpRect.offsetMin = Vector2.zero;
            vpRect.offsetMax = Vector2.zero;
            viewportGo.AddComponent<Image>();
            viewportGo.AddComponent<Mask>().showMaskGraphic = false;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform contentRect = contentGo.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0, 120);

            GameObject itemGo = new GameObject("Item");
            itemGo.transform.SetParent(contentGo.transform, false);
            RectTransform itemRect = itemGo.AddComponent<RectTransform>();
            itemRect.anchorMin = new Vector2(0, 0.5f);
            itemRect.anchorMax = new Vector2(1, 0.5f);
            itemRect.sizeDelta = new Vector2(0, 60);
            Toggle itemToggle = itemGo.AddComponent<Toggle>();

            GameObject itemTextGo = CreateUIText(itemGo, "Item Label", "Option", 28, Color.white, font, TextAnchor.MiddleCenter);
            RectTransform itemTextRect = itemTextGo.GetComponent<RectTransform>();
            itemTextRect.anchorMin = Vector2.zero;
            itemTextRect.anchorMax = Vector2.one;
            itemTextRect.offsetMin = Vector2.zero;
            itemTextRect.offsetMax = Vector2.zero;

            dropdown.itemText = itemTextGo.GetComponent<Text>();

            sr.viewport = vpRect;
            sr.content = contentRect;
            dropdown.template = tempRect;

            return dropdownGo;
        }
    }
}
