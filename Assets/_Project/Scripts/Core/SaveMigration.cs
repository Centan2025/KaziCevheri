using System;
using UnityEngine;

namespace KaziCevheri.Core
{
    public static class SaveMigration
    {
        public const int CurrentVersion = 2;

        /// <summary>
        /// Migrates the JSON save string and parses it into PlayerProgressData.
        /// </summary>
        public static PlayerProgressData MigrateAndParse(string json, Func<string, PlayerProgressData> baseParser)
        {
            int version = 1;
            int verIdx = json.IndexOf("\"saveVersion\":");
            if (verIdx != -1)
            {
                int endIdx = json.IndexOf(",", verIdx);
                if (endIdx != -1)
                {
                    string sub = json.Substring(verIdx + 14, endIdx - (verIdx + 14)).Trim();
                    int.TryParse(sub, out version);
                }
            }

            // Call SaveManager's base parser
            PlayerProgressData data = baseParser(json);

            // Apply migrations sequentially
            if (version < 2)
            {
                Debug.Log($"<color=cyan>Migrating save data: Version {version} -> 2</color>");
                data.saveVersion = 2;
                data.dailyRewardDay = 1;
                data.lastDailyRewardCollectTimeIso = "";
                data.isNotificationsEnabled = true;
                if (data.unlockedCosmetics == null)
                {
                    data.unlockedCosmetics = new System.Collections.Generic.List<string>();
                }
            }

            return data;
        }
    }
}
