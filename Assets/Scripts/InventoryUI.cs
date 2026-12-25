using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HighwayFog3D
{
    public enum RightPanelMode
    {
        None,
        LootChest,
        CarTrunk,
        CarUpgrades,
        CarCrafting
    }

    public class InventoryUI : MonoBehaviour
    {
        public bool IsOpen => overlayRoot != null && overlayRoot.activeSelf;
        public RightPanelMode CurrentRightMode { get; private set; } = RightPanelMode.None;

        private const int GridColumns = 5;
        private const int TrunkVisibleSlots = 20;
        private const int LootMinSlots = 10;

        private Inventory inventory;
        private CarTrunk carTrunk;
        private CarUpgradeSystem upgradeSystem;
        private SymbiosisSystem symbiosisSystem;
        private CarFortressVisuals fortressVisuals;
        private SurvivalStats stats;
        private FogWall fogWall;
        private LootChest activeChest;
        private Font uiFont;

        private GameObject overlayRoot;
        private GameObject rightPanel;
        private Text backpackTitleText;
        private Text weightValueText;
        private Image weightFillBar;
        private Text selectedNameText;
        private Text selectedEffectText;
        private Button useButton;
        private Button fuseButton;
        private Button stashButton;
        private Button dropButton;
        private readonly Button[] bindButtons = new Button[HotbarUI.SlotCount];
        private HotbarUI hotbarUI;

        private Text rightTitleText;
        private Text rightSubtitleText;
        private Button rightPrimaryActionBtn;
        private Text rightPrimaryActionLabel;
        private Button tabTrunkBtn;
        private Button tabUpgradeBtn;
        private Button tabCraftBtn;
        private Text rightHintText;

        private Transform backpackGridRoot;
        private GameObject rightGridContainer;
        private Transform rightGridRoot;
        private GameObject upgradesContainer;
        private Transform upgradesListRoot;

        private readonly List<GameObject> backpackSlotObjects = new List<GameObject>();
        private readonly List<GameObject> rightSlotObjects = new List<GameObject>();
        private readonly List<GameObject> upgradeRowObjects = new List<GameObject>();

        private int selectedSlotIndex = -1;
        private Sprite solidSprite;

        public void Initialize(Inventory inv, CarTrunk trunk, CarUpgradeSystem upgrades, SurvivalStats survivalStats, FogWall wall, HotbarUI hotbar = null, SymbiosisSystem sym = null, CarFortressVisuals visuals = null)
        {
            inventory = inv;
            carTrunk = trunk;
            upgradeSystem = upgrades;
            symbiosisSystem = sym;
            fortressVisuals = visuals;
            stats = survivalStats;
            fogWall = wall;
            hotbarUI = hotbar;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureSolidSprite();
            EnsureUIExists();

            if (inventory != null)
            {
                inventory.OnInventoryChanged -= Refresh;
                inventory.OnInventoryChanged += Refresh;
            }
            if (carTrunk != null)
            {
                carTrunk.OnTrunkChanged -= Refresh;
                carTrunk.OnTrunkChanged += Refresh;
            }

            Close();
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.OnInventoryChanged -= Refresh;
            if (carTrunk != null) carTrunk.OnTrunkChanged -= Refresh;
        }

        public void ToggleBackpack()
        {
            if (IsOpen && (CurrentRightMode == RightPanelMode.None || CurrentRightMode == RightPanelMode.CarUpgrades || CurrentRightMode == RightPanelMode.CarCrafting)) Close();
            else OpenBackpackOnly();
        }

        public void ToggleCarTrunk()
        {
            if (IsOpen && CurrentRightMode == RightPanelMode.CarTrunk) Close();
            else OpenCarTrunk();
        }

        public void OpenBackpackOnly()
        {
            activeChest = null;
            CurrentRightMode = RightPanelMode.CarUpgrades;
            EnsureUIExists();
            overlayRoot.SetActive(true);
            Refresh();
        }

        public void OpenWithChest(LootChest chest)
        {
            activeChest = chest;
            CurrentRightMode = RightPanelMode.LootChest;
            EnsureUIExists();
            overlayRoot.SetActive(true);
            Refresh();
        }

        public void OpenCarTrunk()
        {
            activeChest = null;
            CurrentRightMode = RightPanelMode.CarTrunk;
            EnsureUIExists();
            overlayRoot.SetActive(true);
            Refresh();
        }

        public void OpenCarUpgrades()
        {
            activeChest = null;
            CurrentRightMode = RightPanelMode.CarUpgrades;
            EnsureUIExists();
            overlayRoot.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            activeChest = null;
            CurrentRightMode = RightPanelMode.None;
            selectedSlotIndex = -1;
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        private void EnsureSolidSprite()
        {
            if (solidSprite != null) return;
            Texture2D tex = new Texture2D(2, 2);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            solidSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        private void EnsureUIExists()
        {
            if (overlayRoot != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            overlayRoot = new GameObject("InventoryDualOverlay");
            overlayRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Color glassBg = new Color(0.11f, 0.14f, 0.18f, 0.86f);
            Color headerBg = new Color(0.16f, 0.21f, 0.26f, 0.78f);

            // ================= LEFT PANEL: BACKPACK =================
            GameObject bpPanel = CreatePanel(overlayRoot.transform, "BackpackPanel",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, -6f), new Vector2(404f, 520f), glassBg);

            GameObject bpHeader = CreateStretchPanel(bpPanel.transform, "BPHeader",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 44f), headerBg);
            backpackTitleText = CreateText(bpHeader.transform, "BPTitle", "Balo (0/20)", 18, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(210f, 30f), Color.white, FontStyle.Bold);

            Button sortBtn = CreateButton(bpHeader.transform, "SortButton", "Sắp xếp",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(96f, 28f),
                new Color(0.93f, 0.96f, 1.0f, 0.95f), new Color(0.10f, 0.14f, 0.18f), out _);
            sortBtn.onClick.AddListener(() => { if (inventory != null) inventory.Sort(); });

            GameObject bpGridObj = new GameObject("BackpackGrid");
            bpGridObj.transform.SetParent(bpPanel.transform, false);
            RectTransform bpGridRt = bpGridObj.AddComponent<RectTransform>();
            bpGridRt.anchorMin = new Vector2(0f, 1f);
            bpGridRt.anchorMax = new Vector2(1f, 1f);
            bpGridRt.pivot = new Vector2(0.5f, 1f);
            bpGridRt.anchoredPosition = new Vector2(0f, -54f);
            bpGridRt.sizeDelta = new Vector2(-24f, 308f);
            GridLayoutGroup bpGrid = bpGridObj.AddComponent<GridLayoutGroup>();
            bpGrid.cellSize = new Vector2(70f, 70f);
            bpGrid.spacing = new Vector2(7f, 7f);
            bpGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            bpGrid.constraintCount = GridColumns;
            bpGrid.childAlignment = TextAnchor.UpperLeft;
            backpackGridRoot = bpGridObj.transform;

            // Selected Item Detail Bar
            GameObject detailBar = CreateStretchPanel(bpPanel.transform, "DetailBar",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 52f), new Vector2(-24f, 92f), new Color(0.08f, 0.10f, 0.13f, 0.88f));
            detailBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            selectedNameText = CreateText(detailBar.transform, "SelName", "Chọn một món đồ trong balo", 15, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -18f), new Vector2(225f, 22f), new Color(1f, 0.92f, 0.45f), FontStyle.Bold);
            selectedEffectText = CreateText(detailBar.transform, "SelEffect", "Nhấn ô đồ để xem công dụng", 12, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(10f, 28f), new Vector2(215f, 40f), new Color(0.82f, 0.92f, 0.86f), FontStyle.Normal);

            useButton = CreateButton(detailBar.transform, "UseButton", "Dùng",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -14f), new Vector2(68f, 30f),
                new Color(0.18f, 0.66f, 0.38f), Color.white, out _);
            useButton.onClick.AddListener(UseSelectedItem);

            dropButton = CreateButton(detailBar.transform, "DropButton", "Bỏ",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -14f), new Vector2(56f, 30f),
                new Color(0.64f, 0.22f, 0.22f), Color.white, out _);
            dropButton.onClick.AddListener(DropSelectedItem);

            stashButton = CreateButton(detailBar.transform, "StashButton", "Cất vào xe",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 10f), new Vector2(132f, 30f),
                new Color(0.22f, 0.48f, 0.78f), Color.white, out _);
            stashButton.onClick.AddListener(DepositSelectedToTrunk);

            // SSS Infinite Fusion button (fuse any item into the Vehicle Core for +EVO!)
            fuseButton = CreateButton(detailBar.transform, "FuseButton", "Dung hợp",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-144f, 10f), new Vector2(76f, 30f),
                new Color(0.58f, 0.24f, 0.82f), Color.white, out _);
            fuseButton.onClick.AddListener(FuseSelectedItem);

            // Quick Hotbar bind buttons [1] [2] [3] [4]
            for (int i = 0; i < HotbarUI.SlotCount; i++)
            {
                int slotIdx = i;
                Button b = CreateButton(detailBar.transform, $"Bind_{i + 1}", $"{i + 1}",
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(10f + i * 32f, 6f), new Vector2(28f, 20f),
                    new Color(0.24f, 0.28f, 0.34f, 0.95f), new Color(1f, 0.94f, 0.55f), out _);
                b.onClick.AddListener(() => BindSelectedToHotbar(slotIdx));
                bindButtons[i] = b;
            }

            // Weight Bar Footer
            CreateText(bpPanel.transform, "WeightLabel", "Cân nặng", 14, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 26f), new Vector2(80f, 22f), new Color(0.86f, 0.90f, 0.94f), FontStyle.Bold);

            GameObject wBg = new GameObject("WeightBarBG");
            wBg.transform.SetParent(bpPanel.transform, false);
            RectTransform wBgRt = wBg.AddComponent<RectTransform>();
            wBgRt.anchorMin = new Vector2(0f, 0f);
            wBgRt.anchorMax = new Vector2(0f, 0f);
            wBgRt.pivot = new Vector2(0f, 0.5f);
            wBgRt.anchoredPosition = new Vector2(96f, 26f);
            wBgRt.sizeDelta = new Vector2(192f, 14f);
            wBg.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.08f, 0.9f);

            GameObject wFill = new GameObject("WeightBarFill");
            wFill.transform.SetParent(wBg.transform, false);
            RectTransform wFRt = wFill.AddComponent<RectTransform>();
            wFRt.anchorMin = Vector2.zero;
            wFRt.anchorMax = Vector2.one;
            wFRt.offsetMin = Vector2.zero;
            wFRt.offsetMax = Vector2.zero;
            weightFillBar = wFill.AddComponent<Image>();
            weightFillBar.sprite = solidSprite;
            weightFillBar.color = new Color(0.92f, 0.95f, 1.0f);
            weightFillBar.type = Image.Type.Filled;
            weightFillBar.fillMethod = Image.FillMethod.Horizontal;

            weightValueText = CreateText(bpPanel.transform, "WeightValue", "0.0 / 35 kg", 13, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 26f), new Vector2(104f, 22f), Color.white, FontStyle.Normal);

            // ================= RIGHT PANEL: LOOT / CAR TRUNK / UPGRADES =================
            rightPanel = CreatePanel(overlayRoot.transform, "RightContextPanel",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 10f), new Vector2(404f, 444f), glassBg);

            GameObject rightHeader = CreateStretchPanel(rightPanel.transform, "RightHeader",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 44f), headerBg);
            rightTitleText = CreateText(rightHeader.transform, "RightTitle", "Loot", 18, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(150f, 30f), Color.white, FontStyle.Bold);
            rightSubtitleText = CreateText(rightHeader.transform, "RightSub", "", 13, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(152f, 0f), new Vector2(126f, 26f), new Color(1f, 0.85f, 0.35f), FontStyle.Bold);

            rightPrimaryActionBtn = CreateButton(rightHeader.transform, "RightActionBtn", "Nhặt tất cả",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(104f, 28f),
                new Color(0.22f, 0.62f, 0.40f), Color.white, out rightPrimaryActionLabel);
            rightPrimaryActionBtn.onClick.AddListener(HandleRightPrimaryAction);

            // Sub-tab bar for Player Upgrades <-> Player Crafting (shown inside Backpack, not on Car Trunk)
            tabTrunkBtn = CreateButton(rightPanel.transform, "TabTrunk", "Cốp xe",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -52f), new Vector2(122f, 28f),
                new Color(0.22f, 0.46f, 0.72f), Color.white, out _);
            tabTrunkBtn.onClick.AddListener(() => { CurrentRightMode = RightPanelMode.CarTrunk; Refresh(); });

            tabUpgradeBtn = CreateButton(rightPanel.transform, "TabUpgrades", "Nâng cấp",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -52f), new Vector2(186f, 28f),
                new Color(0.32f, 0.38f, 0.46f), Color.white, out _);
            tabUpgradeBtn.onClick.AddListener(() => { CurrentRightMode = RightPanelMode.CarUpgrades; Refresh(); });

            tabCraftBtn = CreateButton(rightPanel.transform, "TabCraft", "Chế tạo",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -52f), new Vector2(186f, 28f),
                new Color(0.32f, 0.38f, 0.46f), Color.white, out _);
            tabCraftBtn.onClick.AddListener(() => { CurrentRightMode = RightPanelMode.CarCrafting; Refresh(); });

            // Grid container (used for LootChest and CarTrunk)
            rightGridContainer = new GameObject("RightGridContainer");
            rightGridContainer.transform.SetParent(rightPanel.transform, false);
            RectTransform rgRt = rightGridContainer.AddComponent<RectTransform>();
            rgRt.anchorMin = new Vector2(0f, 1f);
            rgRt.anchorMax = new Vector2(1f, 1f);
            rgRt.pivot = new Vector2(0.5f, 1f);
            rgRt.anchoredPosition = new Vector2(0f, -88f);
            rgRt.sizeDelta = new Vector2(-24f, 304f);
            GridLayoutGroup rGrid = rightGridContainer.AddComponent<GridLayoutGroup>();
            rGrid.cellSize = new Vector2(70f, 70f);
            rGrid.spacing = new Vector2(7f, 7f);
            rGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            rGrid.constraintCount = GridColumns;
            rGrid.childAlignment = TextAnchor.UpperLeft;
            rightGridRoot = rightGridContainer.transform;

            // Upgrades container (used for CarUpgrades)
            upgradesContainer = new GameObject("UpgradesContainer");
            upgradesContainer.transform.SetParent(rightPanel.transform, false);
            RectTransform upRt = upgradesContainer.AddComponent<RectTransform>();
            upRt.anchorMin = new Vector2(0f, 1f);
            upRt.anchorMax = new Vector2(1f, 1f);
            upRt.pivot = new Vector2(0.5f, 1f);
            upRt.anchoredPosition = new Vector2(0f, -88f);
            upRt.sizeDelta = new Vector2(-24f, 304f);
            VerticalLayoutGroup vlg = upgradesContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            upgradesListRoot = upgradesContainer.transform;

            // Footer hint & close button
            rightHintText = CreateText(rightPanel.transform, "RightHint", "Nhấn vào món đồ để chuyển vào balo", 12, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 24f), new Vector2(276f, 22f), new Color(0.84f, 0.88f, 0.92f), FontStyle.Normal);

            Button closeBtn = CreateButton(rightPanel.transform, "CloseBtn", "Đóng [Tab]",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-12f, 24f), new Vector2(96f, 28f),
                new Color(0.32f, 0.36f, 0.42f, 0.95f), Color.white, out _);
            closeBtn.onClick.AddListener(Close);

            overlayRoot.SetActive(false);
        }

        public void Refresh()
        {
            if (inventory == null || overlayRoot == null) return;

            // Backpack header & weight bar
            backpackTitleText.text = $"Balo ({inventory.slots.Count}/{inventory.maxSlots})";
            float curW = inventory.CurrentWeightKg;
            float maxW = Mathf.Max(1f, inventory.maxWeightKg);
            weightValueText.text = $"{curW:0.0} / {maxW:0} kg";
            weightFillBar.fillAmount = Mathf.Clamp01(curW / maxW);
            weightFillBar.color = (curW / maxW) > 0.88f ? new Color(1f, 0.38f, 0.32f) : new Color(0.92f, 0.95f, 1.0f);

            // Rebuild backpack grid (always show at least 20 slots, expand if upgraded!)
            ClearObjects(backpackSlotObjects);
            if (selectedSlotIndex >= inventory.slots.Count)
            {
                selectedSlotIndex = inventory.slots.Count > 0 ? inventory.slots.Count - 1 : -1;
            }

            int showSlots = Mathf.Min(20, inventory.maxSlots);
            if (inventory.slots.Count > showSlots) showSlots = inventory.slots.Count;

            for (int i = 0; i < showSlots; i++)
            {
                if (i < inventory.slots.Count)
                {
                    int idx = i;
                    InventorySlot slot = inventory.slots[i];
                    GameObject cell = CreateItemCell(backpackGridRoot, slot.item, slot.count, idx == selectedSlotIndex, () =>
                    {
                        selectedSlotIndex = idx;
                        Refresh();
                    });
                    backpackSlotObjects.Add(cell);
                }
                else
                {
                    backpackSlotObjects.Add(CreateEmptyCell(backpackGridRoot));
                }
            }

            // Detail bar
            bool hasSelection = selectedSlotIndex >= 0 && selectedSlotIndex < inventory.slots.Count;
            if (hasSelection)
            {
                InventorySlot sel = inventory.slots[selectedSlotIndex];
                selectedNameText.text = $"{sel.item.displayName} (x{sel.count}) - {sel.item.weightKg:0.0}k";
                selectedEffectText.text = sel.item.EffectSummary;
            }
            else
            {
                selectedNameText.text = "Chọn một món đồ trong balo";
                selectedEffectText.text = "Nhấn ô đồ để xem công dụng";
            }

            bool canBind = hasSelection && inventory.slots[selectedSlotIndex].item.category != LootCategory.Material;
            useButton.interactable = canBind;
            dropButton.interactable = hasSelection;
            if (fuseButton != null)
            {
                fuseButton.interactable = hasSelection && symbiosisSystem != null;
            }
            for (int i = 0; i < bindButtons.Length; i++)
            {
                if (bindButtons[i] != null) bindButtons[i].interactable = canBind;
            }
            bool trunkModeActive = CurrentRightMode == RightPanelMode.CarTrunk && carTrunk != null;
            stashButton.gameObject.SetActive(trunkModeActive);
            stashButton.interactable = hasSelection && trunkModeActive;

            // Right panel visibility & content
            if (rightPanel == null) return;
            rightPanel.SetActive(CurrentRightMode != RightPanelMode.None);

            if (CurrentRightMode == RightPanelMode.LootChest && activeChest != null)
            {
                tabTrunkBtn.gameObject.SetActive(false);
                tabUpgradeBtn.gameObject.SetActive(false);
                tabCraftBtn.gameObject.SetActive(false);
                rightGridContainer.SetActive(true);
                upgradesContainer.SetActive(false);
                rightPrimaryActionBtn.gameObject.SetActive(true);
                rightPrimaryActionLabel.text = "Nhặt tất cả";
                rightPrimaryActionBtn.interactable = activeChest.containedItems.Count > 0;
                rightTitleText.text = $"Loot ({activeChest.containedItems.Count}/{Mathf.Max(activeChest.containedItems.Count, activeChest.InitialCapacity)})";
                rightSubtitleText.text = LootTable.GetTierDisplayName(activeChest.tier);
                rightSubtitleText.color = LootTable.GetTierTrimColor(activeChest.tier);
                rightHintText.text = "Nhấn vào món đồ để chuyển vào balo";

                ClearObjects(rightSlotObjects);
                int count = Mathf.Max(LootMinSlots, activeChest.containedItems.Count);
                for (int i = 0; i < count; i++)
                {
                    if (i < activeChest.containedItems.Count)
                    {
                        int lootIdx = i;
                        LootItemDefinition item = activeChest.containedItems[i];
                        rightSlotObjects.Add(CreateItemCell(rightGridRoot, item, 1, false, () => TakeLootItem(lootIdx)));
                    }
                    else
                    {
                        rightSlotObjects.Add(CreateEmptyCell(rightGridRoot));
                    }
                }
            }
            else if (CurrentRightMode == RightPanelMode.CarTrunk && carTrunk != null)
            {
                tabTrunkBtn.gameObject.SetActive(false);
                tabUpgradeBtn.gameObject.SetActive(false);
                tabCraftBtn.gameObject.SetActive(false);

                rightGridContainer.SetActive(true);
                upgradesContainer.SetActive(false);
                rightPrimaryActionBtn.gameObject.SetActive(true);
                rightPrimaryActionLabel.text = "Sắp xếp";
                rightPrimaryActionBtn.interactable = true;
                rightTitleText.text = $"Cốp xe ({carTrunk.slots.Count}/{carTrunk.maxSlots})";
                rightSubtitleText.text = $"{carTrunk.CurrentWeightKg:0.0}/{carTrunk.maxWeightKg:0} kg";
                rightSubtitleText.color = new Color(0.75f, 0.90f, 1.0f);
                rightHintText.text = "Nhấn món trong cốp để lấy ra balo";

                ClearObjects(rightSlotObjects);
                int count = Mathf.Max(TrunkVisibleSlots, carTrunk.slots.Count);
                for (int i = 0; i < count; i++)
                {
                    if (i < carTrunk.slots.Count)
                    {
                        int trunkIdx = i;
                        InventorySlot slot = carTrunk.slots[i];
                        rightSlotObjects.Add(CreateItemCell(rightGridRoot, slot.item, slot.count, false, () => WithdrawFromTrunk(trunkIdx)));
                    }
                    else
                    {
                        rightSlotObjects.Add(CreateEmptyCell(rightGridRoot));
                    }
                }
            }
            else if (CurrentRightMode == RightPanelMode.CarUpgrades && upgradeSystem != null)
            {
                tabTrunkBtn.gameObject.SetActive(false);
                tabUpgradeBtn.gameObject.SetActive(true);
                tabCraftBtn.gameObject.SetActive(true);
                tabUpgradeBtn.GetComponent<Image>().color = new Color(0.82f, 0.54f, 0.16f);
                tabCraftBtn.GetComponent<Image>().color = new Color(0.28f, 0.34f, 0.42f);

                rightGridContainer.SetActive(false);
                upgradesContainer.SetActive(true);
                rightPrimaryActionBtn.gameObject.SetActive(false);

                int scrap = upgradeSystem.GetTotalMaterial(LootItemId.ScrapMetal, inventory, null);
                int bolts = upgradeSystem.GetTotalMaterial(LootItemId.Bolts, inventory, null);
                int circuits = upgradeSystem.GetTotalMaterial(LootItemId.Circuit, inventory, null);

                rightTitleText.text = "Nâng cấp";
                rightSubtitleText.text = $"Thép:{scrap} Ốc:{bolts} Mạch:{circuits}";
                rightSubtitleText.color = new Color(1.0f, 0.88f, 0.42f);
                rightHintText.text = "Nâng cấp trực tiếp trên người chơi (từ Balo)";

                RefreshUpgradeRows();
            }
            else if (CurrentRightMode == RightPanelMode.CarCrafting)
            {
                tabTrunkBtn.gameObject.SetActive(false);
                tabUpgradeBtn.gameObject.SetActive(true);
                tabCraftBtn.gameObject.SetActive(true);
                tabUpgradeBtn.GetComponent<Image>().color = new Color(0.28f, 0.34f, 0.42f);
                tabCraftBtn.GetComponent<Image>().color = new Color(0.20f, 0.64f, 0.46f);

                rightGridContainer.SetActive(false);
                upgradesContainer.SetActive(true);
                rightPrimaryActionBtn.gameObject.SetActive(false);

                int scrap = CraftingSystem.GetTotalMaterial(LootItemId.ScrapMetal, inventory, null);
                int bolts = CraftingSystem.GetTotalMaterial(LootItemId.Bolts, inventory, null);
                int circuits = CraftingSystem.GetTotalMaterial(LootItemId.Circuit, inventory, null);

                rightTitleText.text = "Chế tạo";
                rightSubtitleText.text = $"Thép:{scrap} Ốc:{bolts} Mạch:{circuits}";
                rightSubtitleText.color = new Color(0.65f, 0.96f, 0.78f);
                rightHintText.text = "Chế tạo xong tự cất vào Balo";

                RefreshCraftingRows();
            }
        }

        private void RefreshCraftingRows()
        {
            ClearObjects(upgradeRowObjects);
            var recipes = CraftingSystem.Recipes;

            for (int i = 0; i < recipes.Length; i++)
            {
                CraftingRecipe r = recipes[i];
                if (!LootTable.TryGetItemById(r.outputItem, out LootItemDefinition def)) continue;

                bool canCraft = CraftingSystem.CanCraft(r, inventory, null);

                GameObject row = new GameObject($"Craft_{r.outputItem}");
                row.transform.SetParent(upgradesListRoot, false);
                row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);
                row.AddComponent<Image>().color = new Color(0.15f, 0.19f, 0.24f, 0.94f);

                // Small color badge
                GameObject sw = new GameObject("Swatch");
                sw.transform.SetParent(row.transform, false);
                RectTransform swRt = sw.AddComponent<RectTransform>();
                swRt.anchorMin = new Vector2(0f, 0.5f);
                swRt.anchorMax = new Vector2(0f, 0.5f);
                swRt.pivot = new Vector2(0f, 0.5f);
                swRt.anchoredPosition = new Vector2(8f, 0f);
                swRt.sizeDelta = new Vector2(18f, 18f);
                sw.AddComponent<Image>().color = def.color;

                CreateText(row.transform, "Name", $"{def.displayName} ({def.EffectSummary})", 12, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.68f), new Vector2(0f, 0.68f), new Vector2(32f, 0f), new Vector2(252f, 18f), Color.white, FontStyle.Bold);

                string cost = $"{r.scrapCost} Thép" + (r.boltsCost > 0 ? $", {r.boltsCost} Ốc" : "") + (r.circuitCost > 0 ? $", {r.circuitCost} Mạch" : "");
                CreateText(row.transform, "Cost", $"Cần: {cost}", 11, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.26f), new Vector2(0f, 0.26f), new Vector2(32f, 0f), new Vector2(252f, 16f), new Color(0.84f, 0.88f, 0.92f), FontStyle.Normal);

                Button craftBtn = CreateButton(row.transform, "CraftBtn", "Chế",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(72f, 30f),
                    canCraft ? new Color(0.20f, 0.66f, 0.38f) : new Color(0.36f, 0.38f, 0.42f), Color.white, out _);
                craftBtn.interactable = canCraft;
                craftBtn.onClick.AddListener(() =>
                {
                    if (CraftingSystem.TryCraft(r, inventory, null, stats))
                    {
                        Refresh();
                    }
                });

                upgradeRowObjects.Add(row);
            }
        }

        private void RefreshUpgradeRows()
        {
            ClearObjects(upgradeRowObjects);
            CarUpgradeType[] types =
            {
                CarUpgradeType.Engine,
                CarUpgradeType.FuelTank,
                CarUpgradeType.Armor,
                CarUpgradeType.Backpack
            };

            for (int i = 0; i < types.Length; i++)
            {
                CarUpgradeType t = types[i];
                int lvl = upgradeSystem.GetLevel(t);
                bool isMax = lvl >= CarUpgradeSystem.MaxLevel;
                bool canAfford = upgradeSystem.CanAfford(t, inventory, null);
                upgradeSystem.GetCost(t, out int scrap, out int bolts, out int circuits);

                GameObject row = new GameObject($"Upgrade_{t}");
                row.transform.SetParent(upgradesListRoot, false);
                row.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 68f);
                row.AddComponent<Image>().color = new Color(0.15f, 0.19f, 0.24f, 0.94f);

                CreateText(row.transform, "Name", $"{upgradeSystem.GetDisplayName(t)}  (Cấp {lvl}/{CarUpgradeSystem.MaxLevel})", 14, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -18f), new Vector2(260f, 22f), Color.white, FontStyle.Bold);

                CreateText(row.transform, "Bonus", upgradeSystem.GetBonusText(t), 12, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, -3f), new Vector2(250f, 18f), new Color(0.68f, 0.92f, 0.78f), FontStyle.Normal);

                string costText = isMax ? "ĐÃ TỐI ĐA" : $"Cần: {scrap} Thép, {bolts} Ốc" + (circuits > 0 ? $", {circuits} Mạch" : "");
                CreateText(row.transform, "Cost", costText, 11, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 13f), new Vector2(250f, 18f),
                    isMax ? new Color(1f, 0.85f, 0.3f) : new Color(0.86f, 0.88f, 0.92f), FontStyle.Normal);

                Button upBtn = CreateButton(row.transform, "UpgradeBtn", isMax ? "MAX" : "Nâng",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(82f, 34f),
                    isMax ? new Color(0.35f, 0.35f, 0.38f) : (canAfford ? new Color(0.20f, 0.66f, 0.38f) : new Color(0.38f, 0.38f, 0.42f)),
                    Color.white, out _);
                upBtn.interactable = !isMax && canAfford;
                upBtn.onClick.AddListener(() =>
                {
                    if (upgradeSystem.TryUpgrade(t, inventory, null, stats))
                    {
                        Refresh();
                    }
                });

                upgradeRowObjects.Add(row);
            }
        }

        private void HandleRightPrimaryAction()
        {
            if (CurrentRightMode == RightPanelMode.LootChest)
            {
                LootAllItems();
            }
            else if (CurrentRightMode == RightPanelMode.CarTrunk && carTrunk != null)
            {
                carTrunk.Sort();
            }
        }

        private void TakeLootItem(int lootIndex)
        {
            if (activeChest == null || inventory == null) return;
            if (lootIndex < 0 || lootIndex >= activeChest.containedItems.Count) return;

            LootItemDefinition item = activeChest.containedItems[lootIndex];
            if (inventory.CanAddItem(item, out string failReason))
            {
                inventory.AddItem(item);
                activeChest.RemoveItemAt(lootIndex);

                // SSS-Rank Talent: 35% chance to duplicate looted item!
                bool triggeredSSS = Random.value < 0.35f && inventory.CanAddItem(item, out _);
                if (triggeredSSS)
                {
                    inventory.AddItem(item);
                }

                if (stats != null)
                {
                    stats.RegisterItemPickedUp();
                    if (triggeredSSS)
                        stats.ShowToast($"[Thiên Phú SSS] Nhân đôi x2 {item.displayName}!");
                    else
                        stats.ShowToast($"Đã cất {item.displayName} vào balo");
                }
                Refresh();
            }
            else if (stats != null)
            {
                stats.ShowToast(failReason);
            }
        }

        private void LootAllItems()
        {
            if (activeChest == null || inventory == null) return;

            int taken = 0;
            string lastFail = string.Empty;
            for (int i = activeChest.containedItems.Count - 1; i >= 0; i--)
            {
                LootItemDefinition item = activeChest.containedItems[i];
                if (inventory.CanAddItem(item, out string failReason))
                {
                    inventory.AddItem(item);
                    activeChest.RemoveItemAt(i);
                    if (stats != null) stats.RegisterItemPickedUp();
                    taken++;
                }
                else
                {
                    lastFail = failReason;
                }
            }

            if (stats != null)
            {
                if (taken > 0) stats.ShowToast($"Đã nhặt {taken} món vào balo!");
                else if (!string.IsNullOrEmpty(lastFail)) stats.ShowToast(lastFail);
            }

            Refresh();
        }

        private void DepositSelectedToTrunk()
        {
            if (carTrunk == null || inventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= inventory.slots.Count) return;

            LootItemDefinition item = inventory.slots[selectedSlotIndex].item;
            if (!carTrunk.CanAddItem(item, out string failReason))
            {
                if (stats != null) stats.ShowToast(failReason);
                return;
            }

            if (inventory.RemoveOneAt(selectedSlotIndex, out LootItemDefinition moved))
            {
                carTrunk.AddItem(moved);
                if (stats != null) stats.ShowToast($"Đã cất {moved.displayName} vào cốp xe");
            }
        }

        private void WithdrawFromTrunk(int trunkIndex)
        {
            if (carTrunk == null || inventory == null || trunkIndex < 0 || trunkIndex >= carTrunk.slots.Count) return;

            LootItemDefinition item = carTrunk.slots[trunkIndex].item;
            if (!inventory.CanAddItem(item, out string failReason))
            {
                if (stats != null) stats.ShowToast(failReason);
                return;
            }

            if (carTrunk.RemoveOneAt(trunkIndex, out LootItemDefinition moved))
            {
                inventory.AddItem(moved);
                if (stats != null) stats.ShowToast($"Đã lấy {moved.displayName} ra balo");
            }
        }

        private void UseSelectedItem()
        {
            if (inventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= inventory.slots.Count) return;
            inventory.UseItem(selectedSlotIndex, stats, fogWall);
        }

        private void DropSelectedItem()
        {
            if (inventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= inventory.slots.Count) return;
            inventory.DropItem(selectedSlotIndex);
        }

        private void FuseSelectedItem()
        {
            if (symbiosisSystem == null || inventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= inventory.slots.Count) return;
            if (inventory.RemoveOneAt(selectedSlotIndex, out LootItemDefinition fused))
            {
                symbiosisSystem.FuseItem(fused, stats, fortressVisuals);
                Refresh();
            }
        }

        private void BindSelectedToHotbar(int hotbarSlotIndex)
        {
            if (hotbarUI == null || inventory == null || selectedSlotIndex < 0 || selectedSlotIndex >= inventory.slots.Count) return;
            LootItemDefinition item = inventory.slots[selectedSlotIndex].item;
            if (item.category == LootCategory.Material) return;
            hotbarUI.AssignSlot(hotbarSlotIndex, item.id, true);
        }

        private GameObject CreateEmptyCell(Transform parent)
        {
            GameObject cell = new GameObject("EmptySlot");
            cell.transform.SetParent(parent, false);
            cell.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.11f, 0.45f);
            return cell;
        }

        private GameObject CreateItemCell(Transform parent, LootItemDefinition item, int count, bool selected, UnityEngine.Events.UnityAction onClick)
        {
            GameObject cell = new GameObject($"Slot_{item.id}");
            cell.transform.SetParent(parent, false);
            Image bg = cell.AddComponent<Image>();
            bg.color = selected ? new Color(0.98f, 0.88f, 0.35f, 0.95f) : new Color(0.28f, 0.34f, 0.42f, 0.82f);

            Button btn = cell.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(cell.transform, false);
            RectTransform iRt = inner.AddComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero;
            iRt.anchorMax = Vector2.one;
            iRt.offsetMin = new Vector2(2f, 2f);
            iRt.offsetMax = new Vector2(-2f, -2f);
            Color baseC = new Color(item.color.r * 0.55f, item.color.g * 0.55f, item.color.b * 0.55f, 0.94f);
            inner.AddComponent<Image>().color = baseC;

            GameObject stripe = new GameObject("Stripe");
            stripe.transform.SetParent(inner.transform, false);
            RectTransform sRt = stripe.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = Vector2.zero;
            sRt.sizeDelta = new Vector2(0f, 6f);
            stripe.AddComponent<Image>().color = item.color;

            CreateText(inner.transform, "Tag", item.shortTag, 13, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(62f, 30f), Color.white, FontStyle.Bold);

            CreateText(inner.transform, "Weight", $"{item.weightKg:0.0}k", 9, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(4f, 3f), new Vector2(36f, 14f), new Color(0.90f, 0.92f, 0.95f, 0.85f), FontStyle.Normal);

            if (count > 1)
            {
                CreateText(inner.transform, "Count", $"x{count}", 12, TextAnchor.LowerRight,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(36f, 18f), new Color(1f, 0.95f, 0.55f), FontStyle.Bold);
            }

            return cell;
        }

        private void ClearObjects(List<GameObject> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) Destroy(list[i]);
            }
            list.Clear();
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = bgColor;
            return go;
        }

        private GameObject CreateStretchPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, anchorMax.y);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = bgColor;
            return go;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color bgColor, Color textColor, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = bgColor;
            Button btn = go.AddComponent<Button>();
            labelText = CreateText(go.transform, "Label", label, 13, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, textColor, FontStyle.Bold);
            return btn;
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
