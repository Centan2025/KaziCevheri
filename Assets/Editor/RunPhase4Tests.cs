using UnityEditor;
using UnityEngine;
using System;
using KaziCevheri.Monetization;

namespace KaziCevheri.EditorTools
{
    public static class RunPhase4Tests
    {
        [MenuItem("Tools/Run Phase 4 Tests")]
        public static void RunTests()
        {
            Debug.Log("<b>Starting Phase 4 Monetization Unit Tests...</b>");

            int testsPassed = 0;
            int totalTests = 2;

            // Setup temporary mock environment
            GameObject tempGo = new GameObject("TempTestEnvironment");
            AdManager adManager = tempGo.AddComponent<AdManager>();

            // TEST 1: Interstitial Ad Capping Frequency (20 level transitions)
            adManager.ResetSimulationCounter();
            
            int transitionsSimulated = 20;
            for (int i = 0; i < transitionsSimulated; i++)
            {
                adManager.ShowInterstitialAd(AdPlacement.InterstitialLevelTransition);
            }

            int triggeredAdsCount = adManager.InterstitialTriggersCount;
            // With 20 levels and 1/3 limit:
            // Levels: 3, 6, 9, 12, 15, 18 should trigger ads. That is exactly 6 triggers.
            bool test1Ok = triggeredAdsCount <= (transitionsSimulated / 3);

            if (test1Ok && triggeredAdsCount == 6)
            {
                Debug.Log($"<color=green><b>TEST 1 PASSED:</b> Interstitial trigger frequency is correctly capped at 1/3 (Triggers: {triggeredAdsCount}/{transitionsSimulated}).</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError($"<color=red><b>TEST 1 FAILED:</b> Interstitial trigger count was {triggeredAdsCount}/{transitionsSimulated} (Expected: 6).</color>");
            }

            // TEST 2: AdManager Simulation Fallback with Null checks
            bool test2Ok = true;
            try
            {
                bool adCompleted = false;
                adManager.ShowRewardedAd(AdPlacement.RewardedContinue, () => {
                    adCompleted = true;
                });
                
                if (!adCompleted)
                {
                    test2Ok = false;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"TEST 2 Exception: {ex.Message}");
                test2Ok = false;
            }

            if (test2Ok)
            {
                Debug.Log("<color=green><b>TEST 2 PASSED:</b> Rewarded ad simulation executes callback successfully.</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError("<color=red><b>TEST 2 FAILED:</b> Rewarded ad simulation callback failed or did not execute!</color>");
            }

            // Cleanup
            UnityEngine.Object.DestroyImmediate(tempGo);

            if (testsPassed == totalTests)
            {
                Debug.Log("<color=green><b>ALL PHASE 4 MONETIZATION TESTS PASSED SUCCESSFULLY!</b></color>");
            }
            else
            {
                Debug.LogError($"<color=red><b>PHASE 4 TESTS FAILED:</b> {totalTests - testsPassed} failed.</color>");
            }
        }
    }
}
