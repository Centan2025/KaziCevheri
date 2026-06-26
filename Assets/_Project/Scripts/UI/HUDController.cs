using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;
using KaziCevheri.Merge;
using KaziCevheri.Progression;
using KaziCevheri.Generation;

namespace KaziCevheri.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("UI Text References")]
        [SerializeField] private Text gemsText;
        [SerializeField] private Text keysText;
        [SerializeField] private Text comboText;
        [SerializeField] private Text levelInfoText;
        [SerializeField] private GameObject comboPanel;
        [SerializeField] private GameObject gasPanel;
        [SerializeField] private Text gasText;
        [SerializeField] private Text diamondProgressText;
        [SerializeField] private Text moveCountText;

        [Header("Codex Unlock Popup")]
        [SerializeField] private GameObject codexPopupPanel;
        [SerializeField] private Text codexPopupText;
        private float codexPopupTimer = 0f;
        private const float CodexPopupDuration = 3f;

        [Header("TNT Controls")]
        [SerializeField] private Button tntButton;
        [SerializeField] private Text tntCountText;

        [Header("Buttons")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button openMergeButton;
        [SerializeField] private Button dailyRewardButton; // Added in Phase 3
        [SerializeField] private Button vaultButton;        // Added in Phase 3
        [SerializeField] private Button settingsButton;     // Added in Phase 4

        private bool isPaused = false;
        private PrototypeController cachedProto;
        private PlayerCharacter cachedPlayer;

        private void Start()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(TogglePause);
            }

            if (tntButton != null)
            {
                tntButton.onClick.AddListener(OnTNTPressed);
            }

            if (openMergeButton != null)
            {
                openMergeButton.onClick.AddListener(OnOpenMergePressed);
            }

            if (dailyRewardButton != null)
            {
                dailyRewardButton.onClick.AddListener(OnOpenDailyRewardPressed);
            }

            if (vaultButton != null)
            {
                vaultButton.onClick.AddListener(OnOpenVaultPressed);
                vaultButton.gameObject.SetActive(false);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnOpenSettingsPressed);
            }

            // Subscriptions
            VaultSystem.OnVaultAvailable += ToggleVaultButton;
            CodexManager.OnCodexItemUnlocked += ShowCodexUnlockPopup;

            // Hide popup initially
            if (codexPopupPanel != null) codexPopupPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            VaultSystem.OnVaultAvailable -= ToggleVaultButton;
            CodexManager.OnCodexItemUnlocked -= ShowCodexUnlockPopup;
        }

        private void Update()
        {
            UpdateHUD();
            UpdateCodexPopup();
        }

        private void UpdateHUD()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                if (gemsText != null) gemsText.text = $"Gems: {progress.totalGems}";
                if (keysText != null) keysText.text = $"Keys: {progress.totalKeys}";

                // Level info with region name
                if (levelInfoText != null)
                {
                    int levelNum = progress.currentShaftIndex;
                    string region = CustomLevelDatabase.GetRegionName(levelNum);
                    levelInfoText.text = $"Level {levelNum} — {region}";
                }
            }

            // Update TNT button state based on merge board count
            if (MergeBoard.Instance != null)
            {
                int tntCount = MergeBoard.Instance.GetTNTCount();
                if (tntCountText != null) tntCountText.text = $"TNT: {tntCount}";
                if (tntButton != null) tntButton.interactable = tntCount > 0;
            }

            // Cache references to avoid FindObjectOfType every frame
            if (cachedProto == null) cachedProto = FindObjectOfType<PrototypeController>();
            if (cachedPlayer == null) cachedPlayer = FindObjectOfType<PlayerCharacter>();

            // Combo display
            if (cachedProto != null && cachedProto.ChainCount > 0)
            {
                if (comboPanel != null) comboPanel.SetActive(true);
                if (comboText != null) comboText.text = $"{cachedProto.ComboMultiplier:F1}x Combo";
            }
            else
            {
                if (comboPanel != null) comboPanel.SetActive(false);
            }

            // Gas steps display
            if (cachedPlayer != null && cachedPlayer.HasGasTimer)
            {
                if (gasPanel != null) gasPanel.SetActive(true);
                if (gasText != null) gasText.text = $"Gas: {cachedPlayer.GasStepsLeft}";
            }
            else
            {
                if (gasPanel != null) gasPanel.SetActive(false);
            }

            // Diamond progress display
            if (cachedProto != null)
            {
                if (diamondProgressText != null)
                {
                    string status = cachedProto.IsExitOpen ? "[ACIK]" : "[KAPALI]";
                    diamondProgressText.text = $"{status} {cachedProto.CollectedDiamonds}/{cachedProto.RequiredDiamonds} ELMAS";
                }
                if (moveCountText != null)
                {
                    moveCountText.text = $"Moves: {cachedProto.MoveCount}";
                }
            }
        }

        private void ShowCodexUnlockPopup(string itemName)
        {
            if (codexPopupPanel != null)
            {
                codexPopupPanel.SetActive(true);
                codexPopupTimer = CodexPopupDuration;

                if (codexPopupText != null)
                {
                    codexPopupText.text = $"🆕 YENİ OBJE KEŞFEDİLDİ!\n{itemName}";
                }
            }

            Debug.Log($"<color=lime>CODEX POPUP: {itemName} keşfedildi!</color>");
        }

        private void UpdateCodexPopup()
        {
            if (codexPopupPanel == null || !codexPopupPanel.activeSelf) return;

            codexPopupTimer -= Time.deltaTime;
            if (codexPopupTimer <= 0f)
            {
                codexPopupPanel.SetActive(false);
            }
        }

        private void TogglePause()
        {
            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            Debug.Log(isPaused ? "Game Paused." : "Game Resumed.");
        }

        private void OnTNTPressed()
        {
            if (cachedPlayer == null) cachedPlayer = FindObjectOfType<PlayerCharacter>();
            if (cachedPlayer != null)
            {
                cachedPlayer.UseTNT();
            }
        }

        private void OnOpenMergePressed()
        {
            GameManager.Instance.ChangeState(GameState.MainMenu);
            if (cachedProto == null) cachedProto = FindObjectOfType<PrototypeController>();
            if (cachedProto != null)
            {
                cachedProto.OpenMergeScreenDirectly();
            }
        }

        private void OnOpenDailyRewardPressed()
        {
            GameManager.Instance.ChangeState(GameState.MainMenu);
            if (cachedProto == null) cachedProto = FindObjectOfType<PrototypeController>();
            if (cachedProto != null)
            {
                cachedProto.OpenDailyRewardScreenDirectly();
            }
        }

        private void OnOpenVaultPressed()
        {
            GameManager.Instance.ChangeState(GameState.MainMenu);
            var proto = FindFirstObjectByType<PrototypeController>();
            if (proto != null)
            {
                proto.OpenVaultScreenDirectly();
            }
        }

        private void OnOpenSettingsPressed()
        {
            GameManager.Instance.ChangeState(GameState.MainMenu);
            var proto = FindFirstObjectByType<PrototypeController>();
            if (proto != null)
            {
                proto.OpenSettingsScreenDirectly();
            }
        }

        private void ToggleVaultButton(bool visible)
        {
            if (vaultButton != null)
            {
                vaultButton.gameObject.SetActive(visible);
            }
        }
    }
}
