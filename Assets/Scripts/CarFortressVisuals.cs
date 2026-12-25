using UnityEngine;

namespace HighwayFog3D
{
    public class CarFortressVisuals : MonoBehaviour
    {
        [Header("Fortress Parts (auto-generated)")]
        private GameObject ramBumper;
        private GameObject sideArmorL;
        private GameObject sideArmorR;
        private GameObject windowCage;
        private GameObject roofRack;
        private GameObject extraTankL;
        private GameObject extraTankR;
        private GameObject exhaustL;
        private GameObject exhaustR;
        private GameObject turretRoot;
        private Transform turretHead;
        private GameObject sssShieldSphere;
        private GameObject rearBayLv2;
        private GameObject rearBayLv3;
        private GameObject rearBayLv4;
        private GameObject exteriorModel3D;
        private int exteriorModelLevel = -1;

        [Header("Crystal Car Upgrades (start as normal car)")]
        public const int MaxCarLevel = 5;
        public int carLevel = 0;
        public int carArmorLvl = 0;
        public int carSpeedLvl = 0;
        public int carFuelLvl = 0;
        public int carTurretLvl = 0;
        public int carShieldLvl = 0;

        [Header("SSS Auto-Turret")]
        public bool turretUnlocked = false;
        public float turretRange = 24f;
        public float turretFireInterval = 0.55f;
        public float turretDamage = 24f;

        [Header("SSS Energy Shield")]
        public bool sssShieldActive = false;

        private float turretCooldown;
        private CarUpgradeSystem upgrades;
        private SymbiosisSystem symbiosis;
        private SurvivalStats stats;
        private Transform bodyRoot;
        private bool built;

        public void Initialize(CarUpgradeSystem upgradeSystem, SurvivalStats survivalStats, SymbiosisSystem sym = null)
        {
            upgrades = upgradeSystem;
            stats = survivalStats;
            symbiosis = sym;

            bodyRoot = transform.Find("BodyRoot");
            if (bodyRoot == null) bodyRoot = transform;

            if (!built)
            {
                BuildFortressParts();
                built = true;
            }

            // Every run starts as a plain normal car until upgraded by crystals dropped from monsters
            ResetCarUpgrades();
            RefreshVisuals();
        }

        public void ResetCarUpgrades()
        {
            carLevel = 0;
            carArmorLvl = 0;
            carSpeedLvl = 0;
            carFuelLvl = 0;
            carTurretLvl = 0;
            carShieldLvl = 0;
            turretUnlocked = false;
            sssShieldActive = false;
            RefreshVisuals();
        }

        public bool TryInsertNextCrystal(Inventory inv, SurvivalStats targetStats, out string message)
        {
            if (carLevel >= MaxCarLevel)
            {
                message = $"Xe đã đạt cấp tối đa (Lv{MaxCarLevel})!";
                return false;
            }

            int nextLvl = carLevel + 1;
            LootItemId neededId = LootTable.GetCrystalIdForLevel(nextLvl);
            if (inv == null || inv.CountItem(neededId) <= 0)
            {
                message = $"Cần Tinh thạch Lv{nextLvl} trong Balo để nâng xe lên Lv{nextLvl}!";
                return false;
            }

            inv.ConsumeItem(neededId, 1);
            carLevel = nextLvl;
            string upgradeDesc = ApplyRandomUpgrade(targetStats);
            message = $"ĐÃ ĐẶT TINH THẠCH LV{nextLvl}! Xe lên Lv{carLevel} — {upgradeDesc}";
            return true;
        }

        public bool TryApplyCrystalItem(LootItemId id, SurvivalStats targetStats, out string message)
        {
            int itemLvl = LootTable.GetCrystalLevel(id);
            if (itemLvl <= 0)
            {
                message = "Không phải Tinh thạch nâng cấp xe!";
                return false;
            }
            if (carLevel >= MaxCarLevel)
            {
                message = $"Xe đã đạt cấp tối đa (Lv{MaxCarLevel})!";
                return false;
            }
            int neededLvl = carLevel + 1;
            if (itemLvl != neededLvl)
            {
                message = $"Cần Tinh thạch Lv{neededLvl} để nâng xe từ Lv{carLevel} lên Lv{neededLvl}! (Vào xe nhấn [T] để mở Bảng tinh thạch)";
                return false;
            }

            carLevel = neededLvl;
            string upgradeDesc = ApplyRandomUpgrade(targetStats);
            message = $"Xe lên Lv{carLevel}! Biến đổi: {upgradeDesc}";
            return true;
        }

