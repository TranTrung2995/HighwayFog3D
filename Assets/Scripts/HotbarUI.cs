using UnityEngine;
using UnityEngine.UI;

namespace HighwayFog3D
{
    public class HotbarUI : MonoBehaviour
    {
        public const int SlotCount = 4;

        private struct SlotBinding
        {
            public bool assigned;
            public LootItemId itemId;
        }

        private readonly SlotBinding[] bindings = new SlotBinding[SlotCount];
        private Inventory inventory;
        private SurvivalStats stats;
        private FogWall fogWall;
        private Font uiFont;

        private GameObject barRoot;
        private readonly Image[] slotBorderImages = new Image[SlotCount];
        private readonly Image[] slotInnerImages = new Image[SlotCount];
        private readonly Image[] slotStripeImages = new Image[SlotCount];
        private readonly Text[] slotTagTexts = new Text[SlotCount];
        private readonly Text[] slotCountTexts = new Text[SlotCount];

        public void Initialize(Inventory inv, SurvivalStats survivalStats, FogWall wall)
        {
            inventory = inv;
            stats = survivalStats;
            fogWall = wall;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Default Duckov-style quick slots
            AssignSlot(0, LootItemId.WaterBottle, false);
            AssignSlot(1, LootItemId.Bread, false);
            AssignSlot(2, LootItemId.Bandage, false);
            AssignSlot(3, LootItemId.AmmoBox, false);

            EnsureUIExists();

            if (inventory != null)
            {
                inventory.OnInventoryChanged -= Refresh;
                inventory.OnInventoryChanged += Refresh;
            }

            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= Refresh;
            }
        }

        public void AssignSlot(int slotIndex, LootItemId itemId, bool showToast = true)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount) return;
            bindings[slotIndex].assigned = true;
            bindings[slotIndex].itemId = itemId;

            if (showToast && stats != null && LootTable.TryGetItemById(itemId, out LootItemDefinition def))
            {
                stats.ShowToast($"Đã gắn {def.displayName} vào phím [{slotIndex + 1}]");
            }

            Refresh();
        }

        public void TriggerSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount || inventory == null) return;
            if (!bindings[slotIndex].assigned) return;

            LootItemId id = bindings[slotIndex].itemId;
            for (int i = 0; i < inventory.slots.Count; i++)
            {
                if (inventory.slots[i].item.id == id)
                {
                    inventory.UseItem(i, stats, fogWall);
                    return;
                }
            }

            if (stats != null && LootTable.TryGetItemById(id, out LootItemDefinition def))
            {
                stats.ShowToast($"Không có {def.displayName} trong balo!");
            }
        }

        private void EnsureUIExists()
        {
            if (barRoot != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            barRoot = new GameObject("HotbarPanel");
            barRoot.transform.SetParent(canvas.transform, false);
            RectTransform rt = barRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 44f);
            rt.sizeDelta = new Vector2(316f, 80f);
            barRoot.AddComponent<Image>().color = new Color(0.11f, 0.14f, 0.18f, 0.80f);

            for (int i = 0; i < SlotCount; i++)
            {
                int idx = i;
                float x = 14f + i * 74f;

                GameObject slotObj = new GameObject($"HotbarSlot_{i + 1}");
                slotObj.transform.SetParent(barRoot.transform, false);
                RectTransform sRt = slotObj.AddComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0f, 0.5f);
                sRt.anchorMax = new Vector2(0f, 0.5f);
                sRt.pivot = new Vector2(0f, 0.5f);
                sRt.anchoredPosition = new Vector2(x, 0f);
                sRt.sizeDelta = new Vector2(66f, 66f);

                Image borderImg = slotObj.AddComponent<Image>();
                borderImg.color = new Color(0.32f, 0.38f, 0.46f, 0.90f);
                slotBorderImages[i] = borderImg;

                Button btn = slotObj.AddComponent<Button>();
                btn.onClick.AddListener(() => TriggerSlot(idx));

                GameObject inner = new GameObject("Inner");
                inner.transform.SetParent(slotObj.transform, false);
                RectTransform iRt = inner.AddComponent<RectTransform>();
                iRt.anchorMin = Vector2.zero;
                iRt.anchorMax = Vector2.one;
                iRt.offsetMin = new Vector2(2f, 2f);
                iRt.offsetMax = new Vector2(-2f, -2f);
                Image innerImg = inner.AddComponent<Image>();
                innerImg.color = new Color(0.08f, 0.10f, 0.13f, 0.92f);
                slotInnerImages[i] = innerImg;

                GameObject stripe = new GameObject("Stripe");
                stripe.transform.SetParent(inner.transform, false);
                RectTransform stRt = stripe.AddComponent<RectTransform>();
                stRt.anchorMin = new Vector2(0f, 1f);
                stRt.anchorMax = new Vector2(1f, 1f);
                stRt.pivot = new Vector2(0.5f, 1f);
                stRt.anchoredPosition = Vector2.zero;
                stRt.sizeDelta = new Vector2(0f, 5f);
                Image stripeImg = stripe.AddComponent<Image>();
                stripeImg.color = Color.clear;
                slotStripeImages[i] = stripeImg;

                // Key number badge in top-left
                CreateText(inner.transform, "Key", (i + 1).ToString(), 11, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4f, -3f), new Vector2(18f, 16f), Color.white, FontStyle.Bold);

                // Item short tag in center
                slotTagTexts[i] = CreateText(inner.transform, "Tag", "-", 12, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -1f), new Vector2(58f, 26f), Color.white, FontStyle.Bold);

                // Live count in bottom-right
                slotCountTexts[i] = CreateText(inner.transform, "Count", "", 11, TextAnchor.LowerRight,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(36f, 16f), new Color(1f, 0.95f, 0.55f), FontStyle.Bold);
            }
        }

        public void Refresh()
        {
            if (barRoot == null) return;

            for (int i = 0; i < SlotCount; i++)
            {
                if (!bindings[i].assigned || !LootTable.TryGetItemById(bindings[i].itemId, out LootItemDefinition def))
                {
                    slotStripeImages[i].color = Color.clear;
                    slotInnerImages[i].color = new Color(0.08f, 0.10f, 0.13f, 0.90f);
                    slotTagTexts[i].text = "-";
                    slotTagTexts[i].color = new Color(0.5f, 0.55f, 0.6f);
                    slotCountTexts[i].text = "";
                    continue;
                }

                int count = inventory != null ? inventory.CountItem(def.id) : 0;
                bool hasAny = count > 0;
                float dim = hasAny ? 0.55f : 0.20f;

                slotStripeImages[i].color = hasAny ? def.color : new Color(def.color.r, def.color.g, def.color.b, 0.35f);
                slotInnerImages[i].color = new Color(def.color.r * dim, def.color.g * dim, def.color.b * dim, 0.92f);
                slotTagTexts[i].text = def.shortTag;
                slotTagTexts[i].color = hasAny ? Color.white : new Color(0.65f, 0.68f, 0.72f);
                slotCountTexts[i].text = $"x{count}";
                slotCountTexts[i].color = hasAny ? new Color(1f, 0.95f, 0.55f) : new Color(0.65f, 0.42f, 0.42f);
            }
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, FontStyle style)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.fontStyle = style;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }
    }
}
