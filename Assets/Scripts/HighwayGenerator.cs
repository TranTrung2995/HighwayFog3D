using System.Collections.Generic;
using UnityEngine;

namespace HighwayFog3D
{
    public class HighwayGenerator : MonoBehaviour
    {
        [Header("Generation Settings")]
        public float segmentLength = 40f;
        public float roadWidth = 14f;
        public float shoulderWidth = 6f;
        public int segmentsAhead = 7;
        public int segmentsBehind = 2;

        private readonly List<GameObject> activeSegments = new List<GameObject>();
        private float nextSpawnZ;

        private Material roadMat;
        private Material groundMat;
        private Material lineMat;
        private Material railMat;
        private Material obstacleMat;
        private Material treeTrunkMat;
        private Material treeLeafMat;

        private void EnsureMaterials()
        {
            if (roadMat != null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            roadMat = new Material(shader) { color = Color.white, mainTexture = ProceduralTextures.GetAsphaltTexture() };
            roadMat.mainTextureScale = new Vector2(1f, 3f);
            if (roadMat.HasProperty("_Smoothness")) roadMat.SetFloat("_Smoothness", 0.22f);

            groundMat = new Material(shader) { color = Color.white, mainTexture = ProceduralTextures.GetWastelandTexture() };
            groundMat.mainTextureScale = new Vector2(18f, 3f);
            if (groundMat.HasProperty("_Smoothness")) groundMat.SetFloat("_Smoothness", 0.06f);

            lineMat = new Material(shader) { color = new Color(0.98f, 0.86f, 0.32f) };
            railMat = new Material(shader) { color = new Color(0.72f, 0.74f, 0.78f) };
            if (railMat.HasProperty("_Metallic")) railMat.SetFloat("_Metallic", 0.6f);
            obstacleMat = new Material(shader) { color = new Color(0.58f, 0.22f, 0.16f) };
            treeTrunkMat = new Material(shader) { color = new Color(0.32f, 0.20f, 0.12f) };
            treeLeafMat = new Material(shader) { color = new Color(0.18f, 0.40f, 0.20f) };
        }

        public void ResetRoad(float startZ)
        {
            EnsureMaterials();

            for (int i = 0; i < activeSegments.Count; i++)
            {
                if (activeSegments[i] != null) Destroy(activeSegments[i]);
            }
            activeSegments.Clear();

            nextSpawnZ = startZ - segmentLength;
            for (int i = 0; i < segmentsAhead + segmentsBehind; i++)
            {
                SpawnSegment(nextSpawnZ, i <= 2);
                nextSpawnZ += segmentLength;
            }
        }

        public void UpdateRoad(float playerZ)
        {
            float spawnThreshold = playerZ + segmentsAhead * segmentLength;
            while (nextSpawnZ < spawnThreshold)
            {
                SpawnSegment(nextSpawnZ, false);
                nextSpawnZ += segmentLength;
            }

            float destroyZ = playerZ - segmentsBehind * segmentLength;
            for (int i = activeSegments.Count - 1; i >= 0; i--)
            {
                GameObject seg = activeSegments[i];
                if (seg == null)
                {
                    activeSegments.RemoveAt(i);
                    continue;
                }
                if (seg.transform.position.z + segmentLength < destroyZ)
                {
                    Destroy(seg);
                    activeSegments.RemoveAt(i);
                }
            }
        }

        private void SpawnSegment(float zPos, bool isSafeZone)
        {
            GameObject root = new GameObject($"HighwaySegment_{Mathf.RoundToInt(zPos)}");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(0f, 0f, zPos);

            float centerZ = segmentLength * 0.5f;

            // Wide open desert / wasteland terrain with highway as center landmark
            CreateBox(root.transform, "Ground", new Vector3(0f, -0.15f, centerZ),
                new Vector3(roadWidth + shoulderWidth * 2f + 320f, 0.2f, segmentLength), groundMat, false);

            // Asphalt highway surface
            CreateBox(root.transform, "Road", new Vector3(0f, -0.05f, centerZ),
                new Vector3(roadWidth, 0.1f, segmentLength), roadMat, false);

            // Dashed lane markings (3 lanes => 2 divider lines)
            float[] laneDividers = { -roadWidth / 6f, roadWidth / 6f };
            for (int d = 0; d < laneDividers.Length; d++)
            {
                for (float z = 3f; z < segmentLength; z += 8f)
                {
                    CreateBox(root.transform, "Dash", new Vector3(laneDividers[d], 0.01f, z),
                        new Vector3(0.22f, 0.02f, 4f), lineMat, false);
                }
            }

            // Sparse roadside marker posts (open highway — no solid wall blocking exploration)
            float postX = roadWidth * 0.5f + 2.4f;
            for (float z = 4f; z < segmentLength; z += 14f)
            {
                CreateBox(root.transform, "MarkerLeft", new Vector3(-postX, 0.45f, z),
                    new Vector3(0.18f, 0.9f, 0.18f), railMat, false);
                CreateBox(root.transform, "MarkerRight", new Vector3(postX, 0.45f, z),
                    new Vector3(0.18f, 0.9f, 0.18f), railMat, false);
            }

            // Trees scattered wide across both sides of the map
            for (int i = 0; i < 12; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = side * (postX + Random.Range(5f, 85f));
                float z = Random.Range(2f, segmentLength - 2f);
                SpawnTree(root.transform, new Vector3(x, 0f, z));
            }

            // Spawn starter chests & early POIs so player immediately sees landmarks to raid
            if (isSafeZone)
            {
                if (Mathf.Abs(zPos - 0f) < 5f)
                {
                    SpawnChest(root.transform, new Vector3(4.2f, 0f, 22f), ChestTier.Wood);
                    SpawnChest(root.transform, new Vector3(-4.6f, 0f, 34f), ChestTier.Bronze);
                }
                else if (Mathf.Abs(zPos - segmentLength) < 5f)
                {
                    POIGenerator.SpawnPOI(root.transform, new Vector3(26f, 0f, 20f), POIType.SurvivorCamp, zPos, SpawnChest);
                }
                return;
            }

            // Guaranteed Gas Station early on the left side
            if (Mathf.Abs(zPos - segmentLength * 2f) < 5f)
            {
                POIGenerator.SpawnPOI(root.transform, new Vector3(-28f, 0f, 20f), POIType.GasStation, zPos, SpawnChest);
            }
            else if (Random.value < 0.55f)
            {
                // Spawn random POIs along both sides of the highway
                float side = Random.value < 0.5f ? -1f : 1f;
                float x = side * Random.Range(24f, 46f);
                POIType type = (POIType)Random.Range(0, 4);
                POIGenerator.SpawnPOI(root.transform, new Vector3(x, 0f, 20f), type, Mathf.Max(0f, zPos), SpawnChest);
            }

            // Spawn road obstacles (wrecked cars / barricades)
            int obstacleCount = Random.value < 0.72f ? Random.Range(1, 3) : 0;
            float[] laneCenters = { -roadWidth / 3f, 0f, roadWidth / 3f };
            for (int i = 0; i < obstacleCount; i++)
            {
                float x = laneCenters[Random.Range(0, laneCenters.Length)];
                float z = Random.Range(6f, segmentLength - 6f);
                GameObject wreck = CreateBox(root.transform, "WreckObstacle", new Vector3(x, 0.75f, z),
                    new Vector3(2.1f, 1.5f, 4.4f), obstacleMat, true);
                wreck.tag = "Obstacle";
                BoxCollider col = wreck.GetComponent<BoxCollider>();
                if (col != null) col.isTrigger = true;
            }

            // Spawn 1-2 loot chests near the highway
            int chestCount = Random.value < 0.45f ? 2 : 1;
            for (int i = 0; i < chestCount; i++)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                float x = side * Random.Range(roadWidth * 0.5f - 1.2f, roadWidth * 0.5f + 4.5f);
                float z = Random.Range(5f, segmentLength - 5f);
                ChestTier tier = LootTable.RollTier(Mathf.Max(0f, zPos));
                SpawnChest(root.transform, new Vector3(x, 0f, z), tier);
            }

            // Spawn 1-2 extra off-road chests further out to reward exploring the wide map
            int offRoadChests = Random.value < 0.65f ? Random.Range(1, 3) : 0;
            for (int i = 0; i < offRoadChests; i++)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                float x = side * Random.Range(14f, 62f);
                float z = Random.Range(4f, segmentLength - 4f);
                // Slightly better chance of rarer chests off-road
                ChestTier tier = LootTable.RollTier(Mathf.Max(0f, zPos) + 350f);
                SpawnChest(root.transform, new Vector3(x, 0f, z), tier);
            }

