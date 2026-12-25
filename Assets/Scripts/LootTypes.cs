using System.Collections.Generic;
using UnityEngine;

namespace HighwayFog3D
{
    public enum ChestTier
    {
        Wood,
        Bronze,
        Silver,
        Gold
    }

    public enum LootCategory
    {
        Water,
        Food,
        Fuel,
        Medical,
        Repair,
        Ammo,
        Weapon,
        Material,
        Upgrade,
        Special
    }

    public enum WeaponType
    {
        Pistol,
        Shotgun,
        Rifle
    }

    public enum LootItemId
    {
        // Water / Drinks
        WaterBottle,
        SodaCan,
        EnergyDrink,

        // Food
        Bread,
        CannedFood,
        ArmyRation,

        // Fuel
        SmallFuel,
        FuelCan,
        FuelDrum,

        // Medical
        Bandage,
        Medkit,

        // Repair
        Wrench,
        RepairKit,

        // Ammo
        AmmoBox,

        // Weapons
        ShotgunWeapon,
        RifleWeapon,

        // Materials (Duckov-style salvage for upgrading the Car Base)
        ScrapMetal,
        Bolts,
        Circuit,

        // Rare / Upgrades
        ExtraTank,
        TurboSpark,
        FogRepulsor,
        UpgradeCrystal,
        UpgradeCrystalLv2,
        UpgradeCrystalLv3,
        UpgradeCrystalLv4,
        UpgradeCrystalLv5
    }

    public struct LootItemDefinition
    {
        public LootItemId id;
        public string displayName;
        public string shortTag;
        public LootCategory category;
        public ChestTier minTier;
        public float weight;
        public float weightKg;
        public Color color;

        public float water;
        public float food;
        public float fuel;
        public float health;
        public float repair;
        public int ammoAmount;
        public float maxFuelBonus;
        public float speedBonus;
        public float boostBuffSeconds;
        public float pushFogBack;

        public string EffectSummary
        {
            get
            {
                List<string> parts = new List<string>();
                if (water > 0f) parts.Add($"+{Mathf.RoundToInt(water)} Nước");
                if (food > 0f) parts.Add($"+{Mathf.RoundToInt(food)} Đói");
                if (fuel > 0f) parts.Add($"+{Mathf.RoundToInt(fuel)} Xăng");
                if (health > 0f) parts.Add($"+{Mathf.RoundToInt(health)} HP");
                if (repair > 0f) parts.Add($"+{Mathf.RoundToInt(repair)} Xe");
                if (ammoAmount > 0) parts.Add($"+{ammoAmount} Đạn");
                if (category == LootCategory.Weapon) parts.Add("Trang bị súng mới");
                if (maxFuelBonus > 0f) parts.Add($"+{Mathf.RoundToInt(maxFuelBonus)} Bình xăng tối đa");
                if (speedBonus > 0f) parts.Add($"+{speedBonus:0.#} Tốc độ xe");
                if (boostBuffSeconds > 0f) parts.Add($"Chạy/lái nhanh {Mathf.RoundToInt(boostBuffSeconds)}s");
                if (pushFogBack > 0f) parts.Add($"Đẩy lùi sương {Mathf.RoundToInt(pushFogBack)}m");
                if (id == LootItemId.UpgradeCrystal) parts.Add("Đặt vào bảng trên xe: nâng Lv0 → Lv1 (biến đổi ngẫu nhiên)");
                else if (id == LootItemId.UpgradeCrystalLv2) parts.Add("Đặt vào bảng trên xe: nâng Lv1 → Lv2 (biến đổi ngẫu nhiên)");
                else if (id == LootItemId.UpgradeCrystalLv3) parts.Add("Đặt vào bảng trên xe: nâng Lv2 → Lv3 (biến đổi ngẫu nhiên)");
                else if (id == LootItemId.UpgradeCrystalLv4) parts.Add("Đặt vào bảng trên xe: nâng Lv3 → Lv4 (biến đổi ngẫu nhiên)");
                else if (id == LootItemId.UpgradeCrystalLv5) parts.Add("Đặt vào bảng trên xe: nâng Lv4 → Lv5 (biến đổi ngẫu nhiên)");
                if (category == LootCategory.Material) parts.Add("Nguyên liệu nâng cấp xe");
                return string.Join(", ", parts);
            }
        }
    }

