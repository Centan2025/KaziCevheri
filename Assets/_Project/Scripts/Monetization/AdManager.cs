using System;
using UnityEngine;

namespace KaziCevheri.Monetization
{
    public enum AdPlacement
    {
        RewardedContinue,
        RewardedIdleDouble,
        RewardedFogReveal,
        InterstitialLevelTransition
    }

    public class AdManager : MonoBehaviour
    {
        private static AdManager instance;
        public static AdManager Instance => instance;

        [Header("AdMob Placement IDs (Placeholder)")]
        // PLACEHOLDER: Enter your real AdMob Ad Unit IDs here
        [SerializeField] private string rewardedContinueUnitId = "ca-app-pub-3940256099942544/5224354917";
        [SerializeField] private string rewardedIdleDoubleUnitId = "ca-app-pub-3940256099942544/5224354917";
        [SerializeField] private string rewardedFogRevealUnitId = "ca-app-pub-3940256099942544/5224354917";
        [SerializeField] private string interstitialTransitionUnitId = "ca-app-pub-3940256099942544/1033173712";

        private int levelsCompleted = 0;
        private int interstitialTriggersCount = 0;

        public int InterstitialTriggersCount => interstitialTriggersCount;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeAds();
        }

        private void InitializeAds()
        {
            #if USE_ADMOB
            Debug.Log("[AdManager] Initializing Google AdMob SDK...");
            // GoogleMobileAds.Api.MobileAds.Initialize(initStatus => {});
            #else
            Debug.Log("[AdManager] Simulated Ads Initialization (AdMob SDK not present).");
            #endif
        }

        public void ShowRewardedAd(AdPlacement placement, Action onCompleted, Action onFailed = null)
        {
            string placementName = placement.ToString();
            string unitId = GetUnitIdForPlacement(placement);

            #if USE_ADMOB
            Debug.Log($"[AdManager] Loading/Showing AdMob Rewarded Ad for placement: {placementName} using UnitID: {unitId}");
            // Add real AdMob Reward Video trigger and callback logic here
            // onCompleted?.Invoke();
            #else
            Debug.Log($"[AdManager] [SIMULATED] Playing Rewarded Video Ad for {placementName}... (completed)");
            onCompleted?.Invoke();
            #endif
        }

        public void ShowInterstitialAd(AdPlacement placement)
        {
            if (placement != AdPlacement.InterstitialLevelTransition) return;

            levelsCompleted++;

            // Check if level transition ad limit is reached (Maximum 1 per 3 levels)
            // Example: trigger only on every 3rd completed level
            if (levelsCompleted % 3 == 0)
            {
                interstitialTriggersCount++;
                string unitId = interstitialTransitionUnitId;

                #if USE_ADMOB
                Debug.Log($"[AdManager] Showing AdMob Interstitial Ad. UnitID: {unitId}");
                // Add real AdMob Interstitial ad logic here
                #else
                Debug.Log($"[AdManager] [SIMULATED] Showing Interstitial Level Transition Ad #{interstitialTriggersCount} (Frequency: 1/3, Level completion count: {levelsCompleted})");
                #endif
            }
            else
            {
                Debug.Log($"[AdManager] Skipping Interstitial Ad (Level Completion: {levelsCompleted}/3 since last ad).");
            }
        }

        // Test helper to manually reset simulation state
        public void ResetSimulationCounter()
        {
            levelsCompleted = 0;
            interstitialTriggersCount = 0;
        }

        private string GetUnitIdForPlacement(AdPlacement placement)
        {
            switch (placement)
            {
                case AdPlacement.RewardedContinue: return rewardedContinueUnitId;
                case AdPlacement.RewardedIdleDouble: return rewardedIdleDoubleUnitId;
                case AdPlacement.RewardedFogReveal: return rewardedFogRevealUnitId;
                case AdPlacement.InterstitialLevelTransition: return interstitialTransitionUnitId;
                default: return "";
            }
        }
    }
}
