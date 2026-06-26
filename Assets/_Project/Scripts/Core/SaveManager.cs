using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace KaziCevheri.Core
{
    public class SaveManager : MonoBehaviour
    {
        private static SaveManager instance;
        public static SaveManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<SaveManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("SaveManager");
                        instance = go.AddComponent<SaveManager>();
                    }
                }
                return instance;
            }
        }

        private string saveFilePath;
        private PlayerProgressData currentProgress;
        private float autoSaveInterval = 30f;
        private float lastSaveTime = 0f;

        public PlayerProgressData Progress => currentProgress;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            saveFilePath = Path.Combine(Application.persistentDataPath, "progress.json");
            LoadProgress();
        }

        private void Start()
        {
            lastSaveTime = Time.time;
        }

        private void Update()
        {
            // Auto-save every 30 seconds
            if (Time.time - lastSaveTime >= autoSaveInterval)
            {
                SaveProgress();
                Debug.Log("<color=lightblue>Auto-save completed.</color>");
            }
        }

        private void OnApplicationQuit()
        {
            SaveProgress();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveProgress();
            }
        }

        public void SaveProgress()
        {
            if (currentProgress == null) return;

            try
            {
                string json = ConvertToSection17Json(currentProgress);
                File.WriteAllText(saveFilePath, json, Encoding.UTF8);
                lastSaveTime = Time.time;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save progress: {ex}");
            }
        }

        public void LoadProgress()
        {
            if (File.Exists(saveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(saveFilePath, Encoding.UTF8);
                    // Pass to the migration pipeline before parsing
                    currentProgress = SaveMigration.MigrateAndParse(json, ParseSection17Json);
                    Debug.Log($"Loaded progress from {saveFilePath}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to load progress, creating new: {ex}");
                    CreateNewProgress();
                }
            }
            else
            {
                Debug.Log("No save file found, creating new progress.");
                CreateNewProgress();
            }
        }

        public void ResetProgress()
        {
            CreateNewProgress();
            SaveProgress();
            Debug.Log("Progress has been reset.");
        }

        private void CreateNewProgress()
        {
            currentProgress = new PlayerProgressData
            {
                saveVersion = SaveMigration.CurrentVersion,
                totalGems = 0,
                totalKeys = 0,
                currentShaftIndex = 0,
                idleTeamLevel = 1,
                dailyRewardDay = 1,
                lastDailyRewardCollectTimeIso = "",
                isNotificationsEnabled = true,
                unlockedCosmetics = new System.Collections.Generic.List<string>(),
                lastIdleCollectTimeIso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                dailyRewardStreak = 0
            };
            currentProgress.vaultsOpened.Add(false); // Default first vault
        }

        // Custom serializer to match Section 17 JSON schema exactly
        private string ConvertToSection17Json(PlayerProgressData data)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"saveVersion\": {data.saveVersion},");
            sb.AppendLine($"  \"totalGems\": {data.totalGems},");
            sb.AppendLine($"  \"totalKeys\": {data.totalKeys},");
            sb.AppendLine($"  \"currentShaftIndex\": {data.currentShaftIndex},");
            sb.AppendLine($"  \"idleTeamLevel\": {data.idleTeamLevel},");
            sb.AppendLine($"  \"dailyRewardDay\": {data.dailyRewardDay},");
            sb.AppendLine($"  \"lastDailyRewardCollectTimeIso\": \"{data.lastDailyRewardCollectTimeIso}\",");
            sb.AppendLine($"  \"isNotificationsEnabled\": {(data.isNotificationsEnabled ? "true" : "false")},");
            
            // unlockedCosmetics array
            sb.Append("  \"unlockedCosmetics\": [");
            for (int i = 0; i < data.unlockedCosmetics.Count; i++)
            {
                sb.Append($"\"{data.unlockedCosmetics[i]}\"");
                if (i < data.unlockedCosmetics.Count - 1) sb.Append(", ");
            }
            sb.AppendLine("],");

            // unlockedCodexItems array
            sb.Append("  \"unlockedCodexItems\": [");
            for (int i = 0; i < data.unlockedCodexItems.Count; i++)
            {
                sb.Append($"\"{data.unlockedCodexItems[i]}\"");
                if (i < data.unlockedCodexItems.Count - 1) sb.Append(", ");
            }
            sb.AppendLine("],");

            // mergeInventory dictionary formatting
            sb.Append("  \"mergeInventory\": { ");
            for (int i = 0; i < data.mergeInventoryKeys.Count; i++)
            {
                sb.Append($"\"{data.mergeInventoryKeys[i]}\": {data.mergeInventoryValues[i]}");
                if (i < data.mergeInventoryKeys.Count - 1) sb.Append(", ");
            }
            sb.AppendLine(" },");
            
            sb.AppendLine($"  \"lastIdleCollectTimeIso\": \"{data.lastIdleCollectTimeIso}\",");
            sb.AppendLine($"  \"dailyRewardStreak\": {data.dailyRewardStreak},");
            
            // vaultsOpened array formatting
            sb.Append("  \"vaultsOpened\": [");
            for (int i = 0; i < data.vaultsOpened.Count; i++)
            {
                sb.Append(data.vaultsOpened[i] ? "true" : "false");
                if (i < data.vaultsOpened.Count - 1) sb.Append(", ");
            }
            sb.AppendLine("],");

            // levelStars array formatting
            sb.Append("  \"levelStars\": [");
            for (int i = 0; i < data.levelStars.Count; i++)
            {
                sb.Append(data.levelStars[i]);
                if (i < data.levelStars.Count - 1) sb.Append(", ");
            }
            sb.AppendLine("]");
            
            sb.Append("}");
            return sb.ToString();
        }

        // Custom parser to load Section 17 JSON schema and populate parallel lists
        private PlayerProgressData ParseSection17Json(string json)
        {
            PlayerProgressData data = new PlayerProgressData();
            
            // JsonUtility parses other standard fields, ignoring mergeInventory
            JsonUtility.FromJsonOverwrite(json, data);
            
            data.mergeInventoryKeys.Clear();
            data.mergeInventoryValues.Clear();

            int dictStart = json.IndexOf("\"mergeInventory\":");
            if (dictStart != -1)
            {
                int openBrace = json.IndexOf("{", dictStart);
                int closeBrace = json.IndexOf("}", openBrace);
                if (openBrace != -1 && closeBrace != -1 && closeBrace > openBrace + 1)
                {
                    string dictContent = json.Substring(openBrace + 1, closeBrace - openBrace - 1).Trim();
                    if (!string.IsNullOrEmpty(dictContent))
                    {
                        string[] pairs = dictContent.Split(',');
                        foreach (string pair in pairs)
                        {
                            string[] kv = pair.Split(':');
                            if (kv.Length == 2)
                            {
                                string key = kv[0].Trim().Trim('"');
                                int val;
                                if (int.TryParse(kv[1].Trim(), out val))
                                {
                                    data.mergeInventoryKeys.Add(key);
                                    data.mergeInventoryValues.Add(val);
                                }
                            }
                        }
                    }
                }
            }
            return data;
        }
    }
}