    public static class LootTable
    {
        private static readonly LootItemDefinition[] Catalog =
        {
            // Nước uống
            new LootItemDefinition { id = LootItemId.WaterBottle, displayName = "Chai nước suối", shortTag = "NƯỚC", category = LootCategory.Water, minTier = ChestTier.Wood, weight = 18f, weightKg = 0.6f, color = new Color(0.22f, 0.72f, 1.0f), water = 24f, health = 4f },
            new LootItemDefinition { id = LootItemId.SodaCan, displayName = "Lon nước ngọt", shortTag = "SODA", category = LootCategory.Water, minTier = ChestTier.Wood, weight = 12f, weightKg = 0.4f, color = new Color(0.95f, 0.25f, 0.35f), water = 18f, food = 10f },
            new LootItemDefinition { id = LootItemId.EnergyDrink, displayName = "Nước tăng lực", shortTag = "T.LỰC", category = LootCategory.Water, minTier = ChestTier.Bronze, weight = 9f, weightKg = 0.4f, color = new Color(0.20f, 0.95f, 0.72f), water = 16f, boostBuffSeconds = 12f },

            // Thức ăn
            new LootItemDefinition { id = LootItemId.Bread, displayName = "Bánh mì khô", shortTag = "B.MÌ", category = LootCategory.Food, minTier = ChestTier.Wood, weight = 18f, weightKg = 0.3f, color = new Color(0.92f, 0.68f, 0.32f), food = 20f },
            new LootItemDefinition { id = LootItemId.CannedFood, displayName = "Đồ hộp", shortTag = "HỘP", category = LootCategory.Food, minTier = ChestTier.Wood, weight = 13f, weightKg = 0.7f, color = new Color(0.94f, 0.50f, 0.16f), food = 32f, health = 6f },
            new LootItemDefinition { id = LootItemId.ArmyRation, displayName = "Khẩu phần quân đội", shortTag = "MRE", category = LootCategory.Food, minTier = ChestTier.Silver, weight = 8f, weightKg = 1.2f, color = new Color(0.42f, 0.56f, 0.28f), food = 48f, water = 24f, health = 12f },

            // Xăng
            new LootItemDefinition { id = LootItemId.SmallFuel, displayName = "Chai xăng nhỏ", shortTag = "XĂNG", category = LootCategory.Fuel, minTier = ChestTier.Wood, weight = 17f, weightKg = 1.4f, color = new Color(0.98f, 0.80f, 0.18f), fuel = 18f },
            new LootItemDefinition { id = LootItemId.FuelCan, displayName = "Can xăng", shortTag = "CAN", category = LootCategory.Fuel, minTier = ChestTier.Bronze, weight = 14f, weightKg = 3.2f, color = new Color(0.92f, 0.22f, 0.16f), fuel = 36f },
            new LootItemDefinition { id = LootItemId.FuelDrum, displayName = "Thùng xăng lớn", shortTag = "THÙNG", category = LootCategory.Fuel, minTier = ChestTier.Silver, weight = 7f, weightKg = 5.5f, color = new Color(0.82f, 0.14f, 0.10f), fuel = 60f },

            // Y tế
            new LootItemDefinition { id = LootItemId.Bandage, displayName = "Băng gạc", shortTag = "BĂNG", category = LootCategory.Medical, minTier = ChestTier.Wood, weight = 10f, weightKg = 0.2f, color = new Color(0.92f, 0.92f, 0.95f), health = 22f },
            new LootItemDefinition { id = LootItemId.Medkit, displayName = "Bộ sơ cứu", shortTag = "Y TẾ", category = LootCategory.Medical, minTier = ChestTier.Bronze, weight = 7f, weightKg = 1.1f, color = new Color(0.28f, 0.86f, 0.42f), health = 48f },

            // Sửa xe
            new LootItemDefinition { id = LootItemId.Wrench, displayName = "Cờ-lê", shortTag = "C.LÊ", category = LootCategory.Repair, minTier = ChestTier.Wood, weight = 9f, weightKg = 1.5f, color = new Color(0.68f, 0.72f, 0.78f), repair = 24f },
            new LootItemDefinition { id = LootItemId.RepairKit, displayName = "Bộ sửa xe", shortTag = "SỬA", category = LootCategory.Repair, minTier = ChestTier.Bronze, weight = 8f, weightKg = 2.8f, color = new Color(0.32f, 0.56f, 0.96f), repair = 52f },

            // Đạn dược
            new LootItemDefinition { id = LootItemId.AmmoBox, displayName = "Hộp đạn", shortTag = "ĐẠN", category = LootCategory.Ammo, minTier = ChestTier.Wood, weight = 14f, weightKg = 0.5f, color = new Color(0.88f, 0.72f, 0.24f), ammoAmount = 16 },

            // Súng (kiểu Duckov)
            new LootItemDefinition { id = LootItemId.ShotgunWeapon, displayName = "Súng Shotgun", shortTag = "S.GUN", category = LootCategory.Weapon, minTier = ChestTier.Bronze, weight = 6f, weightKg = 3.4f, color = new Color(0.85f, 0.42f, 0.16f) },
            new LootItemDefinition { id = LootItemId.RifleWeapon, displayName = "Súng trường", shortTag = "RIFLE", category = LootCategory.Weapon, minTier = ChestTier.Silver, weight = 5f, weightKg = 3.0f, color = new Color(0.45f, 0.58f, 0.78f) },

            // Nguyên liệu nâng cấp xe (kiểu Duckov)
            new LootItemDefinition { id = LootItemId.ScrapMetal, displayName = "Phế liệu", shortTag = "THÉP", category = LootCategory.Material, minTier = ChestTier.Wood, weight = 18f, weightKg = 0.8f, color = new Color(0.56f, 0.60f, 0.66f) },
            new LootItemDefinition { id = LootItemId.Bolts, displayName = "Bu-lông", shortTag = "ỐC", category = LootCategory.Material, minTier = ChestTier.Wood, weight = 16f, weightKg = 0.4f, color = new Color(0.76f, 0.68f, 0.50f) },
            new LootItemDefinition { id = LootItemId.Circuit, displayName = "Mạch điện", shortTag = "MẠCH", category = LootCategory.Material, minTier = ChestTier.Bronze, weight = 11f, weightKg = 0.3f, color = new Color(0.24f, 0.82f, 0.64f) },

            // Tinh thạch nâng cấp xe theo cấp (rơi từ quái vật)
            new LootItemDefinition { id = LootItemId.UpgradeCrystal, displayName = "Tinh thạch Lv1", shortTag = "TT LV1", category = LootCategory.Special, minTier = ChestTier.Gold, weight = 0f, weightKg = 0.2f, color = new Color(0.22f, 0.90f, 1.0f) },
            new LootItemDefinition { id = LootItemId.UpgradeCrystalLv2, displayName = "Tinh thạch Lv2", shortTag = "TT LV2", category = LootCategory.Special, minTier = ChestTier.Gold, weight = 0f, weightKg = 0.2f, color = new Color(0.28f, 0.95f, 0.45f) },
            new LootItemDefinition { id = LootItemId.UpgradeCrystalLv3, displayName = "Tinh thạch Lv3", shortTag = "TT LV3", category = LootCategory.Special, minTier = ChestTier.Gold, weight = 0f, weightKg = 0.2f, color = new Color(1.0f, 0.84f, 0.22f) },
            new LootItemDefinition { id = LootItemId.UpgradeCrystalLv4, displayName = "Tinh thạch Lv4", shortTag = "TT LV4", category = LootCategory.Special, minTier = ChestTier.Gold, weight = 0f, weightKg = 0.2f, color = new Color(1.0f, 0.48f, 0.16f) },
            new LootItemDefinition { id = LootItemId.UpgradeCrystalLv5, displayName = "Tinh thạch Lv5", shortTag = "TT LV5", category = LootCategory.Special, minTier = ChestTier.Gold, weight = 0f, weightKg = 0.2f, color = new Color(0.80f, 0.30f, 1.0f) },

            // Hiếm / Nâng cấp / Đặc biệt
            new LootItemDefinition { id = LootItemId.ExtraTank, displayName = "Bình xăng phụ", shortTag = "B.PHỤ", category = LootCategory.Upgrade, minTier = ChestTier.Silver, weight = 4f, weightKg = 2.5f, color = new Color(1.00f, 0.62f, 0.08f), maxFuelBonus = 15f, fuel = 20f },
            new LootItemDefinition { id = LootItemId.TurboSpark, displayName = "Bugi độ", shortTag = "TURBO", category = LootCategory.Upgrade, minTier = ChestTier.Silver, weight = 4f, weightKg = 0.8f, color = new Color(1.00f, 0.86f, 0.22f), speedBonus = 1.5f },
            new LootItemDefinition { id = LootItemId.FogRepulsor, displayName = "Máy đẩy sương mù", shortTag = "SƯƠNG", category = LootCategory.Special, minTier = ChestTier.Gold, weight = 6f, weightKg = 2.2f, color = new Color(0.38f, 0.92f, 1.00f), pushFogBack = 28f }
        };

