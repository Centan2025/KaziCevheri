using System;
using System.Collections.Generic;
using UnityEngine;
using KaziCevheri.Core;

namespace KaziCevheri.Merge
{
    public enum MergeItemType
    {
        None,
        Drill,
        TNT,
        Magnet
    }

    [System.Serializable]
    public class MergeItem
    {
        public MergeItemType type;
        public int tier; // 1 to 5

        public MergeItem(MergeItemType type, int tier)
        {
            this.type = type;
            this.tier = tier;
        }

        public string GetItemCode()
        {
            if (type == MergeItemType.None) return "";
            return $"{type}_T{tier}";
        }

        public static MergeItem FromItemCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            string[] parts = code.Split(new[] { "_T" }, System.StringSplitOptions.None);
            if (parts.Length == 2)
            {
                MergeItemType t;
                if (System.Enum.TryParse(parts[0], out t))
                {
                    int tier;
                    if (int.TryParse(parts[1], out tier))
                    {
                        return new MergeItem(t, tier);
                    }
                }
            }
            return null;
        }
    }

    public class MergeBoard : MonoBehaviour
    {
        private static MergeBoard instance;
        public static MergeBoard Instance => instance;

        public event Action OnBoardChanged;
        public event Action OnInventoryFull;

        private MergeItem[] slots = new MergeItem[16];

        public MergeItem[] Slots => slots;
        public bool IsFull
        {
            get
            {
                foreach (var item in slots)
                {
                    if (item == null) return false;
                }
                return true;
            }
        }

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
                LoadFromProgress();
            }
        }

        public bool AddItem(MergeItem item)
        {
            if (item == null) return false;

            if (IsFull)
            {
                OnInventoryFull?.Invoke();
                Debug.LogWarning("Merge inventory is full! Cannot add item.");
                return false;
            }

            // Find first empty slot
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    slots[i] = item;
                    UpdateIdleTeamLevel();
                    SaveToProgress();
                    OnBoardChanged?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public void MoveItem(int srcIndex, int destIndex)
        {
            if (srcIndex < 0 || srcIndex >= 16 || destIndex < 0 || destIndex >= 16) return;
            if (srcIndex == destIndex) return;

            MergeItem srcItem = slots[srcIndex];
            MergeItem destItem = slots[destIndex];

            if (srcItem == null) return;

            if (destItem == null)
            {
                // Simple move
                slots[destIndex] = srcItem;
                slots[srcIndex] = null;
            }
            else
            {
                // Try merge
                if (srcItem.type == destItem.type && srcItem.tier == destItem.tier && srcItem.tier < 5)
                {
                    // Merge! Tier increases by 1
                    destItem.tier += 1;
                    slots[srcIndex] = null;
                    Debug.Log($"Merged {srcItem.type} to Tier {destItem.tier}!");
                    
                    UpdateIdleTeamLevel();
                }
                else
                {
                    // Swap
                    slots[destIndex] = srcItem;
                    slots[srcIndex] = destItem;
                }
            }

            SaveToProgress();
            OnBoardChanged?.Invoke();
        }

        public void AutoMergeAll()
        {
            bool mergedAny = true;
            while (mergedAny)
            {
                mergedAny = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null || slots[i].tier >= 5) continue;
                    for (int j = i + 1; j < slots.Length; j++)
                    {
                        if (slots[j] == null) continue;
                        if (slots[i].type == slots[j].type && slots[i].tier == slots[j].tier)
                        {
                            slots[i].tier += 1;
                            slots[j] = null;
                            mergedAny = true;
                            break;
                        }
                    }
                    if (mergedAny) break;
                }
            }
            UpdateIdleTeamLevel();
            SaveToProgress();
            OnBoardChanged?.Invoke();
        }

        public bool HasTNT()
        {
            foreach (var item in slots)
            {
                if (item != null && item.type == MergeItemType.TNT)
                    return true;
            }
            return false;
        }

        public int GetTNTCount()
        {
            int count = 0;
            foreach (var item in slots)
            {
                if (item != null && item.type == MergeItemType.TNT)
                    count++;
            }
            return count;
        }

        public void ConsumeTNT()
        {
            // Find and consume the lowest tier TNT on the board
            int targetIdx = -1;
            int lowestTier = 99;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].type == MergeItemType.TNT)
                {
                    if (slots[i].tier < lowestTier)
                    {
                        lowestTier = slots[i].tier;
                        targetIdx = i;
                    }
                }
            }

            if (targetIdx != -1)
            {
                slots[targetIdx] = null;
                UpdateIdleTeamLevel();
                SaveToProgress();
                OnBoardChanged?.Invoke();
                Debug.Log("Consumed 1 TNT from merge board.");
            }
        }

        public bool HasMasterDrill()
        {
            return HasMasterItem(MergeItemType.Drill);
        }

        public bool HasMasterTNT()
        {
            return HasMasterItem(MergeItemType.TNT);
        }

        public bool HasMasterMagnet()
        {
            return HasMasterItem(MergeItemType.Magnet);
        }

        private bool HasMasterItem(MergeItemType type)
        {
            foreach (var item in slots)
            {
                if (item != null && item.type == type && item.tier == 5)
                    return true;
            }
            return false;
        }

        public void UpdateIdleTeamLevel()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            bool hasMasterDrill = HasMasterDrill();
            bool hasMasterTNT = HasMasterTNT();
            bool hasMasterMagnet = HasMasterMagnet();

            // Level starts at 1, +1 per unique Master item owned (Drill, TNT, Magnet)
            int newLevel = 1;
            if (hasMasterDrill) newLevel += 1;
            if (hasMasterTNT) newLevel += 1;
            if (hasMasterMagnet) newLevel += 1;

            if (progress.idleTeamLevel != newLevel)
            {
                progress.idleTeamLevel = newLevel;
                Debug.Log($"<color=green>Idle Team Level Up!</color> New Level: {progress.idleTeamLevel}");
            }
        }

        public void LoadFromProgress()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            // Clear board
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = null;
            }

            // Read the serialized dictionary parallel lists
            int slotIdx = 0;
            int count = Mathf.Min(progress.mergeInventoryKeys.Count, progress.mergeInventoryValues.Count);

            for (int i = 0; i < count; i++)
            {
                string itemCode = progress.mergeInventoryKeys[i];
                int qty = progress.mergeInventoryValues[i];

                for (int q = 0; q < qty; q++)
                {
                    if (slotIdx >= 16) break;

                    MergeItem item = MergeItem.FromItemCode(itemCode);
                    if (item != null)
                    {
                        slots[slotIdx] = item;
                        slotIdx++;
                    }
                }
            }

            OnBoardChanged?.Invoke();
        }

        public void SaveToProgress()
        {
            var progress = SaveManager.Instance.Progress;
            if (progress == null) return;

            // Count occurrences of each item code
            Dictionary<string, int> counts = new Dictionary<string, int>();

            foreach (var item in slots)
            {
                if (item != null)
                {
                    string code = item.GetItemCode();
                    if (counts.ContainsKey(code))
                        counts[code]++;
                    else
                        counts[code] = 1;
                }
            }

            progress.SetMergeInventory(counts);
            SaveManager.Instance.SaveProgress();
        }
    }
}
