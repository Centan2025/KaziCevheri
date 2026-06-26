using UnityEngine;
using KaziCevheri.Core;
using KaziCevheri.Merge;

namespace KaziCevheri.Rewards
{
    public static class RewardService
    {
        public static void GrantReward(RewardType type, int amount = 0, string customCode = "")
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            switch (type)
            {
                case RewardType.GemPack:
                    int gems = amount > 0 ? amount : 150;
                    progress.totalGems += gems;
                    Debug.Log($"Granted GemPack: +{gems} Gems. Total: {progress.totalGems}");
                    break;

                case RewardType.LargeGemPack:
                    int largeGems = amount > 0 ? amount : 500;
                    progress.totalGems += largeGems;
                    Debug.Log($"Granted LargeGemPack: +{largeGems} Gems. Total: {progress.totalGems}");
                    break;

                case RewardType.MergeItem:
                    if (MergeBoard.Instance != null)
                    {
                        // Spawn random Tier 1 item (or Tier 2 if specified by amount)
                        MergeItemType randType = (MergeItemType)Random.Range(1, 4);
                        int tier = amount > 0 ? amount : 1;
                        MergeItem item = new MergeItem(randType, tier);
                        
                        bool added = MergeBoard.Instance.AddItem(item);
                        if (added)
                        {
                            Debug.Log($"Granted MergeItem: {item.type}_T{item.tier}");
                        }
                    }
                    break;

                case RewardType.Cosmetic:
                    string cosmeticName = !string.IsNullOrEmpty(customCode) ? customCode : $"Cosmetic_{Random.Range(100, 999)}";
                    if (!progress.unlockedCosmetics.Contains(cosmeticName))
                    {
                        progress.unlockedCosmetics.Add(cosmeticName);
                        Debug.Log($"Granted Cosmetic: Unlocked '{cosmeticName}'");
                    }
                    break;
            }

            SaveManager.Instance.SaveProgress();
        }
    }
}