        public static string GetTierDisplayName(ChestTier tier)
        {
            switch (tier)
            {
                case ChestTier.Wood: return "Rương Gỗ";
                case ChestTier.Bronze: return "Rương Đồng";
                case ChestTier.Silver: return "Rương Bạc";
                case ChestTier.Gold: return "Rương Vàng";
                default: return "Rương";
            }
        }

        public static Color GetTierColor(ChestTier tier)
        {
            switch (tier)
            {
                case ChestTier.Wood: return new Color(0.58f, 0.36f, 0.18f);
                case ChestTier.Bronze: return new Color(0.80f, 0.49f, 0.22f);
                case ChestTier.Silver: return new Color(0.76f, 0.82f, 0.88f);
                case ChestTier.Gold: return new Color(1.00f, 0.82f, 0.18f);
                default: return Color.white;
            }
        }

        public static Color GetTierTrimColor(ChestTier tier)
        {
            switch (tier)
            {
                case ChestTier.Wood: return new Color(0.32f, 0.20f, 0.10f);
                case ChestTier.Bronze: return new Color(0.46f, 0.26f, 0.10f);
                case ChestTier.Silver: return new Color(0.45f, 0.52f, 0.62f);
                case ChestTier.Gold: return new Color(1.00f, 0.96f, 0.62f);
                default: return Color.gray;
            }
        }

