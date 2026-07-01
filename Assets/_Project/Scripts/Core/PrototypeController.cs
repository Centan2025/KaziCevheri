using System;
using System.Collections;
using UnityEngine;
using KaziCevheri.Grid;
using KaziCevheri.Generation;
using KaziCevheri.Input;
using KaziCevheri.Onboarding;
using KaziCevheri.UI;
using KaziCevheri.Merge;
using KaziCevheri.Progression;

namespace KaziCevheri.Core
{
    public class PrototypeController : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private GridSystem gridSystem;
        [SerializeField] private InputController inputController;
        [SerializeField] private ShaftConfig shaftConfig;
        [SerializeField] private PlayerCharacter playerCharacter;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private TutorialController tutorialController;

        [Header("UI Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private EndOfLevelScreen endOfLevelScreen;
        [SerializeField] private GameObject mergeScreenPanel;
        [SerializeField] private GameObject dailyRewardScreenPanel; // Added in Phase 3
        [SerializeField] private GameObject vaultScreenPanel;        // Added in Phase 3
        [SerializeField] private GameObject shopScreenPanel;         // Added in Phase 4
        [SerializeField] private GameObject settingsScreenPanel;     // Added in Phase 4
        [SerializeField] private GameObject codexScreenPanel;        // Added for Level Progression & Codex

        [Header("Debug / Editor Overrides")]
        [SerializeField] private bool overrideLevelIndex = false;
        [SerializeField] private int debugLevelIndex = 1;

        private int shaftIndex = 0;
        private bool isProcessing = false;
        private int? bufferedInputDir = null;
        private int levelGemsEarned = 0;

        // Combo state
        private int chainCount = 0;
        private float lastDiamondCrushTime = -1f;
        private float comboTimeout = 1.5f;

        // Diamond requirement (exit lock)
        private int requiredDiamonds = 0;
        private int collectedDiamonds = 0;
        private int totalDiamondsInLevel = 0;

        // Move counter & star system
        private int moveCount = 0;

        public int ShaftIndex => shaftIndex;
        public int ChainCount => chainCount;
        public float ComboMultiplier => Mathf.Min(1.0f + 0.5f * chainCount, 5.0f);
        public bool IsProcessing => isProcessing;
        public int RequiredDiamonds => requiredDiamonds;
        public int CollectedDiamonds => collectedDiamonds;
        public bool IsExitOpen => collectedDiamonds >= requiredDiamonds;
        public int MoveCount => moveCount;
        public bool IsMouseOverDebugUI => false;

        private void Start()
        {
            // Auto-wire components if null
            if (gridSystem == null) gridSystem = FindObjectOfType<GridSystem>();
            if (inputController == null) inputController = FindObjectOfType<InputController>();
            if (cameraController == null) cameraController = FindObjectOfType<CameraController>();
            if (tutorialController == null) tutorialController = FindObjectOfType<TutorialController>();

            if (playerCharacter == null)
            {
                playerCharacter = FindObjectOfType<PlayerCharacter>();
                if (playerCharacter == null)
                {
                    GameObject pGo = new GameObject("PlayerCharacter");
                    playerCharacter = pGo.AddComponent<PlayerCharacter>();
                }
            }

            if (shaftConfig == null)
            {
                shaftConfig = ScriptableObject.CreateInstance<ShaftConfig>();
            }

            // Ensure progression systems exist in scene
            if (FindFirstObjectByType<VaultSystem>() == null)
            {
                GameObject vaultGo = new GameObject("VaultSystem");
                vaultGo.AddComponent<VaultSystem>();
            }

            if (FindFirstObjectByType<DailyRewardManager>() == null)
            {
                GameObject dailyGo = new GameObject("DailyRewardManager");
                dailyGo.AddComponent<DailyRewardManager>();
            }

            if (FindFirstObjectByType<KaziCevheri.Monetization.AdManager>() == null)
            {
                GameObject adGo = new GameObject("AdManager");
                adGo.AddComponent<KaziCevheri.Monetization.AdManager>();
            }

            if (FindFirstObjectByType<KaziCevheri.Monetization.IAPManager>() == null)
            {
                GameObject iapGo = new GameObject("IAPManager");
                iapGo.AddComponent<KaziCevheri.Monetization.IAPManager>();
            }

            if (FindFirstObjectByType<KaziCevheri.Monetization.SubscriptionManager>() == null)
            {
                GameObject subGo = new GameObject("SubscriptionManager");
                subGo.AddComponent<KaziCevheri.Monetization.SubscriptionManager>();
            }

            if (FindFirstObjectByType<KaziCevheri.Monetization.ConsentManager>() == null)
            {
                GameObject consentGo = new GameObject("ConsentManager");
                consentGo.AddComponent<KaziCevheri.Monetization.ConsentManager>();
            }

            // Subscriptions
            GameManager.OnStateChanged += HandleStateChanged;
            inputController.OnDigInput += HandleDigInput;
            PlayerCharacter.OnPlayerCrushed += HandlePlayerCrushed;
            PlayerCharacter.OnPlayerReachedExit += HandlePlayerReachedExit;
            PlayerCharacter.OnPlayerAttemptExit += HandleExitAttempt;
            PlayerCharacter.OnDiamondsDirectlyCollected += OnDiamondsCrushed;
            PlayerCharacter.OnTNTExploded += HandleTNTExploded;

            // Trigger Boot flow manually if GameManager hasn't started yet
            if (GameManager.Instance == null)
            {
                GameObject gmGo = new GameObject("GameManager");
                gmGo.AddComponent<GameManager>();
            }
            StartCoroutine(MovingBlocksRealTimeLoop());
        }

        private void OnDestroy()
        {
            GameManager.OnStateChanged -= HandleStateChanged;
            if (inputController != null) inputController.OnDigInput -= HandleDigInput;
            PlayerCharacter.OnPlayerCrushed -= HandlePlayerCrushed;
            PlayerCharacter.OnPlayerReachedExit -= HandlePlayerReachedExit;
            PlayerCharacter.OnPlayerAttemptExit -= HandleExitAttempt;
            PlayerCharacter.OnDiamondsDirectlyCollected -= OnDiamondsCrushed;
            PlayerCharacter.OnTNTExploded -= HandleTNTExploded;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Gameplay) return;

            // Check combo timeout
            if (chainCount > 0 && Time.time - lastDiamondCrushTime > comboTimeout)
            {
                Debug.Log($"<color=yellow>Combo Reset!</color> Previous Chain: {chainCount}, Max Multiplier: {ComboMultiplier}x");
                chainCount = 0;
            }

            // Dynamic Drill Passive: Adjust Input Debounce Time
            if (inputController != null)
            {
                bool hasMasterDrill = MergeBoard.Instance != null && MergeBoard.Instance.HasMasterDrill();
                inputController.debounceTime = hasMasterDrill ? 0.096f : 0.12f;
            }

            // Keyboard-based level skipping (100% robust cheat hotkeys)
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                int targetLvl = shaftIndex;
                bool changed = false;

                if (UnityEngine.InputSystem.Keyboard.current.pageUpKey.wasPressedThisFrame)
                {
                    targetLvl = Mathf.Clamp(shaftIndex + 1, 1, 60);
                    changed = true;
                }
                else if (UnityEngine.InputSystem.Keyboard.current.pageDownKey.wasPressedThisFrame)
                {
                    targetLvl = Mathf.Clamp(shaftIndex - 1, 1, 60);
                    changed = true;
                }
                else if (UnityEngine.InputSystem.Keyboard.current.homeKey.wasPressedThisFrame)
                {
                    targetLvl = Mathf.Clamp(shaftIndex + 10, 1, 60);
                    changed = true;
                }
                else if (UnityEngine.InputSystem.Keyboard.current.endKey.wasPressedThisFrame)
                {
                    targetLvl = Mathf.Clamp(shaftIndex - 10, 1, 60);
                    changed = true;
                }

                if (changed)
                {
                    GenerateNewShaft(targetLvl);
                    if (SaveManager.Instance != null && SaveManager.Instance.Progress != null)
                    {
                        SaveManager.Instance.Progress.currentShaftIndex = targetLvl;
                        SaveManager.Instance.SaveProgress();
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Gameplay) return;

            // Simple text label at the top-left (no clicks, pure display)
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 18;
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = Color.yellow;
            
            GUI.Label(new Rect(15, 15, 600, 35), $"Level: {shaftIndex} (PageUp/Down: +/-1, Home/End: +/-10)", style);
        }

        private void LateUpdate()
        {
            // Buffered input: PlayerCharacter.Update() çalıştıktan SONRA kontrol et
            // Böylece isMoving=false olduğu frame'de anında yeni hareketi başlat
            if (bufferedInputDir.HasValue && playerCharacter != null && !playerCharacter.IsMoving)
            {
                int dir = bufferedInputDir.Value;
                bufferedInputDir = null;
                ExecuteDigInput(dir);
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Gameplay);
            if (endOfLevelScreen != null && state != GameState.EndOfLevel) endOfLevelScreen.gameObject.SetActive(false);
            
            if (state != GameState.MainMenu)
            {
                if (mergeScreenPanel != null) mergeScreenPanel.SetActive(false);
                if (dailyRewardScreenPanel != null) dailyRewardScreenPanel.SetActive(false);
                if (vaultScreenPanel != null) vaultScreenPanel.SetActive(false);
                if (shopScreenPanel != null) shopScreenPanel.SetActive(false);
                if (settingsScreenPanel != null) settingsScreenPanel.SetActive(false);
                if (codexScreenPanel != null) codexScreenPanel.SetActive(false);
            }

            if (state == GameState.Gameplay)
            {
                // Load level based on save index
#if UNITY_EDITOR
                if (overrideLevelIndex)
                {
                    shaftIndex = debugLevelIndex;
                }
                else
                {
                    shaftIndex = SaveManager.Instance.Progress.currentShaftIndex;
                }
#else
                shaftIndex = SaveManager.Instance.Progress.currentShaftIndex;
#endif
                GenerateNewShaft(shaftIndex);
            }
        }

        public void GenerateNewShaft(int index)
        {
            shaftIndex = index;
            levelGemsEarned = 0;
            chainCount = 0;
            isProcessing = false;
            moveCount = 0;
            collectedDiamonds = 0;

            Cell[,] generatedGrid;

            // Check if this is the tutorial level
            if (shaftIndex == 0 && shaftConfig.columns <= 10)
            {
                generatedGrid = TutorialController.GetTutorialGrid(shaftConfig.columns, shaftConfig.totalRows);
                if (tutorialController != null)
                {
                    tutorialController.InitializeTutorial(shaftIndex);
                }
            }
            else
            {
                // Generate procedurally if it is level 1+ or a large grid (columns > 10)
                generatedGrid = ShaftGenerator.GenerateShaft(shaftIndex, shaftConfig, shaftConfig.totalRows);
                if (tutorialController != null)
                {
                    // Disable tutorial script on procedural large levels to prevent layout conflicts
                    tutorialController.InitializeTutorial(shaftIndex);
                }
            }

            // Set grid data and update visuals
            gridSystem.SetGrid(generatedGrid);

            // Count diamonds and calculate requirement
            totalDiamondsInLevel = 0;
            for (int r = 0; r < generatedGrid.GetLength(0); r++)
            {
                for (int c = 0; c < generatedGrid.GetLength(1); c++)
                {
                    if (generatedGrid[r, c].type == CellType.Diamond)
                        totalDiamondsInLevel++;
                    else if (generatedGrid[r, c].type == CellType.Crystal)
                        totalDiamondsInLevel += 2; // Crystal = 2 diamonds
                }
            }

            // Fixed diamond requirement per level config
            if (totalDiamondsInLevel <= 0)
                requiredDiamonds = 0;
            else if (shaftIndex == 0)
                requiredDiamonds = 0;
            else if (shaftIndex <= 10)
                requiredDiamonds = Mathf.Max(1, Mathf.RoundToInt(totalDiamondsInLevel * 0.4f));
            else if (shaftIndex <= 30)
                requiredDiamonds = Mathf.Max(2, Mathf.RoundToInt(totalDiamondsInLevel * 0.6f));
            else
                requiredDiamonds = Mathf.Max(3, Mathf.RoundToInt(totalDiamondsInLevel * 0.75f));

            // Trigger Codex Item Unlocks based on level index
            KaziCevheri.Progression.CodexManager.CheckLevelUnlocks(shaftIndex);

            // Spawn player at PlayerStart position, or (3, 0) default
            Vector2Int startPos = new Vector2Int(3, 0);
            for (int r = 0; r < generatedGrid.GetLength(0); r++)
            {
                for (int c = 0; c < generatedGrid.GetLength(1); c++)
                {
                    if (generatedGrid[r, c].type == CellType.PlayerStart)
                    {
                        startPos = new Vector2Int(c, r);
                        gridSystem.SetCellType(r, c, CellType.Empty); // Clear player start visual
                        break;
                    }
                }
            }

            playerCharacter.Initialize(gridSystem, startPos);

            // Enable Darkness for levels 81-90
            bool isDarkLevel = shaftIndex >= 81 && shaftIndex <= 90;
            gridSystem.SetDarknessEnabled(isDarkLevel);
            gridSystem.SetPlayerPosition(startPos);

            // Set exit visual state
            gridSystem.SetExitOpen(requiredDiamonds <= 0);
            
            // Set camera focus
            if (cameraController != null)
            {
                cameraController.SetTarget(playerCharacter.transform);
            }

            // Dynamic door initialization
            ChainReactionSolver.UpdateMetalDoorsState(gridSystem, startPos);

            Debug.Log($"Generated Shaft {shaftIndex} | Diamonds: {totalDiamondsInLevel}, Required: {requiredDiamonds}");
        }

        private bool isGravityRunning = false;
        private Coroutine postMoveGravityCoroutine;

        public void HandleDigInput(int dir)
        {
            if (GameManager.Instance.CurrentState != GameState.Gameplay) return;
            if (playerCharacter == null) return;

            // Hareket halindeyken input'u buffer'la, kaybolmasın
            if (playerCharacter.IsMoving)
            {
                bufferedInputDir = dir;
                return;
            }

            ExecuteDigInput(dir);
        }

        private void ExecuteDigInput(int dir)
        {
            if (playerCharacter == null || playerCharacter.IsMoving) return;

            int moveX = 0;
            int moveY = 0;

            if (dir == -1) moveX = -1;
            else if (dir == 1) moveX = 1;
            else if (dir == 2) moveY = -1; // yukarı
            else moveY = 1; // aşağı

            bool dug;
            bool success = playerCharacter.TryMoveOrDig(moveX, moveY, out dug);

            if (success)
            {
                moveCount++;

                // Turn-based TimedBlock countdown
                int rows = gridSystem.Rows;
                int cols = gridSystem.Columns;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        Cell cell = gridSystem.GetCell(r, c);
                        if (cell.type == CellType.TimedBlock)
                        {
                            cell.metadata--;
                            if (cell.metadata <= 0)
                            {
                                gridSystem.SetCellType(r, c, CellType.Empty);
                            }
                            else
                            {
                                gridSystem.SetCell(r, c, cell);
                            }
                        }
                    }
                }

                // Update darkness visibility
                gridSystem.SetPlayerPosition(playerCharacter.GridPos);

                if (tutorialController != null && tutorialController.IsTutorialActive)
                {
                    tutorialController.ProcessPlayerMove();
                }

                StartResolvePostMoveGravity();
            }
        }