            activeSegments.Add(root);
        }

        private void SpawnTree(Transform parent, Vector3 localPos)
        {
            GameObject tree = new GameObject("Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPos;

            CreateBox(tree.transform, "Trunk", new Vector3(0f, 1.6f, 0f), new Vector3(0.55f, 3.2f, 0.55f), treeTrunkMat, true);

            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Crown";
            crown.transform.SetParent(tree.transform, false);
            crown.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            float scale = Random.Range(2.4f, 3.8f);
            crown.transform.localScale = new Vector3(scale, scale * 0.85f, scale);
            crown.GetComponent<Renderer>().sharedMaterial = treeLeafMat;
            Collider col = crown.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }

        private void SpawnChest(Transform parent, Vector3 localPos, ChestTier tier)
        {
            GameObject chestObj = new GameObject($"LootChest_{tier}");
            chestObj.transform.SetParent(parent, false);
            chestObj.transform.localPosition = localPos;

            // Trigger collider for easy interaction detection
            BoxCollider trigger = chestObj.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.55f, 0f);
            trigger.size = new Vector3(1.6f, 1.2f, 1.2f);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(chestObj.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = new Vector3(1.2f, 0.7f, 0.8f);
            body.GetComponent<Renderer>().material = new Material(shader);
            Destroy(body.GetComponent<Collider>());

            GameObject lidPivot = new GameObject("LidPivot");
            lidPivot.transform.SetParent(chestObj.transform, false);
            lidPivot.transform.localPosition = new Vector3(0f, 0.7f, 0.4f);

            GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lid.name = "Lid";
            lid.transform.SetParent(lidPivot.transform, false);
            lid.transform.localPosition = new Vector3(0f, 0.14f, -0.4f);
            lid.transform.localScale = new Vector3(1.26f, 0.28f, 0.86f);
            lid.GetComponent<Renderer>().material = new Material(shader);
            Destroy(lid.GetComponent<Collider>());

            GameObject lightObj = new GameObject("Glow");
            lightObj.transform.SetParent(chestObj.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            Light glow = lightObj.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 9.5f;

            LootChest chest = chestObj.AddComponent<LootChest>();
            chest.lidTransform = lidPivot.transform;
            chest.bodyRenderer = body.GetComponent<Renderer>();
            chest.trimRenderer = lid.GetComponent<Renderer>();
            chest.glowLight = glow;
            chest.Configure(tier);
        }

        private GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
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
                if (col != null) Destroy(col);
            }
            return box;
        }
    }
}