        public string ApplyRandomUpgrade(SurvivalStats targetStats)
        {
            int roll = Random.Range(0, 5);
            string result;

            switch (roll)
            {
                case 0: // Armor mutation
                    carArmorLvl++;
                    if (targetStats != null)
                    {
                        targetStats.maxDurability += 30f;
                        targetStats.durability = Mathf.Min(targetStats.maxDurability, targetStats.durability + 30f);
                    }
                    result = carArmorLvl == 1 ? $"Giáp Húc trước (Lv{carArmorLvl})!"
                        : carArmorLvl == 2 ? $"Giáp Hông & Lưới kính (Lv{carArmorLvl})!"
                        : $"Giáp Nóc Pháo Đài (Lv{carArmorLvl})!";
                    break;

                case 1: // Nitro / Engine mutation
                    carSpeedLvl++;
                    if (targetStats != null) targetStats.carSpeedBonus += 3.0f;
                    result = $"Ống xả Nitro kép (Lv{carSpeedLvl}): +3.0 Tốc độ xe!";
                    break;

                case 2: // Extra Fuel Drum mutation
                    carFuelLvl++;
                    if (targetStats != null)
                    {
                        targetStats.maxFuel += 30f;
                        targetStats.fuel = Mathf.Min(targetStats.maxFuel, targetStats.fuel + 30f);
                    }
                    result = $"Bình xăng phụ (Lv{carFuelLvl}): +30 Dung tích xăng!";
                    break;

                case 3: // Auto-Turret mutation
                    carTurretLvl++;
                    turretUnlocked = true;
                    result = carTurretLvl == 1
                        ? "Gắn THÁP PHÁO TỰ ĐỘNG trên nóc xe!"
                        : $"Nâng cấp Tháp Pháo Tự Động (Lv{carTurretLvl})!";
                    break;

                default: // Energy Shield mutation
                    carShieldLvl++;
                    sssShieldActive = true;
                    if (targetStats != null)
                    {
                        targetStats.maxDurability += 25f;
                        targetStats.durability = Mathf.Min(targetStats.maxDurability, targetStats.durability + 25f);
                    }
                    result = carShieldLvl == 1
                        ? "Kích hoạt KHIÊN NĂNG LƯỢNG quanh xe!"
                        : $"Cường hóa Khiên Năng Lượng (Lv{carShieldLvl})!";
                    break;
            }

            RefreshVisuals();
            return result;
        }

        private void BuildFortressParts()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Texture2D armorTex = ProceduralTextures.GetArmorMetalTexture();
            Material steelMat = new Material(shader) { color = new Color(0.88f, 0.92f, 0.96f), mainTexture = armorTex };
            if (steelMat.HasProperty("_Metallic")) steelMat.SetFloat("_Metallic", 0.72f);
            if (steelMat.HasProperty("_Smoothness")) steelMat.SetFloat("_Smoothness", 0.45f);

            Material darkArmorMat = new Material(shader) { color = new Color(0.55f, 0.60f, 0.66f), mainTexture = armorTex };
            if (darkArmorMat.HasProperty("_Metallic")) darkArmorMat.SetFloat("_Metallic", 0.65f);
            if (darkArmorMat.HasProperty("_Smoothness")) darkArmorMat.SetFloat("_Smoothness", 0.35f);

            Material accentMat = new Material(shader) { color = new Color(1.00f, 0.72f, 0.16f) };
            Material tankMat = new Material(shader) { color = new Color(0.88f, 0.22f, 0.16f) };
            Material turretMat = new Material(shader) { color = new Color(0.75f, 0.82f, 0.90f), mainTexture = armorTex };
            if (turretMat.HasProperty("_Metallic")) turretMat.SetFloat("_Metallic", 0.78f);
            if (turretMat.HasProperty("_Smoothness")) turretMat.SetFloat("_Smoothness", 0.55f);

            // Armor Lv2: Heavy spiked front ram bumper
            ramBumper = new GameObject("Fortress_RamBumper");
            ramBumper.transform.SetParent(bodyRoot, false);
            AddBox(ramBumper.transform, "Bar", new Vector3(0f, 0.58f, 2.28f), new Vector3(2.36f, 0.52f, 0.36f), steelMat);
            AddBox(ramBumper.transform, "SpikeL", new Vector3(-0.90f, 0.58f, 2.52f), new Vector3(0.18f, 0.26f, 0.32f), accentMat);
            AddBox(ramBumper.transform, "SpikeC", new Vector3(0f, 0.58f, 2.56f), new Vector3(0.22f, 0.28f, 0.38f), accentMat);
            AddBox(ramBumper.transform, "SpikeR", new Vector3(0.90f, 0.58f, 2.52f), new Vector3(0.18f, 0.26f, 0.32f), accentMat);

