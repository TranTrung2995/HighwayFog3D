using UnityEngine;

namespace HighwayFog3D
{
    public enum CarUpgradeType
    {
        Engine,
        FuelTank,
        Armor,
        Backpack
    }

    public class CarUpgradeSystem : MonoBehaviour
    {
        public const int MaxLevel = 5;

        public int engineLevel = 1;
        public int fuelTankLevel = 1;
        public int armorLevel = 1;
        public int backpackLevel = 1;

        public void ResetUpgrades()
        {
            engineLevel = 1;
            fuelTankLevel = 1;
            armorLevel = 1;
            backpackLevel = 1;
        }

        public int GetLevel(CarUpgradeType type)
        {
            switch (type)
            {
                case CarUpgradeType.Engine: return engineLevel;
                case CarUpgradeType.FuelTank: return fuelTankLevel;
                case CarUpgradeType.Armor: return armorLevel;
                case CarUpgradeType.Backpack: return backpackLevel;
                default: return 1;
            }
        }

        public string GetDisplayName(CarUpgradeType type)
        {
            switch (type)
            {
                case CarUpgradeType.Engine: return "Tốc độ di chuyển";
                case CarUpgradeType.FuelTank: return "Thể lực & Máu";
                case CarUpgradeType.Armor: return "Giáp người chơi";
                case CarUpgradeType.Backpack: return "Balo mang vác";
                default: return "";
            }
        }

        public string GetBonusText(CarUpgradeType type)
        {
            switch (type)
            {
                case CarUpgradeType.Engine: return "+1.2 Tốc độ đi/chạy";
                case CarUpgradeType.FuelTank: return "+25 Máu tối đa & hồi +25";
                case CarUpgradeType.Armor: return "+10% Giảm sát thương";
                case CarUpgradeType.Backpack: return "+5 Ô balo & +10 kg tải trọng";
                default: return "";
            }
        }

        public void GetCost(CarUpgradeType type, out int scrap, out int bolts, out int circuits)
        {
            int lvl = GetLevel(type);
            scrap = 1 + lvl;
            bolts = lvl;
            circuits = lvl >= 2 ? lvl - 1 : 0;
        }

        public int GetTotalMaterial(LootItemId id, Inventory inv, CarTrunk trunk = null)
        {
            return inv != null ? inv.CountItem(id) : 0;
        }

        public bool CanAfford(CarUpgradeType type, Inventory inv, CarTrunk trunk = null)
        {
            if (GetLevel(type) >= MaxLevel) return false;
            GetCost(type, out int scrap, out int bolts, out int circuits);
            return GetTotalMaterial(LootItemId.ScrapMetal, inv) >= scrap
                && GetTotalMaterial(LootItemId.Bolts, inv) >= bolts
                && GetTotalMaterial(LootItemId.Circuit, inv) >= circuits;
        }

        public bool TryUpgrade(CarUpgradeType type, Inventory inv, CarTrunk trunk, SurvivalStats stats)
        {
            if (!CanAfford(type, inv))
            {
                if (stats != null) stats.ShowToast("Không đủ nguyên liệu trong Balo (Thép / Ốc / Mạch)!");
                return false;
            }

            GetCost(type, out int scrap, out int bolts, out int circuits);
            ConsumeFromPlayer(LootItemId.ScrapMetal, scrap, inv);
            ConsumeFromPlayer(LootItemId.Bolts, bolts, inv);
            ConsumeFromPlayer(LootItemId.Circuit, circuits, inv);

            switch (type)
            {
                case CarUpgradeType.Engine:
                    engineLevel++;
                    if (stats != null) stats.playerSpeedBonus += 1.2f;
                    break;
                case CarUpgradeType.FuelTank:
                    fuelTankLevel++;
                    if (stats != null)
                    {
                        stats.maxHealth += 25f;
                        stats.health = Mathf.Min(stats.maxHealth, stats.health + 25f);
                    }
                    break;
                case CarUpgradeType.Armor:
                    armorLevel++;
                    if (stats != null)
                    {
                        stats.damageReduction = Mathf.Clamp(stats.damageReduction + 0.10f, 0f, 0.70f);
                    }
                    break;
                case CarUpgradeType.Backpack:
                    backpackLevel++;
                    if (inv != null)
                    {
                        inv.maxSlots += 5;
                        inv.maxWeightKg += 10f;
                    }
                    break;
            }

            if (stats != null)
            {
                stats.ShowToast($"Đã nâng cấp {GetDisplayName(type)} lên Cấp {GetLevel(type)}!");
            }
            return true;
        }

        private void ConsumeFromPlayer(LootItemId id, int amount, Inventory inv)
        {
            if (amount <= 0 || inv == null) return;
            inv.ConsumeItem(id, amount);
        }
    }
}
