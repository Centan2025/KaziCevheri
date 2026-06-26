using UnityEngine;
using KaziCevheri.Core;

namespace KaziCevheri.Monetization
{
    public class SubscriptionManager : MonoBehaviour
    {
        private static SubscriptionManager instance;
        public static SubscriptionManager Instance => instance;

        private bool isAdsRemoved = false;
        private bool isProActive = false;

        public bool IsAdsRemoved => isAdsRemoved;
        public bool IsProActive => isProActive;

        // Pro subscription benefits
        public int IdleMultiplier => isProActive ? 2 : 1;
        public int OfflineCapMinutes => isProActive ? 480 : 240; // 8 hours vs 4 hours
        public bool HasDailyBonusKey => isProActive;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            RefreshSubscriptionState();
        }

        public void RefreshSubscriptionState()
        {
            if (IAPManager.Instance != null)
            {
                isAdsRemoved = IAPManager.Instance.IsAdsRemoved;
                isProActive = IAPManager.Instance.IsProActive;
            }
            else
            {
                // Fallback to Save File directly
                var progress = SaveManager.Instance.Progress;
                if (progress != null)
                {
                    isAdsRemoved = progress.unlockedCosmetics.Contains("AdsRemoved");
                    isProActive = progress.unlockedCosmetics.Contains("ProSubscription");
                }
            }

            Debug.Log($"[SubscriptionManager] Refreshed State: ProActive={isProActive}, AdsRemoved={isAdsRemoved}");
        }
    }
}