            // Armor Lv3: Side armor skirts + windshield cage
            sideArmorL = AddBox(bodyRoot, "Fortress_SideArmorL", new Vector3(-1.12f, 0.68f, 0f), new Vector3(0.22f, 0.58f, 3.8f), darkArmorMat);
            sideArmorR = AddBox(bodyRoot, "Fortress_SideArmorR", new Vector3(1.12f, 0.68f, 0f), new Vector3(0.22f, 0.58f, 3.8f), darkArmorMat);
            windowCage = AddBox(bodyRoot, "Fortress_WindowCage", new Vector3(0f, 1.25f, 1.00f), new Vector3(1.70f, 0.42f, 0.08f), steelMat);

            // Armor Lv4+: Roof fortress roll-cage & amber lightbar
            roofRack = new GameObject("Fortress_RoofRack");
            roofRack.transform.SetParent(bodyRoot, false);
            AddBox(roofRack.transform, "Plate", new Vector3(0f, 1.63f, -0.2f), new Vector3(1.88f, 0.14f, 2.35f), darkArmorMat);
            AddBox(roofRack.transform, "LightBar", new Vector3(0f, 1.76f, 0.85f), new Vector3(1.25f, 0.16f, 0.18f), accentMat);

            // Fuel Tank Lv2+: Twin rear external fuel drums
            extraTankL = AddBox(bodyRoot, "Fortress_TankL", new Vector3(-0.76f, 1.02f, -1.78f), new Vector3(0.46f, 0.62f, 0.48f), tankMat);
            extraTankR = AddBox(bodyRoot, "Fortress_TankR", new Vector3(0.76f, 1.02f, -1.78f), new Vector3(0.46f, 0.62f, 0.48f), tankMat);

            // Engine Lv2+: Twin rear nitro exhaust pipes
            exhaustL = AddBox(bodyRoot, "Fortress_ExhaustL", new Vector3(-0.56f, 0.42f, -2.28f), new Vector3(0.20f, 0.20f, 0.45f), steelMat);
            exhaustR = AddBox(bodyRoot, "Fortress_ExhaustR", new Vector3(0.56f, 0.42f, -2.28f), new Vector3(0.20f, 0.20f, 0.45f), steelMat);

            // SSS Roof Auto-Turret
            turretRoot = new GameObject("Fortress_AutoTurret");
            turretRoot.transform.SetParent(bodyRoot, false);
            turretRoot.transform.localPosition = new Vector3(0f, 1.72f, -0.25f);
            AddBox(turretRoot.transform, "Base", new Vector3(0f, 0.08f, 0f), new Vector3(0.72f, 0.18f, 0.72f), darkArmorMat);

            GameObject headObj = new GameObject("TurretHead");
            headObj.transform.SetParent(turretRoot.transform, false);
            headObj.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            AddBox(headObj.transform, "Body", Vector3.zero, new Vector3(0.54f, 0.34f, 0.62f), turretMat);
            AddBox(headObj.transform, "BarrelL", new Vector3(-0.14f, 0.02f, 0.68f), new Vector3(0.10f, 0.10f, 0.86f), steelMat);
            AddBox(headObj.transform, "BarrelR", new Vector3(0.14f, 0.02f, 0.68f), new Vector3(0.10f, 0.10f, 0.86f), steelMat);
            AddBox(headObj.transform, "CoreGlow", new Vector3(0f, 0.20f, 0f), new Vector3(0.28f, 0.08f, 0.28f), new Material(shader) { color = new Color(0.28f, 0.90f, 1.0f) });
            turretHead = headObj.transform;

            // Optional SSS translucent shield aura
            sssShieldSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sssShieldSphere.name = "Fortress_SSSShield";
            sssShieldSphere.transform.SetParent(bodyRoot, false);
            sssShieldSphere.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            sssShieldSphere.transform.localScale = new Vector3(3.4f, 2.5f, 5.4f);
            Collider sc = sssShieldSphere.GetComponent<Collider>();
            if (sc != null) Destroy(sc);

