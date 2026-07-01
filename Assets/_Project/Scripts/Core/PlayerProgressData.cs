using System.Collections.Generic;
using UnityEngine;

namespace KaziCevheri.Core
{
    [System.Serializable]
    public class PlayerProgressData
    {
        public int saveVersion = 2; // Incremented in Phase 3
        public int totalGems;
        public int totalKeys;
        public int currentShaftIndex;
        public int idleTeamLevel = 1;

        // Phase 3 fields
        public int dailyRewardDay = 1;
        public string lastDailyRewardCollectTimeIso = "";
        public bool isNotificationsEnabled = true;
        public List<string> unlockedCosmetics = new List<string>();
        public List<string> unlockedCodexItems = new List<string>();

        // Loot & Upgrade Progression Expansion
        public int collectedAncientParts = 0;
        public int magnetForceUpgradeLevel = 0;
        public int laserCapacityUpgradeLevel = 0;

        // Conscious adaptation for Unity JsonUtility limitations:
        // JsonUtility does not support direct serialization of Dictionary<string, int>.
        // We use parallel lists to store keys and values, which are converted to/from 
        // Dictionary representation. During saving/loading, SaveManager transforms
        // this representation to match the exact JSON schema defined in Section 17.
        [HideInInspector] public List<string> mergeInventoryKeys = new List<string>();
        [HideInInspector] public List<int> mergeInventoryValues = new List<int>();

        public string lastIdleCollectTimeIso = "";
        public int dailyRewardStreak;
        public List<bool> vaultsOpened = new List<bool>();
        public List<int> levelStars = new List<int>(); // index=level, value=0-3 stars

        // Runtime dictionary helper
        private Dictionary<string, int> _mergeInventory = new Dictionary<string, int>();

        public Dictionary<string, int> GetMergeInventory()
        {
            _mergeInventory.Clear();
            int count = Mathf.Min(mergeInventoryKeys.Count, mergeInventoryValues.Count);
            for (int i = 0; i < count; i++)
            {
                _mergeInventory[mergeInventoryKeys[i]] = mergeInventoryValues[i];
            }
            return _mergeInventory;
        }

        public void SetMergeInventory(Dictionary<string, int> dict)
        {
            mergeInventoryKeys.Clear();
            mergeInventoryValues.Clear();
            if (dict != null)
            {
                foreach (var kvp in dict)
                {
                    mergeInventoryKeys.Add(kvp.Key);
                    mergeInventoryValues.Add(kvp.Value);
                }
            }
        }
    }
}
