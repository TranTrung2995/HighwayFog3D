using UnityEngine;

namespace HighwayFog3D
{
    public enum POIType
    {
        GasStation,
        Warehouse,
        SurvivorCamp,
        Scrapyard
    }

    public class POIZone : MonoBehaviour
    {
        public string poiDisplayName = "Khu bỏ hoang";
        private bool announced;

        private void OnTriggerEnter(Collider other)
        {
            if (announced) return;
            if (other.GetComponentInParent<CarController>() != null || other.GetComponentInParent<PlayerController>() != null)
            {
                announced = true;
                SurvivalStats stats = FindFirstObjectByType<SurvivalStats>();
                if (stats != null)
                {
                    stats.ShowToast($"Đã tới khu vực: {poiDisplayName}");
                }
            }
        }
    }

    public static class POIGenerator
    {
        private static Material concreteMat;
        private static Material wallMat;
        private static Material roofMat;
        private static Material redMat;
        private static Material woodMat;
        private static Material tentMat;
        private static Material metalDarkMat;
        private static Material fireMat;
        private static Material beaconMat;

        private static void EnsureMaterials()
        {
            if (concreteMat != null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            concreteMat = new Material(shader) { color = new Color(0.46f, 0.45f, 0.43f) };
            wallMat = new Material(shader) { color = new Color(0.58f, 0.54f, 0.48f) };
            roofMat = new Material(shader) { color = new Color(0.28f, 0.30f, 0.34f) };
            redMat = new Material(shader) { color = new Color(0.76f, 0.20f, 0.18f) };
            woodMat = new Material(shader) { color = new Color(0.48f, 0.32f, 0.18f) };
            tentMat = new Material(shader) { color = new Color(0.26f, 0.44f, 0.28f) };
            metalDarkMat = new Material(shader) { color = new Color(0.24f, 0.26f, 0.30f) };
            fireMat = new Material(shader) { color = new Color(1.00f, 0.56f, 0.12f) };
            beaconMat = new Material(shader) { color = new Color(1.00f, 0.84f, 0.26f) };
        }

        public static GameObject SpawnPOI(Transform parent, Vector3 localPos, POIType type, float distanceMeters, System.Action<Transform, Vector3, ChestTier> spawnChestCallback)
        {
            EnsureMaterials();

            GameObject root = new GameObject($"POI_{type}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            // Face slightly toward the central highway (x = 0)
            float faceY = localPos.x >= 0f ? -90f : 90f;
            root.transform.localRotation = Quaternion.Euler(0f, faceY, 0f);

            POIZone zone = root.AddComponent<POIZone>();
            BoxCollider zoneCol = root.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.center = new Vector3(0f, 2f, 0f);
            zoneCol.size = new Vector3(20f, 5f, 20f);

            switch (type)
            {
                case POIType.GasStation:
                    zone.poiDisplayName = "Trạm xăng bỏ hoang";
                    BuildGasStation(root.transform, distanceMeters, spawnChestCallback);
                    break;
                case POIType.Warehouse:
                    zone.poiDisplayName = "Nhà kho hoang";
                    BuildWarehouse(root.transform, distanceMeters, spawnChestCallback);
                    break;
                case POIType.SurvivorCamp:
                    zone.poiDisplayName = "Lán trại sinh tồn";
                    BuildSurvivorCamp(root.transform, distanceMeters, spawnChestCallback);
                    break;
                case POIType.Scrapyard:
                    zone.poiDisplayName = "Bãi xe phế liệu";
                    BuildScrapyard(root.transform, distanceMeters, spawnChestCallback);
                    break;
            }

            return root;
        }

        private static void BuildGasStation(Transform root, float distanceMeters, System.Action<Transform, Vector3, ChestTier> spawnChest)
        {
            // Concrete pad
            AddBox(root, "Pad", new Vector3(0f, -0.02f, 0f), new Vector3(16f, 0.14f, 18f), concreteMat, false);

            // Canopy roof & 4 pillars (solid pillars, passable roof/pad)
            AddBox(root, "Canopy", new Vector3(0f, 4.6f, 2.2f), new Vector3(12f, 0.45f, 10f), redMat, false);
            AddBox(root, "CanopyTrim", new Vector3(0f, 4.9f, 2.2f), new Vector3(12.2f, 0.2f, 10.2f), concreteMat, false);
            AddBox(root, "PillarFL", new Vector3(-4.8f, 2.3f, 5.8f), new Vector3(0.45f, 4.6f, 0.45f), concreteMat, true);
            AddBox(root, "PillarFR", new Vector3(4.8f, 2.3f, 5.8f), new Vector3(0.45f, 4.6f, 0.45f), concreteMat, true);
            AddBox(root, "PillarBL", new Vector3(-4.8f, 2.3f, -1.4f), new Vector3(0.45f, 4.6f, 0.45f), concreteMat, true);
            AddBox(root, "PillarBR", new Vector3(4.8f, 2.3f, -1.4f), new Vector3(0.45f, 4.6f, 0.45f), concreteMat, true);

            // Fuel pumps (solid)
            AddBox(root, "Pump1", new Vector3(-2.1f, 1.0f, 2.2f), new Vector3(0.9f, 2.0f, 0.8f), redMat, true);
            AddBox(root, "Pump2", new Vector3(2.1f, 1.0f, 2.2f), new Vector3(0.9f, 2.0f, 0.8f), redMat, true);

            // Small shop building at back (solid walls)
            AddBox(root, "ShopBack", new Vector3(0f, 1.8f, -6.8f), new Vector3(10f, 3.6f, 0.4f), wallMat, true);
            AddBox(root, "ShopLeft", new Vector3(-4.8f, 1.8f, -4.8f), new Vector3(0.4f, 3.6f, 4.0f), wallMat, true);
            AddBox(root, "ShopRight", new Vector3(4.8f, 1.8f, -4.8f), new Vector3(0.4f, 3.6f, 4.0f), wallMat, true);
            AddBox(root, "ShopRoof", new Vector3(0f, 3.7f, -4.8f), new Vector3(10.6f, 0.35f, 4.6f), roofMat, false);

            // Tall sign beacon visible from highway
            AddBox(root, "SignPost", new Vector3(6.8f, 4.0f, 7.2f), new Vector3(0.35f, 8.0f, 0.35f), metalDarkMat, true);
            AddBox(root, "SignBoard", new Vector3(6.8f, 7.6f, 7.2f), new Vector3(2.6f, 1.4f, 0.35f), redMat, false);
            AddPointLight(root, new Vector3(0f, 4.1f, 2.2f), new Color(1f, 0.86f, 0.56f), 16f, 2.2f);
            AddPointLight(root, new Vector3(6.8f, 7.6f, 7.2f), new Color(1f, 0.72f, 0.28f), 14f, 2.0f);

            // Guaranteed rich loot inside gas station
            spawnChest(root, new Vector3(0f, 0.05f, 2.2f), ChestTier.Bronze);
            spawnChest(root, new Vector3(-3.0f, 0.05f, -5.0f), LootTable.RollTier(distanceMeters + 500f));
            spawnChest(root, new Vector3(3.0f, 0.05f, -5.0f), Random.value < 0.38f ? ChestTier.Gold : ChestTier.Silver);

            SpawnGuard(root, new Vector3(-4.5f, 0f, 4.5f), spawnChest);
            SpawnGuard(root, new Vector3(4.5f, 0f, -1.5f), spawnChest);
        }

        private static void BuildWarehouse(Transform root, float distanceMeters, System.Action<Transform, Vector3, ChestTier> spawnChest)
        {
            AddBox(root, "Floor", new Vector3(0f, -0.02f, 0f), new Vector3(16f, 0.14f, 16f), concreteMat, false);
            AddBox(root, "WallBack", new Vector3(0f, 2.4f, -7.8f), new Vector3(16f, 4.8f, 0.45f), wallMat, true);
            AddBox(root, "WallLeft", new Vector3(-7.8f, 2.4f, 0f), new Vector3(0.45f, 4.8f, 16f), wallMat, true);
            AddBox(root, "WallRight", new Vector3(7.8f, 2.4f, 0f), new Vector3(0.45f, 4.8f, 16f), wallMat, true);
            AddBox(root, "Roof", new Vector3(0f, 4.9f, -1.5f), new Vector3(16.6f, 0.4f, 13.5f), roofMat, false);

            // Storage crates inside (solid cover)
            AddBox(root, "Crate1", new Vector3(-5.2f, 0.9f, -4.5f), new Vector3(2.2f, 1.8f, 2.2f), woodMat, true);
            AddBox(root, "Crate2", new Vector3(-5.2f, 0.9f, -1.8f), new Vector3(1.8f, 1.8f, 1.8f), woodMat, true);
            AddBox(root, "Crate3", new Vector3(5.2f, 1.1f, -4.2f), new Vector3(2.6f, 2.2f, 2.2f), metalDarkMat, true);

            AddPointLight(root, new Vector3(0f, 4.2f, 2.5f), new Color(0.85f, 0.92f, 1.0f), 16f, 2.0f);
            AddBox(root, "Beacon", new Vector3(0f, 5.6f, 4.8f), new Vector3(1.2f, 0.5f, 0.5f), beaconMat, false);

            spawnChest(root, new Vector3(0f, 0.05f, -5.2f), Random.value < 0.42f ? ChestTier.Gold : ChestTier.Silver);
            spawnChest(root, new Vector3(-3.2f, 0.05f, 1.2f), ChestTier.Bronze);
            spawnChest(root, new Vector3(4.2f, 0.05f, 1.5f), LootTable.RollTier(distanceMeters + 450f));

            SpawnGuard(root, new Vector3(-2.5f, 0f, 4.5f), spawnChest);
            SpawnGuard(root, new Vector3(3.0f, 0f, -3.5f), spawnChest);
        }

        private static void BuildSurvivorCamp(Transform root, float distanceMeters, System.Action<Transform, Vector3, ChestTier> spawnChest)
        {
            // Campfire ring in center
            AddBox(root, "FireLogs1", new Vector3(0f, 0.18f, 0f), new Vector3(1.4f, 0.24f, 0.28f), woodMat, false);
            AddBox(root, "FireLogs2", new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.24f, 1.4f), woodMat, false);
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "CampfireFlame";
            flame.transform.SetParent(root, false);
            flame.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            flame.transform.localScale = new Vector3(0.75f, 1.1f, 0.75f);
            flame.GetComponent<Renderer>().sharedMaterial = fireMat;
            Object.Destroy(flame.GetComponent<Collider>());
            AddPointLight(root, new Vector3(0f, 1.6f, 0f), new Color(1.0f, 0.62f, 0.22f), 18f, 3.0f);

            // Two tents (solid)
            AddBox(root, "Tent1", new Vector3(-4.2f, 1.1f, -3.0f), new Vector3(3.4f, 2.2f, 4.2f), tentMat, true);
            AddBox(root, "Tent2", new Vector3(4.4f, 1.0f, -2.5f), new Vector3(3.0f, 2.0f, 3.8f), woodMat, true);

            // Sitting logs (solid)
            AddBox(root, "Bench1", new Vector3(0f, 0.28f, 2.6f), new Vector3(2.8f, 0.45f, 0.6f), woodMat, true);
            AddBox(root, "Bench2", new Vector3(-2.6f, 0.28f, 0.4f), new Vector3(0.6f, 0.45f, 2.4f), woodMat, true);

            spawnChest(root, new Vector3(-2.2f, 0f, -2.8f), LootTable.RollTier(distanceMeters + 250f));
            spawnChest(root, new Vector3(2.8f, 0f, 1.4f), Random.value < 0.35f ? ChestTier.Silver : ChestTier.Bronze);

            SpawnGuard(root, new Vector3(2.0f, 0f, 4.2f), spawnChest);
        }

        private static void BuildScrapyard(Transform root, float distanceMeters, System.Action<Transform, Vector3, ChestTier> spawnChest)
        {
            AddBox(root, "DirtPad", new Vector3(0f, -0.04f, 0f), new Vector3(16f, 0.1f, 16f), concreteMat, false);

            // 3 old wrecked cars forming a salvage lot (solid)
            AddBox(root, "Wreck1", new Vector3(-4.2f, 0.8f, -2.2f), new Vector3(2.2f, 1.5f, 4.4f), metalDarkMat, true);
            AddBox(root, "Wreck2", new Vector3(4.4f, 0.8f, -1.0f), new Vector3(2.2f, 1.5f, 4.4f), redMat, true);
            AddBox(root, "Wreck3", new Vector3(0.2f, 0.8f, -5.2f), new Vector3(4.4f, 1.5f, 2.2f), metalDarkMat, true);

            // Corner warning pole (solid)
            AddBox(root, "Pole", new Vector3(-6.2f, 2.8f, 5.2f), new Vector3(0.28f, 5.6f, 0.28f), metalDarkMat, true);
            AddBox(root, "Lamp", new Vector3(-6.2f, 5.7f, 5.2f), new Vector3(0.8f, 0.6f, 0.8f), beaconMat, false);
            AddPointLight(root, new Vector3(-6.2f, 5.7f, 5.2f), new Color(1.0f, 0.78f, 0.24f), 16f, 2.4f);

            spawnChest(root, new Vector3(-1.4f, 0.05f, 1.8f), ChestTier.Bronze);
            spawnChest(root, new Vector3(2.0f, 0.05f, -2.8f), Random.value < 0.35f ? ChestTier.Gold : ChestTier.Silver);

            SpawnGuard(root, new Vector3(-1.8f, 0f, 4.5f), spawnChest);
            if (Random.value < 0.6f)
            {
                SpawnGuard(root, new Vector3(3.2f, 0f, -3.2f), spawnChest);
            }
        }

        private static void SpawnGuard(Transform parent, Vector3 localPos, System.Action<Transform, Vector3, ChestTier> dropCallback)
        {
            GameObject enemyObj = new GameObject("RaiderGuard");
            enemyObj.transform.SetParent(parent, false);
            enemyObj.transform.localPosition = localPos;
            EnemyAI ai = enemyObj.AddComponent<EnemyAI>();
            ai.Initialize(enemyObj.transform.position, dropCallback);
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = box.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return box;
        }

        private static void AddPointLight(Transform parent, Vector3 localPos, Color color, float range, float intensity)
        {
            GameObject lightObj = new GameObject("POILight");
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = localPos;
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
        }
    }
}