            Material shieldMat = new Material(shader) { color = new Color(0.25f, 0.85f, 1.0f, 0.14f) };
            if (shieldMat.HasProperty("_Surface")) shieldMat.SetFloat("_Surface", 1f);
            shieldMat.SetOverrideTag("RenderType", "Transparent");
            shieldMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            shieldMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            shieldMat.SetInt("_ZWrite", 0);
            shieldMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shieldMat.renderQueue = 3000;
            sssShieldSphere.GetComponent<Renderer>().material = shieldMat;

            BuildRearCabinExpansions(darkArmorMat, steelMat, accentMat, shader);
        }

        private void BuildRearCabinExpansions(Material darkArmorMat, Material steelMat, Material accentMat, Shader shader)
        {
            Material floorMat = new Material(shader) { color = new Color(0.18f, 0.15f, 0.12f) };
            Material wallMat = new Material(shader) { color = new Color(0.22f, 0.19f, 0.16f) };
            Material bedMat = new Material(shader) { color = new Color(0.32f, 0.42f, 0.28f) };
            Material pillowMat = new Material(shader) { color = new Color(0.84f, 0.80f, 0.72f) };
            Material woodMat = new Material(shader) { color = new Color(0.36f, 0.24f, 0.14f) };
            Material ceramicMat = new Material(shader) { color = new Color(0.90f, 0.92f, 0.94f) };
            Material stoveMat = new Material(shader) { color = new Color(0.12f, 0.12f, 0.14f) };
            Material burnerGlow = new Material(shader) { color = new Color(1.0f, 0.42f, 0.12f) };
            Material tileMat = new Material(shader) { color = new Color(0.45f, 0.68f, 0.78f) };
            Material cyanGlow = new Material(shader) { color = new Color(0.22f, 0.90f, 1.0f) };
            if (cyanGlow.HasProperty("_EmissionColor"))
            {
                cyanGlow.EnableKeyword("_EMISSION");
                cyanGlow.SetColor("_EmissionColor", new Color(0.20f, 0.85f, 1.0f) * 1.4f);
            }
            if (burnerGlow.HasProperty("_EmissionColor"))
            {
                burnerGlow.EnableKeyword("_EMISSION");
                burnerGlow.SetColor("_EmissionColor", new Color(1.0f, 0.36f, 0.08f) * 1.2f);
            }

            // Lv2: Compact rear armored room behind seats with Bed + Kitchen
            rearBayLv2 = new GameObject("RearBay_Lv2");
            rearBayLv2.transform.SetParent(bodyRoot, false);
            rearBayLv2.transform.localScale = new Vector3(1.42f, 1.15f, 1.18f);
            AddBox(rearBayLv2.transform, "Floor", new Vector3(0f, 0.82f, -1.35f), new Vector3(1.78f, 0.06f, 1.45f), floorMat);
            AddBox(rearBayLv2.transform, "Roof", new Vector3(0f, 1.72f, -1.35f), new Vector3(1.86f, 0.10f, 1.50f), darkArmorMat);
            AddBox(rearBayLv2.transform, "WallL", new Vector3(-0.90f, 1.28f, -1.35f), new Vector3(0.08f, 0.88f, 1.45f), wallMat);
            AddBox(rearBayLv2.transform, "WallR", new Vector3(0.90f, 1.28f, -1.35f), new Vector3(0.08f, 0.88f, 1.45f), wallMat);
            AddBox(rearBayLv2.transform, "BackWall", new Vector3(0f, 1.28f, -2.06f), new Vector3(1.86f, 0.88f, 0.08f), darkArmorMat);

            // Interactive Bed (right side of Lv2)
            GameObject bedAnchor = CreateStation(rearBayLv2.transform, "Station_Bed", new Vector3(0.50f, 0.98f, -1.36f), CabinStationType.Bed, 1.25f);
            AddBox(bedAnchor.transform, "BunkFrame", Vector3.zero, new Vector3(0.70f, 0.22f, 1.20f), steelMat);
            AddBox(bedAnchor.transform, "Mattress", new Vector3(0f, 0.14f, 0f), new Vector3(0.66f, 0.08f, 1.16f), bedMat);
            AddBox(bedAnchor.transform, "Pillow", new Vector3(0f, 0.20f, -0.44f), new Vector3(0.46f, 0.08f, 0.24f), pillowMat);

            // Interactive Kitchen (left side of Lv2: counter, stove burners, sink)
            GameObject kitchenAnchor = CreateStation(rearBayLv2.transform, "Station_Kitchen", new Vector3(-0.56f, 1.06f, -1.28f), CabinStationType.Kitchen, 1.20f);
            AddBox(kitchenAnchor.transform, "Counter", Vector3.zero, new Vector3(0.56f, 0.44f, 0.95f), woodMat);
            AddBox(kitchenAnchor.transform, "CounterTop", new Vector3(0f, 0.23f, 0f), new Vector3(0.58f, 0.04f, 0.98f), steelMat);
            AddBox(kitchenAnchor.transform, "Stove", new Vector3(0f, 0.26f, -0.22f), new Vector3(0.40f, 0.04f, 0.42f), stoveMat);
            AddBox(kitchenAnchor.transform, "Burner1", new Vector3(-0.08f, 0.285f, -0.30f), new Vector3(0.11f, 0.015f, 0.11f), burnerGlow);
            AddBox(kitchenAnchor.transform, "Burner2", new Vector3(0.08f, 0.285f, -0.14f), new Vector3(0.11f, 0.015f, 0.11f), burnerGlow);
            AddBox(kitchenAnchor.transform, "SinkBasin", new Vector3(0f, 0.24f, 0.24f), new Vector3(0.36f, 0.05f, 0.32f), tileMat);
            AddBox(kitchenAnchor.transform, "Faucet", new Vector3(-0.18f, 0.36f, 0.24f), new Vector3(0.04f, 0.18f, 0.04f), steelMat);

            // Small interior warm light
            GameObject warmLightObj = new GameObject("RearCabinLight");
            warmLightObj.transform.SetParent(rearBayLv2.transform, false);
            warmLightObj.transform.localPosition = new Vector3(0f, 1.60f, -1.30f);
            Light warmLight = warmLightObj.AddComponent<Light>();
            warmLight.type = LightType.Point;
            warmLight.color = new Color(1f, 0.78f, 0.45f);
            warmLight.range = 4.6f;
            warmLight.intensity = 1.5f;

            // Lv3: Wider mid-rear section + Interactive Workbench Desk + Toilet Stall
            rearBayLv3 = new GameObject("RearBay_Lv3");
            rearBayLv3.transform.SetParent(bodyRoot, false);
            rearBayLv3.transform.localScale = new Vector3(1.42f, 1.15f, 1.18f);
            AddBox(rearBayLv3.transform, "FloorExt", new Vector3(0f, 0.82f, -2.45f), new Vector3(2.12f, 0.06f, 1.05f), floorMat);
            AddBox(rearBayLv3.transform, "RoofExt", new Vector3(0f, 1.78f, -2.45f), new Vector3(2.20f, 0.10f, 1.10f), darkArmorMat);
            AddBox(rearBayLv3.transform, "WallExtL", new Vector3(-1.06f, 1.32f, -2.45f), new Vector3(0.08f, 0.94f, 1.05f), wallMat);
            AddBox(rearBayLv3.transform, "WallExtR", new Vector3(1.06f, 1.32f, -2.45f), new Vector3(0.08f, 0.94f, 1.05f), wallMat);

            // Interactive Desk / Workbench (left side of Lv3)
            GameObject deskAnchor = CreateStation(rearBayLv3.transform, "Station_Desk", new Vector3(-0.68f, 1.08f, -2.42f), CabinStationType.Desk, 1.25f);
            AddBox(deskAnchor.transform, "DeskBody", Vector3.zero, new Vector3(0.62f, 0.48f, 0.76f), woodMat);
            AddBox(deskAnchor.transform, "DeskTop", new Vector3(0f, 0.25f, 0f), new Vector3(0.66f, 0.05f, 0.80f), accentMat);
            AddBox(deskAnchor.transform, "Lamp", new Vector3(-0.12f, 0.42f, -0.22f), new Vector3(0.10f, 0.28f, 0.10f), cyanGlow);

            // Interactive Toilet Stall (right side of Lv3)
            GameObject toiletAnchor = CreateStation(rearBayLv3.transform, "Station_Toilet", new Vector3(0.68f, 0.98f, -2.42f), CabinStationType.Toilet, 1.20f);
            AddBox(toiletAnchor.transform, "Partition", new Vector3(-0.34f, 0.30f, 0.36f), new Vector3(0.68f, 0.84f, 0.06f), darkArmorMat);
            AddBox(toiletAnchor.transform, "ToiletBase", new Vector3(0.06f, -0.02f, 0f), new Vector3(0.32f, 0.26f, 0.42f), ceramicMat);
            AddBox(toiletAnchor.transform, "ToiletSeat", new Vector3(0.06f, 0.12f, 0.04f), new Vector3(0.34f, 0.05f, 0.36f), ceramicMat);
            AddBox(toiletAnchor.transform, "ToiletTank", new Vector3(0.06f, 0.24f, -0.18f), new Vector3(0.34f, 0.34f, 0.14f), ceramicMat);

            // Lv4-Lv5: Full Mobile Fortress lounge extension + Interactive Shower Stall + Energy Core
            rearBayLv4 = new GameObject("RearBay_Lv4");
            rearBayLv4.transform.SetParent(bodyRoot, false);
            rearBayLv4.transform.localScale = new Vector3(1.42f, 1.15f, 1.18f);
            AddBox(rearBayLv4.transform, "FloorFort", new Vector3(0f, 0.82f, -3.30f), new Vector3(2.38f, 0.06f, 1.10f), floorMat);
            AddBox(rearBayLv4.transform, "RoofFort", new Vector3(0f, 1.84f, -3.30f), new Vector3(2.46f, 0.12f, 1.18f), darkArmorMat);
            AddBox(rearBayLv4.transform, "WallFortL", new Vector3(-1.18f, 1.34f, -3.30f), new Vector3(0.10f, 1.00f, 1.10f), wallMat);
            AddBox(rearBayLv4.transform, "WallFortR", new Vector3(1.18f, 1.34f, -3.30f), new Vector3(0.10f, 1.00f, 1.10f), wallMat);
            AddBox(rearBayLv4.transform, "FortBackWall", new Vector3(0f, 1.34f, -3.84f), new Vector3(2.46f, 1.00f, 0.10f), darkArmorMat);

            // Interactive Shower Stall (right rear corner of Lv4)
            GameObject showerAnchor = CreateStation(rearBayLv4.transform, "Station_Shower", new Vector3(0.72f, 0.92f, -3.30f), CabinStationType.Shower, 1.25f);
            AddBox(showerAnchor.transform, "Tray", new Vector3(0f, -0.06f, 0f), new Vector3(0.80f, 0.08f, 0.80f), tileMat);
            AddBox(showerAnchor.transform, "GlassWall", new Vector3(-0.38f, 0.40f, 0f), new Vector3(0.05f, 0.86f, 0.78f), tileMat);
            AddBox(showerAnchor.transform, "Pipe", new Vector3(0.28f, 0.44f, -0.32f), new Vector3(0.04f, 0.84f, 0.04f), steelMat);
            AddBox(showerAnchor.transform, "ShowerHead", new Vector3(0.14f, 0.82f, -0.22f), new Vector3(0.18f, 0.05f, 0.18f), steelMat);

            AddBox(rearBayLv4.transform, "TacticalTable", new Vector3(-0.38f, 1.08f, -3.30f), new Vector3(0.92f, 0.44f, 0.62f), steelMat);
            AddBox(rearBayLv4.transform, "EnergyCoreLamp", new Vector3(0f, 1.72f, -3.25f), new Vector3(0.45f, 0.10f, 0.45f), cyanGlow);
        }