        private void HandleTNTExploded()
        {
            StartResolvePostMoveGravity();
        }

        private void StartResolvePostMoveGravity()
        {
            pendingGravity = true;
            if (isGravityRunning) return; // Current loop will pick up pending flag
            postMoveGravityCoroutine = StartCoroutine(ResolvePostMoveGravity());
        }

        private bool pendingGravity = false;

        private IEnumerator ResolvePostMoveGravity()
        {
            isGravityRunning = true;
            isProcessing = true;

            // Drill Passive: Speed up step delay in gravity solver
            bool hasMasterDrill = MergeBoard.Instance != null && MergeBoard.Instance.HasMasterDrill();
            float stepDelay = gridSystem.CellSize / (playerCharacter != null ? playerCharacter.MoveSpeed : 12f);
            if (hasMasterDrill)
            {
                stepDelay *= 0.8f;
            }

            while (pendingGravity)
            {
                pendingGravity = false;

                yield return StartCoroutine(ChainReactionSolver.ResolveGravityCoroutine(
                    gridSystem,
                    OnDiamondsCrushed,
                    null,
                    stepDelay,
                    () => playerCharacter != null ? playerCharacter.GridPos : Vector2Int.zero
                ));
            }

            // Check if a falling block crushed the player BEFORE releasing input
            if (playerCharacter != null)
            {
                Vector2Int pPos = playerCharacter.GridPos;
                Cell playerCell = gridSystem.GetCell(pPos.y, pPos.x);
                if (playerCell.type == CellType.Boulder || playerCell.type == CellType.Lava || playerCell.type == CellType.MovingBlock)
                {
                    playerCharacter.Crush();
                }
            }

            isGravityRunning = false;
            isProcessing = false;
            postMoveGravityCoroutine = null;
        }

