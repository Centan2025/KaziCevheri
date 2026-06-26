using UnityEditor;
using UnityEngine;
using KaziCevheri.Progression;
using KaziCevheri.Core;
using KaziCevheri.Rewards;

namespace KaziCevheri.EditorTools
{
    public static class RunPhase3Tests
    {
        [MenuItem("Tools/Run Phase 3 Tests")]
        public static void RunTests()
        {
            Debug.Log("<b>Starting Phase 3 Unit Tests...</b>");

            int testsPassed = 0;
            int totalTests = 5;

            // Setup temporary mock environment
            GameObject tempGo = new GameObject("TempTestEnvironment");
            SaveManager saveManager = tempGo.AddComponent<SaveManager>();
            VaultSystem vaultSystem = tempGo.AddComponent<VaultSystem>();
            DailyRewardManager dailyRewardManager = tempGo.AddComponent<DailyRewardManager>();

            // Ensure a clean new progress state
            saveManager.ResetProgress();
            var progress = saveManager.Progress;

            // TEST 1: shaftIndex 1-20 Vault Visibility (Expected: 1, 5, 10, 15, 20)
            bool test1Ok = true;
            int[] expectedActive = { 1, 5, 10, 15, 20 };
            System.Collections.Generic.List<int> visibleShafts = new System.Collections.Generic.List<int>();
            for (int i = 1; i <= 20; i++)
            {
                if (vaultSystem.IsVaultActive(i))
                {
                    visibleShafts.Add(i);
                }
            }
            if (visibleShafts.Count == expectedActive.Length)
            {
                for (int i = 0; i < visibleShafts.Count; i++)
                {
                    if (visibleShafts[i] != expectedActive[i]) test1Ok = false;
                }
            }
            else
            {
                test1Ok = false;
            }

            if (test1Ok)
            {
                Debug.Log("<color=green><b>TEST 1 PASSED:</b> Vault visibility matches expected indices (1, 5, 10, 15, 20).</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError($"<color=red><b>TEST 1 FAILED:</b> Vault visibility got {string.Join(",", visibleShafts)} but expected {string.Join(",", expectedActive)}</color>");
            }

            // TEST 2: Open button disabled if keys < 3
            progress.currentShaftIndex = 5; // active index
            progress.totalKeys = 2; // insufficient
            bool openedWith2 = vaultSystem.TryOpenVault();
            if (!openedWith2 && progress.totalKeys == 2)
            {
                Debug.Log("<color=green><b>TEST 2 PASSED:</b> Vault opening failed as expected with less than 3 keys.</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError("<color=red><b>TEST 2 FAILED:</b> Vault opened or keys modified with insufficient keys!</color>");
            }

            // TEST 3: Vault opens and consumes keys if keys >= 3
            progress.totalKeys = 5;
            bool openedWith5 = vaultSystem.TryOpenVault();
            if (openedWith5 && progress.totalKeys == 2)
            {
                Debug.Log("<color=green><b>TEST 3 PASSED:</b> Vault opened successfully and consumed exactly 3 keys.</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError($"<color=red><b>TEST 3 FAILED:</b> Vault failed to open or keys not deducted properly (Remaining: {progress.totalKeys})</color>");
            }

            // TEST 4: Daily Reward available after 20 hours
            progress.lastDailyRewardCollectTimeIso = System.DateTime.UtcNow.AddHours(-21).ToString("yyyy-MM-ddTHH:mm:ssZ");
            progress.dailyRewardDay = 1;
            progress.dailyRewardStreak = 0;
            
            dailyRewardManager.CheckRewardStatus();
            bool isAvailable = dailyRewardManager.IsRewardAvailable();
            if (isAvailable)
            {
                Debug.Log("<color=green><b>TEST 4 PASSED:</b> Daily reward is correctly available after 20 hours.</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError("<color=red><b>TEST 4 FAILED:</b> Daily reward not available after 21 hours!</color>");
            }

            // TEST 5: Daily Reward streak reset after 48 hours
            progress.lastDailyRewardCollectTimeIso = System.DateTime.UtcNow.AddHours(-49).ToString("yyyy-MM-ddTHH:mm:ssZ");
            progress.dailyRewardDay = 3;
            progress.dailyRewardStreak = 2;
            
            dailyRewardManager.CheckRewardStatus();
            if (progress.dailyRewardStreak == 0 && progress.dailyRewardDay == 1)
            {
                Debug.Log("<color=green><b>TEST 5 PASSED:</b> Daily reward streak correctly reset to Day 1 after 49 hours offline.</color>");
                testsPassed++;
            }
            else
            {
                Debug.LogError($"<color=red><b>TEST 5 FAILED:</b> Streak did not reset! Streak: {progress.dailyRewardStreak}, Day: {progress.dailyRewardDay}</color>");
            }

            // Cleanup
            Object.DestroyImmediate(tempGo);

            if (testsPassed == totalTests)
            {
                Debug.Log("<color=green><b>ALL PHASE 3 TESTS PASSED SUCCESSFULLY!</b></color>");
            }
            else
            {
                Debug.LogError($"<color=red><b>PHASE 3 TESTS FAILED:</b> {totalTests - testsPassed} failed.</color>");
            }
        }
    }
}
