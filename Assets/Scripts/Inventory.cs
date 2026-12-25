using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayFog3D
{
    [Serializable]
    public class InventorySlot
    {
        public LootItemDefinition item;
        public int count;

        public InventorySlot(LootItemDefinition item, int count)
        {
            this.item = item;
            this.count = count;
        }
    }

    public class Inventory : MonoBehaviour
    {
        public int maxSlots = 20;
        public float maxWeightKg = 35f;
        public readonly List<InventorySlot> slots = new List<InventorySlot>();

        public event Action OnInventoryChanged;

        public int TotalItemCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < slots.Count; i++)
                {
                    total += slots[i].count;
                }
                return total;
            }
        }

        public float CurrentWeightKg
        {
            get
            {
                float weight = 0f;
                for (int i = 0; i < slots.Count; i++)
                {
                    weight += slots[i].item.weightKg * slots[i].count;
                }
                return weight;
            }
        }

        public void Clear()
        {
            slots.Clear();
            OnInventoryChanged?.Invoke();
        }

        public bool CanAddItem(LootItemDefinition item, out string failReason)
        {
            if (CurrentWeightKg + item.weightKg > maxWeightKg + 0.001f)
            {
                failReason = "Quá tải trọng! Hãy dùng hoặc bỏ bớt đồ.";
                return false;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].item.id == item.id)
                {
                    failReason = string.Empty;
                    return true;
                }
            }

            if (slots.Count >= maxSlots)
            {
                failReason = "Balo đã đầy ô! Hãy dùng hoặc bỏ bớt đồ.";
                return false;
            }

            failReason = string.Empty;
            return true;
        }

        public bool AddItem(LootItemDefinition item)
        {
            if (!CanAddItem(item, out _)) return false;

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].item.id == item.id)
                {
                    slots[i].count++;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            slots.Add(new InventorySlot(item, 1));
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool UseItem(int slotIndex, SurvivalStats stats, FogWall fogWall)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count) return false;

            LootItemDefinition item = slots[slotIndex].item;
            slots[slotIndex].count--;
            if (slots[slotIndex].count <= 0)
            {
                slots.RemoveAt(slotIndex);
            }

            if (stats != null)
            {
                stats.ApplyLootItem(item, true);
            }
            if (item.pushFogBack > 0f && fogWall != null)
            {
                fogWall.PushBack(item.pushFogBack);
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool DropItem(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count) return false;

            slots[slotIndex].count--;
            if (slots[slotIndex].count <= 0)
            {
                slots.RemoveAt(slotIndex);
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        public void Sort()
        {
            slots.Sort((a, b) =>
            {
                int catCmp = a.item.category.CompareTo(b.item.category);
                if (catCmp != 0) return catCmp;
                return string.Compare(a.item.displayName, b.item.displayName, StringComparison.Ordinal);
            });
            OnInventoryChanged?.Invoke();
        }

        public int CountItem(LootItemId id)
        {
            int total = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].item.id == id) total += slots[i].count;
            }
            return total;
        }

        public int ConsumeItem(LootItemId id, int amountNeeded)
        {
            int removed = 0;
            for (int i = slots.Count - 1; i >= 0 && removed < amountNeeded; i--)
            {
                if (slots[i].item.id != id) continue;
                int take = Mathf.Min(slots[i].count, amountNeeded - removed);
                slots[i].count -= take;
                removed += take;
                if (slots[i].count <= 0) slots.RemoveAt(i);
            }
            if (removed > 0) OnInventoryChanged?.Invoke();
            return removed;
        }

        public bool RemoveOneAt(int slotIndex, out LootItemDefinition removedItem)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count)
            {
                removedItem = default;
                return false;
            }
            removedItem = slots[slotIndex].item;
            slots[slotIndex].count--;
            if (slots[slotIndex].count <= 0) slots.RemoveAt(slotIndex);
            OnInventoryChanged?.Invoke();
            return true;
        }
    }
}