        private void OnDiamondsCrushed(int amount)
        {
            chainCount += amount;
            lastDiamondCrushTime = Time.time;
            collectedDiamonds += amount;

            // Update exit visual when threshold reached
            if (collectedDiamonds >= requiredDiamonds)
            {
                gridSystem.SetExitOpen(true);
            }

            float currentMultiplier = ComboMultiplier;
            int award = Mathf.RoundToInt(10 * currentMultiplier * amount);
            
            levelGemsEarned += award;
            SaveManager.Instance.Progress.totalGems += award;
            SaveManager.Instance.SaveProgress();

            Debug.Log($"<color=teal>Diamonds: {collectedDiamonds}/{requiredDiamonds}</color> Chain: {chainCount}, Combo: {currentMultiplier}x, Gems: +{award}");
        }

        private void HandlePlayerCrushed()
        {
            Debug.Log("<color=red>Level Failed! Reloading current level...</color>");
            chainCount = 0;
            StartCoroutine(ReloadLevelCoroutine());
        }

        private IEnumerator ReloadLevelCoroutine()
        {
            isProcessing = true;
            yield return new WaitForSecondsRealtime(1.5f);
            GenerateNewShaft(shaftIndex);
        }

        private void HandleExitAttempt()
        {
            if (IsExitOpen)
            {
                HandlePlayerReachedExit();
            }
            else
            {
                int remaining = requiredDiamonds - collectedDiamonds;
                Debug.Log($"<color=red>Exit locked! Need {remaining} more diamonds.</color>");
            }
        }

