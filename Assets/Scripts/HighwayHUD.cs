using UnityEngine;
using UnityEngine.UI;

namespace HighwayFog3D
{
    public class HighwayHUD : MonoBehaviour
    {
        [Header("Stat Bars")]
        public Image healthFill;
        public Image hungerFill;
        public Image thirstFill;
        public Image fuelFill;
        public Image durabilityFill;

        [Header("Texts")]
        public Text speedText;
        public Text distanceText;
        public Text fogDistanceText;
        public Text modeText;
        public Text promptText;
        public Text toastText;
        public Text chestsText;

        [Header("Game Over")]
        public GameObject gameOverPanel;
        public Text gameOverSummaryText;

        private float toastTimer;

        public void ShowToast(string message)
        {
            if (toastText == null) return;
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastTimer = 3.0f;
        }

        public void UpdateHUD(SurvivalStats stats, CarController car, float fogDistance, bool isDriving, string prompt, int bagItemCount = 0)
        {
            if (healthFill != null) healthFill.fillAmount = stats.health / Mathf.Max(1f, stats.maxHealth);
            if (hungerFill != null) hungerFill.fillAmount = stats.hunger / Mathf.Max(1f, stats.maxHunger);
            if (thirstFill != null) thirstFill.fillAmount = stats.thirst / Mathf.Max(1f, stats.maxThirst);
            if (fuelFill != null) fuelFill.fillAmount = stats.fuel / Mathf.Max(1f, stats.maxFuel);
            if (durabilityFill != null) durabilityFill.fillAmount = stats.durability / Mathf.Max(1f, stats.maxDurability);

            if (speedText != null)
            {
                string buffTag = stats.HasSpeedBuff ? " ⚡" : "";
                speedText.text = isDriving ? $"{Mathf.RoundToInt(car.SpeedKmh)} km/h{buffTag}" : $"{stats.GetWeaponDisplayName()} | Đạn: {stats.ammo}{buffTag}";
            }
            if (distanceText != null)
            {
                distanceText.text = $"Quãng đường: {Mathf.RoundToInt(stats.distanceTraveled)} m";
            }
            if (chestsText != null)
            {
                chestsText.text = $"Rương: {stats.chestsOpened} | Đồ đã nhặt: {stats.itemsPickedUp}";
            }
            if (fogDistanceText != null)
            {
                if (fogDistance >= 900f)
                {
                    fogDistanceText.text = "Sương mù: TẮT";
                    fogDistanceText.color = new Color(0.70f, 0.88f, 0.72f);
                }
                else
                {
                    int dist = Mathf.RoundToInt(fogDistance);
                    fogDistanceText.text = dist <= 0 ? "TRONG SƯƠNG MÙ!" : $"Sương mù cách: {dist} m";
                    fogDistanceText.color = dist <= 18 ? new Color(1f, 0.35f, 0.3f) :
                                            dist <= 35 ? new Color(1f, 0.85f, 0.3f) :
                                            new Color(0.85f, 0.92f, 1f);
                }
            }
            if (modeText != null)
            {
                modeText.text = isDriving
                    ? $"WASD: Lái | Shift: Boost | [E]: Xuống | [Tab]: Balo ({bagItemCount}) | [G]: Cốp & Nâng cấp"
                    : $"WASD: Đi | Chuột trái: Bắn | [X]: Đổi súng | [E]: Rương/Lên xe | [Tab]: Balo ({bagItemCount})";
            }

            if (promptText != null)
            {
                bool hasPrompt = !string.IsNullOrEmpty(prompt);
                promptText.gameObject.SetActive(hasPrompt);
                if (hasPrompt) promptText.text = prompt;
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastText != null)
                {
                    toastText.gameObject.SetActive(false);
                }
            }
        }

        public void ShowGameOver(SurvivalStats stats)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (gameOverSummaryText != null)
            {
                gameOverSummaryText.text =
                    $"Quãng đường: {Mathf.RoundToInt(stats.distanceTraveled)} m\n" +
                    $"Rương đã mở: {stats.chestsOpened} | Đồ đã nhặt: {stats.itemsPickedUp}";
            }
        }

        public void HideGameOver()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }
    }
}
