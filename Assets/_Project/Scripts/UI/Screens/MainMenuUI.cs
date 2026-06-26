using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro desteği eklendi
using KaziCevheri.Core;

namespace KaziCevheri.UI.Screens
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Header References")]
        // Text tipleri TMP_Text olarak güncellendi, isimler değiştirilmedi
        [SerializeField] private TMP_Text diamondCountText;
        [SerializeField] private TMP_Text goldCountText;
        [SerializeField] private Button headerSettingsButton;

        [Header("Main References")]
        [SerializeField] private Button playButton;
        [SerializeField] private GameObject minerCharacter;

        [Header("Bottom Navigation")]
        [SerializeField] private Button dailyButton;
        [SerializeField] private Button vaultButton;
        [SerializeField] private Button mergeButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button bottomSettingsButton;

        private void Start()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayPressed);
            if (headerSettingsButton != null) headerSettingsButton.onClick.AddListener(OnSettingsPressed);
            if (bottomSettingsButton != null) bottomSettingsButton.onClick.AddListener(OnSettingsPressed);
            if (dailyButton != null) dailyButton.onClick.AddListener(OnDailyPressed);
            if (vaultButton != null) vaultButton.onClick.AddListener(OnVaultPressed);
            if (mergeButton != null) mergeButton.onClick.AddListener(OnMergePressed);
            if (shopButton != null) shopButton.onClick.AddListener(OnShopPressed);
        }

        private void OnEnable()
        {
            UpdateStats();
        }

        private void UpdateStats()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress != null)
            {
                if (diamondCountText != null) diamondCountText.text = progress.totalGems.ToString();
                // Gold can be totalGems or a separate coin balance if added later
                if (goldCountText != null) goldCountText.text = (progress.totalGems * 10).ToString(); 
            }
        }

        private void OnPlayPressed()
        {
            GameManager.Instance.ChangeState(GameState.Gameplay);
        }

        private void OnSettingsPressed()
        {
            UIManager.Instance.ShowScreen<SettingsUI>();
        }

        private void OnDailyPressed()
        {
            UIManager.Instance.ShowScreen<DailyRewardUI>();
        }

        private void OnVaultPressed()
        {
            UIManager.Instance.ShowScreen<VaultUI>();
        }

        private void OnMergePressed()
        {
            UIManager.Instance.ShowScreen<MergeUI>();
        }

        private void OnShopPressed()
        {
            UIManager.Instance.ShowScreen<ShopUI>();
        }
    }
}