        private GameObject CreateStation(Transform parent, string stationName, Vector3 localPos, CabinStationType type, float radius)
        {
            GameObject go = new GameObject(stationName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            CabinStation st = go.AddComponent<CabinStation>();
            st.stationType = type;
            st.interactRadius = radius;
            return go;
        }

        public void RefreshVisuals()
        {
            if (!built) return;

            if (ramBumper != null)
            {
                ramBumper.SetActive(carArmorLvl >= 1);
                float ramScale = 1f + Mathf.Min(carArmorLvl - 1, 3) * 0.08f;
                ramBumper.transform.localScale = new Vector3(ramScale, ramScale, ramScale);
            }
            if (sideArmorL != null) sideArmorL.SetActive(carArmorLvl >= 2);
            if (sideArmorR != null) sideArmorR.SetActive(carArmorLvl >= 2);
            if (windowCage != null) windowCage.SetActive(carArmorLvl >= 2);
            if (roofRack != null) roofRack.SetActive(carArmorLvl >= 3);

            if (extraTankL != null) extraTankL.SetActive(carFuelLvl >= 1);
            if (extraTankR != null) extraTankR.SetActive(carFuelLvl >= 1);

            if (exhaustL != null)
            {
                exhaustL.SetActive(carSpeedLvl >= 1);
                exhaustL.transform.localScale = new Vector3(0.20f + Mathf.Min(carSpeedLvl - 1, 4) * 0.03f, 0.20f + Mathf.Min(carSpeedLvl - 1, 4) * 0.03f, 0.45f + Mathf.Min(carSpeedLvl - 1, 4) * 0.08f);
            }
            if (exhaustR != null)
            {
                exhaustR.SetActive(carSpeedLvl >= 1);
                exhaustR.transform.localScale = new Vector3(0.20f + Mathf.Min(carSpeedLvl - 1, 4) * 0.03f, 0.20f + Mathf.Min(carSpeedLvl - 1, 4) * 0.03f, 0.45f + Mathf.Min(carSpeedLvl - 1, 4) * 0.08f);
            }

            if (turretRoot != null) turretRoot.SetActive(turretUnlocked);
            if (sssShieldSphere != null) sssShieldSphere.SetActive(sssShieldActive);

            // Expanding rear cabin modules as car levels up (Lv2+ opens rear walkway!)
            if (rearBayLv2 != null) rearBayLv2.SetActive(carLevel >= 2);
            if (rearBayLv3 != null) rearBayLv3.SetActive(carLevel >= 3);
            if (rearBayLv4 != null) rearBayLv4.SetActive(carLevel >= 4);

            // Open rear bulkhead partition inside CarInteriorRoot when rear cabin unlocks at Lv2+
            if (bodyRoot != null)
            {
                Transform interior = bodyRoot.Find("CarInteriorRoot");
                if (interior != null)
                {
                    bool showRearWall = carLevel < 2;
                    string[] rearWallNames = { "RearWallLower", "RearWallTop", "RearBarH", "RearBarV_-2", "RearBarV_-1", "RearBarV_0", "RearBarV_1", "RearBarV_2" };
                    for (int i = 0; i < rearWallNames.Length; i++)
                    {
                        Transform t = interior.Find(rearWallNames[i]);
                        if (t != null) t.gameObject.SetActive(showRearWall);
                    }
                    // Hide BackWall of Lv2 once Lv3 extends behind it
                    Transform lv2Back = rearBayLv2 != null ? rearBayLv2.transform.Find("BackWall") : null;
                    if (lv2Back != null) lv2Back.gameObject.SetActive(carLevel < 3);
                }
            }

            // Auto-scale turret fire rate & damage with crystal upgrade levels
            turretFireInterval = Mathf.Max(0.16f, 0.58f - Mathf.Max(0, carTurretLvl - 1) * 0.07f);
            turretDamage = 24f + Mathf.Max(0, carTurretLvl - 1) * 8f;

            UpdateSocketCrystalVisual();
            UpdateExteriorVehicleModel3D();
        }

        private void UpdateExteriorVehicleModel3D()
        {
            ModelAssetLibrary lib = ModelAssetLibrary.Load();
            if (lib == null) return;

            int targetStage = carLevel >= 4 ? 4 : (carLevel == 3 ? 3 : (carLevel == 2 ? 2 : 0));
            if (exteriorModel3D != null && exteriorModelLevel == targetStage) return;

            GameObject prefab = lib.GetVehicleForLevel(carLevel);
            if (prefab == null) return;

            if (exteriorModel3D != null) Destroy(exteriorModel3D);
            exteriorModelLevel = targetStage;

            // Hide ALL leftover old procedural car body & wheel visuals so only the real 3D FBX shows
            Transform oldStylized = bodyRoot.Find("StylizedCarRoot");
            if (oldStylized != null) oldStylized.gameObject.SetActive(false);

            Renderer[] carRenderers = transform.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < carRenderers.Length; i++)
            {
                Renderer r = carRenderers[i];
                if (r == null) continue;
                Transform t = r.transform;
                // Keep our interior, expanding rear cabin bays, and crystal fortress attachments
                if (bodyRoot != null)
                {
                    Transform interior = bodyRoot.Find("CarInteriorRoot");
                    if (interior != null && t.IsChildOf(interior)) continue;
                    if (rearBayLv2 != null && t.IsChildOf(rearBayLv2.transform)) continue;
                    if (rearBayLv3 != null && t.IsChildOf(rearBayLv3.transform)) continue;
                    if (rearBayLv4 != null && t.IsChildOf(rearBayLv4.transform)) continue;
                    if (ramBumper != null && t.IsChildOf(ramBumper.transform)) continue;
                    if (roofRack != null && t.IsChildOf(roofRack.transform)) continue;
                    if (turretRoot != null && t.IsChildOf(turretRoot.transform)) continue;
                    if (t.name.StartsWith("Fortress_")) continue;
                }
                r.enabled = false;
            }

            exteriorModel3D = Instantiate(prefab, bodyRoot);
            exteriorModel3D.name = "ExteriorVehicleModel3D";
            exteriorModel3D.transform.localPosition = Vector3.zero;
            exteriorModel3D.transform.localRotation = Quaternion.identity;

            // Ground the FBX model cleanly so tires rest flush at y = 0
            Renderer[] newRends = exteriorModel3D.GetComponentsInChildren<Renderer>(true);
            if (newRends.Length > 0)
            {
                Bounds b = newRends[0].bounds;
                for (int i = 1; i < newRends.Length; i++) b.Encapsulate(newRends[i].bounds);
                float bottomOffset = transform.position.y - b.min.y;
                exteriorModel3D.transform.localPosition += new Vector3(0f, bottomOffset, 0f);
            }

            Material shared = Resources.Load<Material>("ZombiePack_URP");
            if (shared != null)
            {
                for (int i = 0; i < newRends.Length; i++)
                {
                    if (newRends[i].sharedMaterial == null || newRends[i].sharedMaterial.shader == null || newRends[i].sharedMaterial.shader.name == "Standard")
                    {
                        newRends[i].sharedMaterial = shared;
                    }
                }
            }

            // Re-hide exterior mesh if camera is currently inside the car so it doesn't clip the interior
            CameraFollow cf = FindFirstObjectByType<CameraFollow>();
            if (cf != null && cf.IsInsideCar)
            {
                exteriorModel3D.SetActive(false);
            }
        }

