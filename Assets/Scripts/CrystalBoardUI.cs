using UnityEngine;
using UnityEngine.UI;

namespace HighwayFog3D
{
    public class CrystalBoardUI : MonoBehaviour
    {
        public bool IsOpen => overlayRoot != null && overlayRoot.activeSelf;

        private Inventory inventory;
        private CarFortressVisuals fortressVisuals;
        private SurvivalStats stats;
        private Font uiFont;

        private GameObject overlayRoot;
        private Text levelText;
        private Text tierText;
        private Text neededText;
        private Text bagCrystalsText;
        private Image crystalSwatch;
        private Button insertBtn;
        private Text insertBtnLabel;

        public void Initialize(Inventory inv, CarFortressVisuals fv, SurvivalStats survivalStats)
        {
            inventory = inv;
            fortressVisuals = fv;
            stats = survivalStats;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            EnsureUI();
            overlayRoot.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        public void Refresh()
        {
            if (overlayRoot == null || !overlayRoot.activeSelf || fortressVisuals == null) return;

            int curLvl = fortressVisuals.carLevel;
            int maxLvl = CarFortressVisuals.MaxCarLevel;
            bool isMax = curLvl >= maxLvl;

            levelText.text = $"CẤP XE HIỆN TẠI: Lv{curLvl} / Lv{maxLvl}";
            tierText.text = fortressVisuals.GetFortressTierName();

            if (isMax)
            {
                neededText.text = "Xe đã đạt cấp tối đa!";
                crystalSwatch.color = LootTable.GetCrystalColorForLevel(maxLvl);
                insertBtn.interactable = false;
                insertBtnLabel.text = "ĐÃ TỐI ĐA";
            }
            else
            {
                int nextLvl = curLvl + 1;
                LootItemId neededId = LootTable.GetCrystalIdForLevel(nextLvl);
                int owned = inventory != null ? inventory.CountItem(neededId) : 0;
                bool canInsert = owned > 0;

                neededText.text = $"Cần: Tinh thạch Lv{nextLvl}   (Trong Balo: {owned})";
                crystalSwatch.color = LootTable.GetCrystalColorForLevel(nextLvl);
                insertBtn.interactable = canInsert;
                insertBtn.GetComponent<Image>().color = canInsert
                    ? LootTable.GetCrystalColorForLevel(nextLvl) * 0.72f
                    : new Color(0.28f, 0.30f, 0.34f);
                insertBtnLabel.text = canInsert ? $"ĐẶT TINH THẠCH LV{nextLvl}" : $"THIẾU TINH THẠCH LV{nextLvl}";
            }

            string bagSummary = "Tinh thạch trong Balo:\n";
            for (int lv = 1; lv <= maxLvl; lv++)
            {
                int count = inventory != null ? inventory.CountItem(LootTable.GetCrystalIdForLevel(lv)) : 0;
                bagSummary += $"  Lv{lv}: {count}";
                if (lv == 3) bagSummary += "\n";
            }
            bagCrystalsText.text = bagSummary;
        }

        private void OnInsertClicked()
        {
            if (fortressVisuals == null) return;
            fortressVisuals.TryInsertNextCrystal(inventory, stats, out string msg);
            if (stats != null) stats.ShowToast(msg);
            Refresh();
        }

        private void EnsureUI()
        {
            if (overlayRoot != null) return;

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject cObj = new GameObject("CrystalBoardCanvas");
                canvas = cObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                cObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cObj.AddComponent<GraphicRaycaster>();
            }

            overlayRoot = new GameObject("CrystalBoardOverlay");
            overlayRoot.transform.SetParent(canvas.transform, false);
            RectTransform rt = overlayRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(420f, 310f);
            overlayRoot.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.13f, 0.94f);

            MakeText(overlayRoot.transform, "Title", "BẢNG ĐẶT TINH THẠCH (TRÊN XE)", 18, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.89f), new Vector2(390f, 32f), new Color(0.98f, 0.82f, 0.34f), FontStyle.Bold);

            levelText = MakeText(overlayRoot.transform, "LevelText", "CẤP XE: Lv0 / Lv5", 16, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.76f), new Vector2(380f, 26f), Color.white, FontStyle.Bold);
            tierText = MakeText(overlayRoot.transform, "TierText", "Xe Bình Thường", 13, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.67f), new Vector2(380f, 22f), new Color(0.60f, 0.88f, 1f), FontStyle.Normal);

            // Recessed crystal socket preview
            GameObject slotObj = new GameObject("CrystalSwatch");
            slotObj.transform.SetParent(overlayRoot.transform, false);
            RectTransform sRt = slotObj.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.52f);
            sRt.anchorMax = new Vector2(0.5f, 0.52f);
            sRt.sizeDelta = new Vector2(44f, 44f);
            sRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            crystalSwatch = slotObj.AddComponent<Image>();

            neededText = MakeText(overlayRoot.transform, "NeededText", "", 14, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.37f), new Vector2(380f, 24f), new Color(0.94f, 0.96f, 0.98f), FontStyle.Bold);

            bagCrystalsText = MakeText(overlayRoot.transform, "BagCrystals", "", 13, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.24f), new Vector2(380f, 44f), new Color(0.80f, 0.86f, 0.92f), FontStyle.Normal);

            insertBtn = MakeButton(overlayRoot.transform, "InsertBtn", "ĐẶT TINH THẠCH",
                new Vector2(0.38f, 0.09f), new Vector2(210f, 36f), new Color(0.20f, 0.66f, 0.40f), out insertBtnLabel);
            insertBtn.onClick.AddListener(OnInsertClicked);

            Button closeBtn = MakeButton(overlayRoot.transform, "CloseBtn", "Đóng [T]",
                new Vector2(0.79f, 0.09f), new Vector2(105f, 36f), new Color(0.45f, 0.26f, 0.24f), out _);
            closeBtn.onClick.AddListener(Close);

            overlayRoot.SetActive(false);
        }

        private Text MakeText(Transform parent, string name, string content, int size, TextAnchor align, Vector2 anchor, Vector2 sizeDelta, Color color, FontStyle style)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = sizeDelta;
            Text t = go.AddComponent<Text>();
            t.font = uiFont;
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, Color bg, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = bg;
            Button b = go.AddComponent<Button>();
            labelText = MakeText(go.transform, "Label", label, 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), size, Color.white, FontStyle.Bold);
            return b;
        }
    }
}
