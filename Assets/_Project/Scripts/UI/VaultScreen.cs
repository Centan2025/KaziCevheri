using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Progression;
using KaziCevheri.Rewards;
using KaziCevheri.Core;

namespace KaziCevheri.UI
{
    public class VaultScreen : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text keyCountText;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;

        [Header("Reward Popup")]
        [SerializeField] private GameObject rewardPopupPanel;
        [SerializeField] private Text rewardText;
        [SerializeField] private Button rewardCloseButton;

        private void Start()
        {
            if (openButton != null)
            {
                openButton.onClick.AddListener(OnOpenPressed);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnClosePressed);
            }

            if (rewardCloseButton != null)
            {
                rewardCloseButton.onClick.AddListener(OnRewardClosePressed);
            }

            // Subscriptions
            VaultSystem.OnVaultOpened += PlayOpenAnimation;
            VaultSystem.OnRewardGranted += DisplayReward;

            if (rewardPopupPanel != null) rewardPopupPanel.SetActive(false);
            
            RefreshUI();
        }

        private void OnDestroy()
        {
            VaultSystem.OnVaultOpened -= PlayOpenAnimation;
            VaultSystem.OnRewardGranted -= DisplayReward;
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        private void RefreshUI()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                if (keyCountText != null) keyCountText.text = $"Keys: {progress.totalGems} | Vault Keys: {progress.totalKeys}/3";
                if (openButton != null) openButton.interactable = progress.totalKeys >= 3;
            }
        }

        private void OnOpenPressed()
        {
            if (VaultSystem.Instance != null)
            {
                VaultSystem.Instance.TryOpenVault();
            }
        }

        private void OnClosePressed()
        {
            gameObject.SetActive(false);
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }

        private void OnRewardClosePressed()
        {
            if (rewardPopupPanel != null) rewardPopupPanel.SetActive(false);
            RefreshUI();
        }

        private void PlayOpenAnimation()
        {
            Debug.Log("<color=yellow>[Vault UI] Playing Vault Unlock Animation...</color>");
            // Simulated scale punch effect
            transform.localScale = Vector3.one * 1.05f;
            StartCoroutine(ResetScaleCoroutine());
        }

        private System.Collections.IEnumerator ResetScaleCoroutine()
        {
            yield return new WaitForSeconds(0.15f);
            transform.localScale = Vector3.one;
        }

        private void DisplayReward(RewardType type, int amount, string customCode)
        {
            if (rewardPopupPanel != null && rewardText != null)
            {
                string text = "";
                switch (type)
                {
                    case RewardType.GemPack:
                        text = $"KASA AÇILDI!\nÖdül: +{amount} Cevher";
                        break;
                    case RewardType.LargeGemPack:
                        text = $"TEBRİKLER! BÜYÜK KASA ÖDÜLÜ!\nÖdül: +{amount} Cevher";
                        break;
                    case RewardType.MergeItem:
                        text = $"KASA AÇILDI!\nÖdül: Rastgele Parça (Tier {amount}) Birleştirme Tahtasında!";
                        break;
                    case RewardType.Cosmetic:
                        text = $"TEBRİKLER!\nNadir Kozmetik Açıldı: {customCode}";
                        break;
                }

                rewardText.text = text;
                rewardPopupPanel.SetActive(true);
            }
        }
    }
}
