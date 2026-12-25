using UnityEngine;

namespace HighwayFog3D
{
    public enum CabinStationType
    {
        Bed,
        Kitchen,
        Desk,
        Toilet,
        Shower
    }

    public class CabinStation : MonoBehaviour
    {
        public CabinStationType stationType;
        public float interactRadius = 1.25f;
        public float cooldownSeconds = 10f;

        private float cooldownTimer;

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        }

        public string GetPrompt()
        {
            if (cooldownTimer > 0f)
            {
                return $"[{GetStationName()}] Đang hồi ({Mathf.CeilToInt(cooldownTimer)}s)";
            }

            switch (stationType)
            {
                case CabinStationType.Bed: return "[E] Ngủ trên giường (+45 HP)";
                case CabinStationType.Kitchen: return "[E] Nấu ăn ở nhà bếp (+40 Đói, +25 Nước, +15 HP)";
                case CabinStationType.Desk: return "[E] Dùng bàn chế tạo & nâng cấp";
                case CabinStationType.Toilet: return "[E] Dùng nhà vệ sinh (Thư giãn +15 HP)";
                case CabinStationType.Shower: return "[E] Tắm nước sạch (+30 HP, +30 Nước)";
                default: return "[E] Sử dụng";
            }
        }

        public string GetStationName()
        {
            switch (stationType)
            {
                case CabinStationType.Bed: return "Giường ngủ";
                case CabinStationType.Kitchen: return "Nhà bếp";
                case CabinStationType.Desk: return "Bàn làm việc";
                case CabinStationType.Toilet: return "Nhà vệ sinh";
                case CabinStationType.Shower: return "Nhà tắm";
                default: return "Đồ dùng";
            }
        }

        public void Use(SurvivalStats stats, InventoryUI inventoryUI)
        {
            if (cooldownTimer > 0f)
            {
                if (stats != null) stats.ShowToast($"{GetStationName()} đang hồi, chờ {Mathf.CeilToInt(cooldownTimer)}s.");
                return;
            }

            switch (stationType)
            {
                case CabinStationType.Bed:
                    cooldownTimer = 10f;
                    if (stats != null)
                    {
                        stats.health = Mathf.Min(stats.maxHealth, stats.health + 45f);
                        stats.ShowToast("Bạn đã ngủ một giấc trên giường! +45 HP.");
                    }
                    break;

                case CabinStationType.Kitchen:
                    cooldownTimer = 10f;
                    if (stats != null)
                    {
                        stats.hunger = Mathf.Min(stats.maxHunger, stats.hunger + 40f);
                        stats.thirst = Mathf.Min(stats.maxThirst, stats.thirst + 25f);
                        stats.health = Mathf.Min(stats.maxHealth, stats.health + 15f);
                        stats.ShowToast("Đã nấu ăn ở nhà bếp! +40 Đói, +25 Nước, +15 HP.");
                    }
                    break;

                case CabinStationType.Desk:
                    if (inventoryUI != null)
                    {
                        inventoryUI.OpenBackpackOnly();
                        if (stats != null) stats.ShowToast("Đang dùng Bàn làm việc (Nâng cấp & Chế tạo).");
                    }
                    break;

                case CabinStationType.Toilet:
                    cooldownTimer = 12f;
                    if (stats != null)
                    {
                        stats.health = Mathf.Min(stats.maxHealth, stats.health + 15f);
                        stats.ShowToast("Đã dùng nhà vệ sinh — thấy thoải mái hơn! +15 HP.");
                    }
                    break;

                case CabinStationType.Shower:
                    cooldownTimer = 12f;
                    if (stats != null)
                    {
                        stats.health = Mathf.Min(stats.maxHealth, stats.health + 30f);
                        stats.thirst = Mathf.Min(stats.maxThirst, stats.thirst + 30f);
                        stats.ShowToast("Đã tắm nước sạch ở nhà tắm! +30 HP, +30 Nước.");
                    }
                    break;
            }
        }
    }
}
