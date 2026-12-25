using UnityEngine;

namespace HighwayFog3D
{
    public class WorldLootItem : MonoBehaviour
    {
        public LootItemDefinition itemData;
        public bool IsPickedUp { get; private set; }

        private Vector3 startPos;
        private Vector3 landingPos;
        private float popElapsed;
        private const float PopDuration = 0.45f;
        private const float ArcHeight = 1.6f;

        private Transform visualTransform;
        private float spinPhase;

        public void Initialize(LootItemDefinition data, Vector3 spawnOrigin, Vector3 targetGroundPos)
        {
            itemData = data;
            IsPickedUp = false;
            startPos = spawnOrigin;
            landingPos = targetGroundPos;
            popElapsed = 0f;
            spinPhase = Random.Range(0f, Mathf.PI * 2f);

            transform.position = startPos;
            BuildVisual();

            BoxCollider trigger = gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.4f, 0f);
            trigger.size = new Vector3(1.1f, 1.1f, 1.1f);
        }

        private void BuildVisual()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader) { color = itemData.color };

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            visualTransform = visual.transform;

            GameObject mesh;
            switch (itemData.category)
            {
                case LootCategory.Water:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    mesh.transform.localScale = new Vector3(0.32f, 0.34f, 0.32f);
                    break;
                case LootCategory.Food:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    mesh.transform.localScale = new Vector3(0.46f, 0.34f, 0.38f);
                    break;
                case LootCategory.Fuel:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    mesh.transform.localScale = new Vector3(0.46f, 0.56f, 0.30f);
                    break;
                case LootCategory.Medical:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    mesh.transform.localScale = new Vector3(0.52f, 0.32f, 0.42f);
                    break;
                case LootCategory.Repair:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    mesh.transform.localScale = new Vector3(0.32f, 0.40f, 0.32f);
                    break;
                case LootCategory.Upgrade:
                case LootCategory.Special:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    mesh.transform.localScale = new Vector3(0.48f, 0.48f, 0.48f);
                    break;
                default:
                    mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    mesh.transform.localScale = Vector3.one * 0.4f;
                    break;
            }

            mesh.transform.SetParent(visual.transform, false);
            mesh.GetComponent<Renderer>().material = mat;
            Collider col = mesh.GetComponent<Collider>();
            if (col != null) Destroy(col);

            GameObject lightObj = new GameObject("ItemGlow");
            lightObj.transform.SetParent(visual.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            Light glow = lightObj.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = itemData.color;
            glow.range = 3.2f;
            glow.intensity = (itemData.category == LootCategory.Upgrade || itemData.category == LootCategory.Special) ? 1.8f : 0.9f;
        }

        private void Update()
        {
            if (IsPickedUp) return;

            if (popElapsed < PopDuration)
            {
                popElapsed = PopDuration;
                transform.position = landingPos;
            }

            if (visualTransform != null)
            {
                visualTransform.localPosition = new Vector3(0f, 0.45f, 0f);
            }
        }

        public LootItemDefinition Pickup()
        {
            IsPickedUp = true;
            Destroy(gameObject);
            return itemData;
        }

        public string GetPromptText()
        {
            return $"[E] Nhặt {itemData.displayName} ({itemData.EffectSummary})";
        }
    }
}
