using UnityEngine;

namespace HighwayFog3D
{
    public struct CraftingRecipe
    {
        public LootItemId outputItem;
        public int outputCount;
        public int scrapCost;
        public int boltsCost;
        public int circuitCost;

        public CraftingRecipe(LootItemId output, int count, int scrap, int bolts, int circuits)
        {
            outputItem = output;
            outputCount = count;
            scrapCost = scrap;
            boltsCost = bolts;
            circuitCost = circuits;
        }
    }

    public static class CraftingSystem
    {
        public static readonly CraftingRecipe[] Recipes =
        {
            new CraftingRecipe(LootItemId.AmmoBox, 1, 1, 1, 0),
            new CraftingRecipe(LootItemId.SmallFuel, 1, 1, 0, 1),
            new CraftingRecipe(LootItemId.Bandage, 1, 1, 0, 0),
            new CraftingRecipe(LootItemId.RepairKit, 1, 2, 2, 0),
            new CraftingRecipe(LootItemId.Medkit, 1, 2, 0, 1),
            new CraftingRecipe(LootItemId.FogRepulsor, 1, 3, 2, 2)
        };

        public static int GetTotalMaterial(LootItemId id, Inventory inv, CarTrunk trunk = null)
        {
            return inv != null ? inv.CountItem(id) : 0;
        }

        public static bool CanCraft(CraftingRecipe recipe, Inventory inv, CarTrunk trunk = null)
        {
            return GetTotalMaterial(LootItemId.ScrapMetal, inv) >= recipe.scrapCost
                && GetTotalMaterial(LootItemId.Bolts, inv) >= recipe.boltsCost
                && GetTotalMaterial(LootItemId.Circuit, inv) >= recipe.circuitCost;
        }

        public static bool TryCraft(CraftingRecipe recipe, Inventory inv, CarTrunk trunk, SurvivalStats stats)
        {
            if (!CanCraft(recipe, inv))
            {
                if (stats != null) stats.ShowToast("Không đủ nguyên liệu trong Balo (Thép / Ốc / Mạch)!");
                return false;
            }

            if (!LootTable.TryGetItemById(recipe.outputItem, out LootItemDefinition def))
            {
                return false;
            }

            if (inv == null || !inv.CanAddItem(def, out _))
            {
                if (stats != null) stats.ShowToast("Balo đã đầy!");
                return false;
            }

            ConsumeFromPlayer(LootItemId.ScrapMetal, recipe.scrapCost, inv);
            ConsumeFromPlayer(LootItemId.Bolts, recipe.boltsCost, inv);
            ConsumeFromPlayer(LootItemId.Circuit, recipe.circuitCost, inv);

            inv.AddItem(def);
            if (stats != null) stats.ShowToast($"Đã chế tạo {def.displayName} (cất vào Balo)!");
            return true;
        }

        private static void ConsumeFromPlayer(LootItemId id, int amount, Inventory inv)
        {
            if (amount <= 0 || inv == null) return;
            inv.ConsumeItem(id, amount);
        }
    }
}