        private void UpdateSocketCrystalVisual()
        {
            if (bodyRoot == null) return;
            Transform gem = bodyRoot.Find("CarInteriorRoot/CrystalSocketBoard/SocketCrystalGem");
            if (gem == null) return;

            float scale = carLevel <= 0 ? 0.045f : (0.068f + carLevel * 0.008f);
            gem.localScale = new Vector3(scale, scale, scale);

            Renderer rend = gem.GetComponent<Renderer>();
            if (rend == null) return;

            Color c = LootTable.GetCrystalColorForLevel(carLevel);
            Material mat = rend.material;
            mat.color = c;
            if (mat.HasProperty("_EmissionColor"))
            {
                if (carLevel > 0)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", c * (1.2f + carLevel * 0.25f));
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        public string GetFortressTierName()
        {
            if (carLevel >= 5) return "PHÁO ĐÀI BẤT BẠI (Lv5)";
            if (carLevel == 4) return "Thiết Giáp Mạt Thế (Lv4)";
            if (carLevel == 3) return "Xe Chiến Đấu Biến Dị (Lv3)";
            if (carLevel == 2) return "Xe Cải Tạo Hạng Nặng (Lv2)";
            if (carLevel == 1) return "Xe Cải Tạo (Lv1)";
            return "Xe Bình Thường (Lv0)";
        }

        private void Update()
        {
            if (!built) return;
            RefreshVisuals();

            if (!turretUnlocked || turretHead == null) return;

            turretCooldown -= Time.deltaTime;
            EnemyAI nearestEnemy = FindNearestEnemy();
            if (nearestEnemy == null) return;

            Vector3 toEnemy = nearestEnemy.transform.position - turretHead.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude < 0.01f) return;

            Quaternion targetWorldRot = Quaternion.LookRotation(toEnemy.normalized, Vector3.up);
            turretHead.rotation = Quaternion.Slerp(turretHead.rotation, targetWorldRot, Time.deltaTime * 10f);

            if (turretCooldown <= 0f)
            {
                turretCooldown = turretFireInterval;
                Vector3 muzzle = turretHead.position + turretHead.forward * 1.1f;
                Projectile.Spawn(muzzle, toEnemy.normalized, 42f, turretDamage, true, new Color(0.25f, 0.94f, 1.0f));
            }
        }

        private EnemyAI FindNearestEnemy()
        {
            EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            EnemyAI best = null;
            float bestDist = turretRange;

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyAI e = enemies[i];
                if (e == null || e.IsDead) continue;
                float d = Vector3.Distance(transform.position, e.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }

            return best;
        }

        private GameObject AddBox(Transform parent, string partName, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go;
        }
    }
}