        private void HandlePlayerReachedExit()
        {
            Debug.Log("<color=green>Level Completed!</color>");

#if UNITY_EDITOR
            // Automatically turn off level override so you can advance to the next level
            overrideLevelIndex = false;
#endif

            // Calculate star rating
            int stars = CalculateStars();

            // Save star rating (keep best)
            var progress = SaveManager.Instance.Progress;
            while (progress.levelStars.Count <= shaftIndex)
                progress.levelStars.Add(0);
            if (stars > progress.levelStars[shaftIndex])
                progress.levelStars[shaftIndex] = stars;

            // Trigger level transition ad
            if (KaziCevheri.Monetization.AdManager.Instance != null)
            {
                KaziCevheri.Monetization.AdManager.Instance.ShowInterstitialAd(KaziCevheri.Monetization.AdPlacement.InterstitialLevelTransition);
            }
            
            // Generate Fog of War 3x3 preview data for the next level
            FogPreviewData preview = FogOfWarController.GeneratePreview(shaftIndex + 1, shaftConfig);

            GameManager.Instance.ChangeState(GameState.EndOfLevel);
            if (endOfLevelScreen != null)
            {
                endOfLevelScreen.SetupScreen(levelGemsEarned, stars, collectedDiamonds, totalDiamondsInLevel, preview);
            }
        }

