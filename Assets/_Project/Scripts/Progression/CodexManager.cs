using System;
using System.Collections.Generic;
using UnityEngine;
using KaziCevheri.Core;

namespace KaziCevheri.Progression
{
    public static class CodexManager
    {
        public static event Action<string> OnCodexItemUnlocked;

        private static readonly Dictionary<int, string> LevelUnlocks = new Dictionary<int, string>
        {
            { 2, "Boulder" },
            { 10, "Exit" },
            { 11, "TNT" },
            { 15, "Key" },
            { 21, "Ice" },
            { 25, "Crystal" },
            { 31, "Magnet" },
            { 35, "Metal Door" },
            { 41, "Lava" },
            { 44, "Cooling Stone" },
            { 51, "Portal" },
            { 61, "Moving Block" },
            { 71, "Gas" },
            { 81, "Darkness" },
            { 100, "Ancient Crystal" }
        };

        public static readonly List<string> AllCodexItems = new List<string>
        {
            "Boulder", "Exit", "TNT", "Key", "Ice", "Crystal", "Magnet", "Metal Door", "Lava", "Cooling Stone", "Portal", "Moving Block", "Gas", "Darkness", "Ancient Crystal"
        };

        public static void CheckLevelUnlocks(int shaftIndex)
        {
            if (LevelUnlocks.TryGetValue(shaftIndex, out string item))
            {
                UnlockItem(item);
            }
        }

        public static void UnlockItem(string item)
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            if (!progress.unlockedCodexItems.Contains(item))
            {
                progress.unlockedCodexItems.Add(item);
                SaveManager.Instance.SaveProgress();
                Debug.Log($"<color=lime><b>CODEX UNLOCKED:</b> {item} has been added to Maden Kodeksi!</color>");
                OnCodexItemUnlocked?.Invoke(item);
            }
        }

        public static bool IsUnlocked(string item)
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return false;
            return progress.unlockedCodexItems.Contains(item);
        }
    }
}
