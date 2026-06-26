using System;
using UnityEngine;
using KaziCevheri.Rewards;

namespace KaziCevheri.Monetization
{
    public class IAPManager : MonoBehaviour
    {
        private static IAPManager instance;
        public static IAPManager Instance => instance;

        // SKUs definations
        public const string SKU_REMOVE_ADS = "com.kazicevheri.removeads";
        public const string SKU_KEYPACK_SMALL = "com.kazicevheri.keypack_small"; // 5 keys
        public const string SKU_KEYPACK_LARGE = "com.kazicevheri.keypack_large"; // 20 keys
        public const string SKU_PRO_MONTHLY = "com.kazicevheri.pro_monthly";
        public const string SKU_PRO_YEARLY = "com.kazicevheri.pro_yearly";

        // Properties holding actual purchase statuses (persisted via SaveManager)
        private bool isAdsRemoved = false;
        private bool isProActive = false;

        public bool IsAdsRemoved => isAdsRemoved;
        public bool IsProActive => isProActive;

        public event Action<string> OnPurchaseSuccessful;
        public event Action<string, string> OnPurchaseFailed;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeIAP();
        }

        private void Start()
        {
            LoadIAPStateFromSave();
        }

        private void InitializeIAP()
        {
            #if USE_UNITY_IAP
            Debug.Log("[IAPManager] Initializing Unity IAP with SKUs: removeads, keypack_small/large, pro_monthly/yearly...");
            // Setup purchasing builder and listener
            #else
            Debug.Log("[IAPManager] Simulated IAP Initialization (Unity Purchasing package not present).");
            #endif
        }

        public void LoadIAPStateFromSave()
        {
            // Sync with save data
            var progress = KaziCevheri.Core.SaveManager.Instance.Progress;
            if (progress != null)
            {
                // In Phase 3, we added `unlockedCosmetics`, but let's assume active state is validated
                // (e.g. Pro is active if pro_monthly/yearly subscription is purchased, RemoveAds is saved)
                // Let's read standard flags or set defaults
                isAdsRemoved = progress.unlockedCosmetics.Contains("AdsRemoved");
                isProActive = progress.unlockedCosmetics.Contains("ProSubscription");
            }
        }

        public void PurchaseProduct(string productId)
        {
            #if USE_UNITY_IAP
            Debug.Log($"[IAPManager] Triggering real payment flow for SKU: {productId}");
            // Unity purchasing API trigger
            #else
            Debug.Log($"[IAPManager] [SIMULATED] Purchasing Product SKU: {productId}...");
            SimulateSuccessfulPurchase(productId);
            #endif
        }

        private void SimulateSuccessfulPurchase(string productId)
        {
            var progress = KaziCevheri.Core.SaveManager.Instance.Progress;
            if (progress == null) return;

            switch (productId)
            {
                case SKU_REMOVE_ADS:
                    isAdsRemoved = true;
                    if (!progress.unlockedCosmetics.Contains("AdsRemoved"))
                        progress.unlockedCosmetics.Add("AdsRemoved");
                    Debug.Log("[IAPManager] Ads Removed Purchased successfully.");
                    break;

                case SKU_KEYPACK_SMALL:
                    RewardService.GrantReward(RewardType.Cosmetic, 5, "KeyPackSmall"); // Add 5 keys
                    progress.totalKeys += 5;
                    Debug.Log("[IAPManager] Purchased Small Key Pack: +5 Keys.");
                    break;

                case SKU_KEYPACK_LARGE:
                    RewardService.GrantReward(RewardType.Cosmetic, 20, "KeyPackLarge"); // Add 20 keys
                    progress.totalKeys += 20;
                    Debug.Log("[IAPManager] Purchased Large Key Pack: +20 Keys.");
                    break;

                case SKU_PRO_MONTHLY:
                case SKU_PRO_YEARLY:
                    isProActive = true;
                    isAdsRemoved = true;
                    if (!progress.unlockedCosmetics.Contains("ProSubscription"))
                        progress.unlockedCosmetics.Add("ProSubscription");
                    if (!progress.unlockedCosmetics.Contains("AdsRemoved"))
                        progress.unlockedCosmetics.Add("AdsRemoved");
                    
                    // Award immediate bonus keys
                    progress.totalKeys += 3;
                    Debug.Log("[IAPManager] Purchased Pro Subscription successfully! +3 Immediate Keys granted.");
                    break;
            }

            KaziCevheri.Core.SaveManager.Instance.SaveProgress();
            
            // Sync with SubscriptionManager
            if (SubscriptionManager.Instance != null)
            {
                SubscriptionManager.Instance.RefreshSubscriptionState();
            }

            OnPurchaseSuccessful?.Invoke(productId);
        }
    }
}