        private int CalculateStars()
        {
            if (totalDiamondsInLevel <= 0) return 3;

            float diamondRatio = (float)collectedDiamonds / totalDiamondsInLevel;

            // 3 stars: collected all diamonds
            // 2 stars: collected >= 70%
            // 1 star: reached exit with minimum requirement
            if (diamondRatio >= 1.0f) return 3;
            if (diamondRatio >= 0.7f) return 2;
            return 1;
        }

        public void OpenMergeScreenDirectly()
        {
            if (mergeScreenPanel != null) mergeScreenPanel.SetActive(true);
        }

        public void OpenDailyRewardScreenDirectly()
        {
            if (dailyRewardScreenPanel != null) dailyRewardScreenPanel.SetActive(true);
        }

        public void OpenVaultScreenDirectly()
        {
            if (vaultScreenPanel != null) vaultScreenPanel.SetActive(true);
        }

        public void OpenShopScreenDirectly()
        {
            if (shopScreenPanel != null) shopScreenPanel.SetActive(true);
        }

        public void OpenSettingsScreenDirectly()
        {
            if (settingsScreenPanel != null) settingsScreenPanel.SetActive(true);
        }

        public void OpenCodexScreenDirectly()
        {
            if (codexScreenPanel != null) codexScreenPanel.SetActive(true);
        }

        private IEnumerator MovingBlocksRealTimeLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.8f);

                if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Gameplay && !isProcessing)
                {
                    if (gridSystem != null && playerCharacter != null && playerCharacter.gameObject.activeInHierarchy && playerCharacter.enabled)
                    {
                        ChainReactionSolver.ResolveMovingBlocks(gridSystem, playerCharacter.GridPos);
                        
                        // Check if they crushed the player
                        Vector2Int pPos = playerCharacter.GridPos;
                        Cell playerCell = gridSystem.GetCell(pPos.y, pPos.x);
                        if (playerCell.type == CellType.MovingBlock)
                        {
                            playerCharacter.Crush();
                        }
                    }
                }
            }
        }


    }
}
