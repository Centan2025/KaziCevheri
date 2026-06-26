using UnityEngine;
using KaziCevheri.Rewards;

namespace KaziCevheri.Progression
{
    public static class VaultRewardTable
    {
        public static RewardType RollReward()
        {
            int roll = Random.Range(0, 100); // 0 to 99

            if (roll < 60)
            {
                return RewardType.GemPack; // 60% probability
            }
            else if (roll < 85)
            {
                return RewardType.MergeItem; // 25% probability
            }
            else if (roll < 95)
            {
                return RewardType.Cosmetic; // 10% probability
            }
            else
            {
                return RewardType.LargeGemPack; // 5% probability
            }
        }
    }
}
