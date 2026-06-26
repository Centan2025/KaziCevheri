using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;

namespace KaziCevheri.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text gemsText;
        [SerializeField] private Text levelText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button shopButton; // Added in Phase 4
        [SerializeField] private Button codexButton; // Added for Codex

        private void Start()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(OnPlayPressed);
            }

            if (shopButton != null)
            {
                shopButton.onClick.AddListener(OnShopPressed);
            }

            if (codexButton != null)
            {
                codexButton.onClick.AddListener(OnCodexPressed);
            }
        }

        private void OnEnable()
        {
            UpdateMenuStats();
        }

        private void UpdateMenuStats()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                if (gemsText != null) gemsText.text = $"Total Gems: {progress.totalGems}";
                if (levelText != null) levelText.text = $"Shaft Index: {progress.currentShaftIndex}";
            }
        }

        private void OnPlayPressed()
        {
            gameObject.SetActive(false);
            
            // Transition to Gameplay state
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }

        private void OnShopPressed()
        {
            var proto = FindFirstObjectByType<PrototypeController>();
            if (proto != null)
            {
                proto.OpenShopScreenDirectly();
            }
        }

        private void OnCodexPressed()
        {
            var proto = FindFirstObjectByType<PrototypeController>();
            if (proto != null)
            {
                proto.OpenCodexScreenDirectly();
            }
        }
    }
}
