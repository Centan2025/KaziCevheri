using System;
using UnityEngine;
using KaziCevheri.Core;
using KaziCevheri.Rewards;

namespace KaziCevheri.Progression
{
    public class DailyRewardManager : MonoBehaviour
    {
        private static DailyRewardManager instance;
        public static DailyRewardManager Instance => instance;

        public static event Action<bool> OnRewardAvailable;
        public static event Action<int> OnRewardClaimed; // Day index (0-6)
        public static event Action<int> OnStreakChanged;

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
            GameManager.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            GameManager.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Gameplay || state == GameState.MainMenu)
            {
                CheckRewardStatus();
            }
        }

        public bool IsRewardAvailable()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return false;

            if (string.IsNullOrEmpty(progress.lastDailyRewardCollectTimeIso))
                return true;

            try
            {
                DateTime lastCollect = DateTime.Parse(progress.lastDailyRewardCollectTimeIso).ToUniversalTime();
                double elapsedHours = (DateTime.UtcNow - lastCollect).TotalHours;
                return elapsedHours >= 20.0;
            }
            catch
            {
                return true;
            }
        }

        public void CheckRewardStatus()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            if (string.IsNullOrEmpty(progress.lastDailyRewardCollectTimeIso))
            {
                OnRewardAvailable?.Invoke(true);
                OnStreakChanged?.Invoke(progress.dailyRewardStreak);
                return;
            }

            try
            {
                DateTime lastCollect = DateTime.Parse(progress.lastDailyRewardCollectTimeIso).ToUniversalTime();
                double elapsedHours = (DateTime.UtcNow - lastCollect).TotalHours;

                // Streak Reset: If more than 48 hours passed since last claim
                if (elapsedHours > 48.0)
                {
                    Debug.Log($"Daily reward streak broken! Last collect was {elapsedHours:F1} hours ago.");
                    progress.dailyRewardStreak = 0;
                    progress.dailyRewardDay = 1;
                    SaveManager.Instance.SaveProgress();
                    
                    OnStreakChanged?.Invoke(0);
                }

                bool available = elapsedHours >= 20.0;
                OnRewardAvailable?.Invoke(available);
                OnStreakChanged?.Invoke(progress.dailyRewardStreak);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in daily reward status check: {ex}");
                OnRewardAvailable?.Invoke(true);
            }
        }

        public bool ClaimDailyReward()
        {
            if (!IsRewardAvailable())
            {
                Debug.LogWarning("Daily reward is not available yet (cooldown).");
                return false;
            }

            var progress = SaveManager.Instance.Progress;
            if (progress == null) return false;

            int claimedDay = progress.dailyRewardDay;

            // Grant rewards based on the 7-day cycle
            switch (claimedDay)
            {
                case 1:
                    RewardService.GrantReward(RewardType.GemPack, 50);
                    break;
                case 2:
                    progress.totalKeys += 1;
                    Debug.Log("Daily Reward Day 2: Granted +1 Key.");
                    break;
                case 3:
                    RewardService.GrantReward(RewardType.GemPack, 100);
                    break;
                case 4:
                    RewardService.GrantReward(RewardType.MergeItem, 1); // Random Tier 1 Merge Item
                    break;
                case 5:
                    progress.totalKeys += 2;
                    Debug.Log("Daily Reward Day 5: Granted +2 Keys.");
                    break;
                case 6:
                    RewardService.GrantReward(RewardType.LargeGemPack, 250);
                    break;
                case 7:
                    RewardService.GrantReward(RewardType.Cosmetic, 0, "RareCosmetic_Day7");
                    progress.totalKeys += 3;
                    Debug.Log("Daily Reward Day 7 (Jackpot): Granted Cosmetic & +3 Keys.");
                    break;
            }

            // Update streak and last collect ISO time
            progress.lastDailyRewardCollectTimeIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            progress.dailyRewardStreak++;
            
            // Advance day (1 to 7 cycle)
            progress.dailyRewardDay++;
            if (progress.dailyRewardDay > 7)
            {
                progress.dailyRewardDay = 1;
            }

            SaveManager.Instance.SaveProgress();

            // Emit events
            OnRewardClaimed?.Invoke(claimedDay - 1); // 0-indexed day index
            OnStreakChanged?.Invoke(progress.dailyRewardStreak);
            OnRewardAvailable?.Invoke(false);

            return true;
        }
    }
}
