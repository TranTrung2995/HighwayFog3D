using System;
using System.Collections.Generic;
using UnityEngine;

namespace HighwayFog3D
{
    public class CarTrunk : MonoBehaviour
    {
        public int maxSlots = 40;
        public float maxWeightKg = 150f;
        public readonly List<InventorySlot> slots = new List<InventorySlot>();

        public event Action OnTrunkChanged;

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

        public void InitializeStarterStash()
        {
            slots.Clear();
            AddStarterItem(LootItemId.WaterBottle, 1);
            AddStarterItem(LootItemId.Bread, 1);
            AddStarterItem(LootItemId.SmallFuel, 1);
            AddStarterItem(LootItemId.ScrapMetal, 2);
            AddStarterItem(LootItemId.Bolts, 2);
            OnTrunkChanged?.Invoke();
        }

        private void AddStarterItem(LootItemId id, int count)
        {
            if (LootTable.TryGetItemById(id, out LootItemDefinition def))
            {
                for (int i = 0; i < count; i++) AddItem(def);
            }
        }

        public bool CanAddItem(LootItemDefinition item, out string failReason)
        {
            if (CurrentWeightKg + item.weightKg > maxWeightKg + 0.001f)
            {
                failReason = "Cốp xe quá tải!";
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
                failReason = "Cốp xe đã đầy ô!";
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
                    OnTrunkChanged?.Invoke();
                    return true;
                }
            }
            slots.Add(new InventorySlot(item, 1));
            OnTrunkChanged?.Invoke();
            return true;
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
            OnTrunkChanged?.Invoke();
            return true;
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
            if (removed > 0) OnTrunkChanged?.Invoke();
            return removed;
        }

        public void Sort()
        {
            slots.Sort((a, b) =>
            {
                int catCmp = a.item.category.CompareTo(b.item.category);
                if (catCmp != 0) return catCmp;
                return string.Compare(a.item.displayName, b.item.displayName, StringComparison.Ordinal);
            });
            OnTrunkChanged?.Invoke();
        }
    }
}
