using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Core;
using KaziCevheri.Progression;

namespace KaziCevheri.UI.Screens
{
    public class VaultUI : MonoBehaviour
    {
        [Header("Vault Elements")]
        [SerializeField] private Animator chestAnimator;
        [SerializeField] private Text keyCounterText;
        [SerializeField] private Button openButton;
        [SerializeField] private GameObject rewardPreviewPanel;

        private void Start()
        {
            if (openButton != null)
            {
                openButton.onClick.AddListener(OnOpenPressed);
            }
        }

        private void OnEnable()
        {
            UpdateVaultState();
        }

        private void UpdateVaultState()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                int keys = progress.totalKeys;
                if (keyCounterText != null) keyCounterText.text = $"{keys} / 3";
                if (openButton != null) openButton.interactable = keys >= 3;
            }
        }

        private void OnOpenPressed()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null && progress.totalKeys >= 3)
            {
                // Spend keys
                progress.totalKeys -= 3;
                SaveManager.Instance.SaveProgress();

                if (chestAnimator != null) chestAnimator.SetTrigger("Open");

                // Generate random reward
                double roll = Random.value;
                string rewardType = "Cevher Paketi (%60)";
                if (roll > 0.60 && roll <= 0.85) rewardType = "Merge Parçası (%25)";
                else if (roll > 0.85 && roll <= 0.95) rewardType = "Nadir Kozmetik (%10)";
                else if (roll > 0.95) rewardType = "Büyük Ödül (%5)";

                Debug.Log($"Vault opened! Reward: {rewardType}");
                UpdateVaultState();
            }
        }

        public void CloseScreen()
        {
            UIManager.Instance.CloseCurrentScreen();
        }
    }
}
