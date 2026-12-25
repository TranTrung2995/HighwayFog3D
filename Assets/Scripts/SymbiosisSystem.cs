using System;
using UnityEngine;

namespace HighwayFog3D
{
    public class SymbiosisSystem : MonoBehaviour
    {
        public const int MaxEvolutionTier = 7;

        [Header("SSS Symbiosis Progress")]
        public int evolutionTier = 1;
        public int currentEvoPoints = 0;

        // EVO points needed to reach tier 2..7
        private static readonly int[] TierThresholds = { 0, 40, 100, 180, 290, 440, 650 };

        private static readonly string[] TierNames =
        {
            "",
            "Cấp 1: Xe Thô Sơ",
            "Cấp 2: Xe Bọc Thép",
            "Cấp 3: Chiến Xa Pháo Tháp",
            "Cấp 4: Thiết Giáp Mạt Thế",
            "Cấp 5: Pháo Đài Cơ Giới",
            "Cấp 6: Chiến Xa Hủy Diệt (SS)",
            "Cấp 7: Chiến Xa Thần Thoại Tinh Không (SSS)"
        };

        public event Action OnSymbiosisChanged;

        public string CurrentTierName => TierNames[Mathf.Clamp(evolutionTier, 1, MaxEvolutionTier)];
        public int NextTierThreshold => evolutionTier >= MaxEvolutionTier ? TierThresholds[MaxEvolutionTier - 1] : TierThresholds[evolutionTier];

        // Human-Vehicle Symbiosis Feedback Bonuses
        public float BonusMaxHealth => (evolutionTier - 1) * 25f;
        public float BonusWalkSpeed => (evolutionTier - 1) * 0.7f;
        public float DamageMultiplier => 1f + (evolutionTier - 1) * 0.18f;
        public bool HasAutoRepairSkill => evolutionTier >= 2;
        public bool HasTurretSkill => evolutionTier >= 3;
        public bool HasFortressShieldSkill => evolutionTier >= 5;
        public bool HasStarlightNovaSkill => evolutionTier >= 7;

        public void ResetProgress()
        {
            evolutionTier = 1;
            currentEvoPoints = 0;
            OnSymbiosisChanged?.Invoke();
        }

        public static int GetFusionValue(LootItemDefinition item)
        {
            switch (item.category)
            {
                case LootCategory.Weapon: return 45;
                case LootCategory.Upgrade: return 60;
                case LootCategory.Special: return 75;
                case LootCategory.Material:
                    if (item.id == LootItemId.Circuit) return 22;
                    if (item.id == LootItemId.Bolts) return 14;
                    return 16;
                case LootCategory.Repair: return 18;
                case LootCategory.Fuel: return 15;
                case LootCategory.Medical: return 16;
                case LootCategory.Ammo: return 12;
                default: return 10;
            }
        }

        public void FuseItem(LootItemDefinition item, SurvivalStats stats, CarFortressVisuals visuals)
        {
            int gained = GetFusionValue(item);
            currentEvoPoints += gained;

            int oldTier = evolutionTier;
            while (evolutionTier < MaxEvolutionTier && currentEvoPoints >= TierThresholds[evolutionTier])
            {
                evolutionTier++;
            }

            if (stats != null)
            {
                if (evolutionTier > oldTier)
                {
                    // Symbiosis attribute feedback!
                    stats.maxHealth = 100f + BonusMaxHealth;
                    stats.health = stats.maxHealth;
                    stats.maxDurability += 30f * (evolutionTier - oldTier);
                    stats.durability = stats.maxDurability;
                    stats.carSpeedBonus += 1.5f * (evolutionTier - oldTier);
                    stats.ShowToast($"[Cộng Sinh SSS] TIẾN HÓA -> {CurrentTierName}!");
                }
                else
                {
                    stats.ShowToast($"[Hợp Thành Vô Hạn] +{gained} EVO từ {item.displayName}");
                }
            }

            if (visuals != null)
            {
                visuals.RefreshVisuals();
            }

            OnSymbiosisChanged?.Invoke();
        }

        public void TickPassiveSkills(float dt, SurvivalStats stats)
        {
            if (stats == null) return;
            if (HasAutoRepairSkill && stats.durability < stats.maxDurability)
            {
                stats.durability = Mathf.Min(stats.maxDurability, stats.durability + (1.2f * evolutionTier) * dt);
            }
        }

        public string GetUnlockedSkillsSummary()
        {
            string s = "";
            if (HasAutoRepairSkill) s += "• Tự sửa chữa cơ giới\n";
            if (HasTurretSkill) s += "• Tháp pháo nóc tự động\n";
            if (HasFortressShieldSkill) s += "• Khiên năng lượng Pháo Đài\n";
            if (HasStarlightNovaSkill) s += "• Thần Thoại Tinh Không (SSS)\n";
            if (string.IsNullOrEmpty(s)) s = "Dung hợp đồ để thức tỉnh kỹ năng S–SSS!";
            return s.TrimEnd('\n');
        }
    }
}