        public static ChestTier RollTier(float distanceMeters)
        {
            float progress = Mathf.Clamp01(distanceMeters / 2500f);
            float roll = Random.value;

            float goldChance = Mathf.Lerp(0.05f, 0.18f, progress);
            float silverChance = Mathf.Lerp(0.16f, 0.30f, progress);
            float bronzeChance = Mathf.Lerp(0.28f, 0.30f, progress);

            if (roll < goldChance) return ChestTier.Gold;
            if (roll < goldChance + silverChance) return ChestTier.Silver;
            if (roll < goldChance + silverChance + bronzeChance) return ChestTier.Bronze;
            return ChestTier.Wood;
        }

        public static int GetDropCount(ChestTier tier)
        {
            switch (tier)
            {
                case ChestTier.Wood: return Random.Range(2, 4);     // 2-3 món
                case ChestTier.Bronze: return Random.Range(3, 5);   // 3-4 món
                case ChestTier.Silver: return Random.Range(4, 7);   // 4-6 món
                case ChestTier.Gold: return Random.Range(5, 9);     // 5-8 món
                default: return 2;
            }
        }

        public static List<LootItemDefinition> RollItems(ChestTier tier)
        {
            int count = GetDropCount(tier);
            List<LootItemDefinition> result = new List<LootItemDefinition>(count);

            for (int i = 0; i < count; i++)
            {
                bool forceHigh = (tier == ChestTier.Gold && i == 0);
                result.Add(RollSingleItem(tier, forceHigh));
            }

            return result;
        }

        public static LootItemId GetCrystalIdForLevel(int level)
        {
            switch (level)
            {
                case 1: return LootItemId.UpgradeCrystal;
                case 2: return LootItemId.UpgradeCrystalLv2;
                case 3: return LootItemId.UpgradeCrystalLv3;
                case 4: return LootItemId.UpgradeCrystalLv4;
                default: return LootItemId.UpgradeCrystalLv5;
            }
        }

        public static int GetCrystalLevel(LootItemId id)
        {
            switch (id)
            {
                case LootItemId.UpgradeCrystal: return 1;
                case LootItemId.UpgradeCrystalLv2: return 2;
                case LootItemId.UpgradeCrystalLv3: return 3;
                case LootItemId.UpgradeCrystalLv4: return 4;
                case LootItemId.UpgradeCrystalLv5: return 5;
                default: return 0;
            }
        }

        public static Color GetCrystalColorForLevel(int level)
        {
            switch (level)
            {
                case 1: return new Color(0.22f, 0.90f, 1.0f);
                case 2: return new Color(0.28f, 0.95f, 0.45f);
                case 3: return new Color(1.0f, 0.84f, 0.22f);
                case 4: return new Color(1.0f, 0.48f, 0.16f);
                case 5: return new Color(0.80f, 0.30f, 1.0f);
                default: return new Color(0.18f, 0.20f, 0.22f);
            }
        }

        public static bool TryGetItemById(LootItemId id, out LootItemDefinition def)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].id == id)
                {
                    def = Catalog[i];
                    return true;
                }
            }
            def = default;
            return false;
        }

        private static LootItemDefinition RollSingleItem(ChestTier tier, bool forceHighTier)
        {
            List<LootItemDefinition> pool = new List<LootItemDefinition>();
            float totalWeight = 0f;

            for (int i = 0; i < Catalog.Length; i++)
            {
                LootItemDefinition item = Catalog[i];
                if (item.minTier > tier) continue;
                if (forceHighTier && item.minTier < ChestTier.Silver) continue;

                float w = item.weight;
                if (tier >= ChestTier.Silver && item.minTier >= ChestTier.Bronze) w *= 1.5f;
                if (tier == ChestTier.Gold && item.minTier >= ChestTier.Silver) w *= 2.0f;

                pool.Add(item);
                totalWeight += w;
            }

            if (pool.Count == 0) return Catalog[0];

            float pick = Random.Range(0f, totalWeight);
            float accum = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                LootItemDefinition item = pool[i];
                float w = item.weight;
                if (tier >= ChestTier.Silver && item.minTier >= ChestTier.Bronze) w *= 1.5f;
                if (tier == ChestTier.Gold && item.minTier >= ChestTier.Silver) w *= 2.0f;

                accum += w;
                if (pick <= accum) return item;
            }

            return pool[pool.Count - 1];
        }
    }
}
