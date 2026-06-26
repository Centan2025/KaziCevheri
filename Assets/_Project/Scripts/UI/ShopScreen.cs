using UnityEngine;
using UnityEngine.UI;
using KaziCevheri.Monetization;
using KaziCevheri.Core;

namespace KaziCevheri.UI
{
    public class ShopScreen : MonoBehaviour
    {
        [Header("Item Purchase Buttons")]
        [SerializeField] private Button removeAdsButton;
        [SerializeField] private Button smallKeyPackButton; // 5 keys
        [SerializeField] private Button largeKeyPackButton; // 20 keys
        [SerializeField] private Button proMonthlyButton;
        [SerializeField] private Button proYearlyButton;
        [SerializeField] private Button closeButton;

        [Header("Price Texts")]
        [SerializeField] private Text removeAdsPriceText;
        [SerializeField] private Text smallKeyPackPriceText;
        [SerializeField] private Text largeKeyPackPriceText;
        [SerializeField] private Text proMonthlyPriceText;
        [SerializeField] private Text proYearlyPriceText;

        private void Start()
        {
            if (removeAdsButton != null) removeAdsButton.onClick.AddListener(() => BuyProduct(IAPManager.SKU_REMOVE_ADS));
            if (smallKeyPackButton != null) smallKeyPackButton.onClick.AddListener(() => BuyProduct(IAPManager.SKU_KEYPACK_SMALL));
            if (largeKeyPackButton != null) largeKeyPackButton.onClick.AddListener(() => BuyProduct(IAPManager.SKU_KEYPACK_LARGE));
            if (proMonthlyButton != null) proMonthlyButton.onClick.AddListener(() => BuyProduct(IAPManager.SKU_PRO_MONTHLY));
            if (proYearlyButton != null) proYearlyButton.onClick.AddListener(() => BuyProduct(IAPManager.SKU_PRO_YEARLY));
            if (closeButton != null) closeButton.onClick.AddListener(CloseShop);

            RefreshPrices();

            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSuccessful += HandlePurchaseSuccessful;
            }
        }

        private void OnDestroy()
        {
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSuccessful -= HandlePurchaseSuccessful;
            }
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        private void RefreshPrices()
        {
            // Set static pricing text (could be dynamic in real setup)
            if (removeAdsPriceText != null) removeAdsPriceText.text = "$1.99";
            if (smallKeyPackPriceText != null) smallKeyPackPriceText.text = "$0.99";
            if (largeKeyPackPriceText != null) largeKeyPackPriceText.text = "$2.99";
            if (proMonthlyPriceText != null) proMonthlyPriceText.text = "$4.99/ay";
            if (proYearlyPriceText != null) proYearlyPriceText.text = "$29.99/yıl";
        }

        private void RefreshUI()
        {
            if (IAPManager.Instance == null) return;

            // Disable buttons if already owned (non-consumable, subscription)
            if (removeAdsButton != null) removeAdsButton.interactable = !IAPManager.Instance.IsAdsRemoved;
            if (proMonthlyButton != null) proMonthlyButton.interactable = !IAPManager.Instance.IsProActive;
            if (proYearlyButton != null) proYearlyButton.interactable = !IAPManager.Instance.IsProActive;
        }

        private void BuyProduct(string productId)
        {
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.PurchaseProduct(productId);
            }
        }

        private void HandlePurchaseSuccessful(string productId)
        {
            Debug.Log($"[Shop UI] Successfully processed purchase of {productId}");
            RefreshUI();
        }

        private void CloseShop()
        {
            gameObject.SetActive(false);
            GameManager.Instance.ChangeState(GameState.MainMenu);
        }
    }
}
