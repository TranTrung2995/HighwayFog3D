using System.Collections.Generic;
using UnityEngine;

namespace HighwayFog3D
{
    public class LootChest : MonoBehaviour
    {
        public ChestTier tier = ChestTier.Wood;
        public bool IsOpened { get; private set; }
        public int InitialCapacity { get; private set; }
        public readonly List<LootItemDefinition> containedItems = new List<LootItemDefinition>();

        public bool IsEmpty => IsOpened && containedItems.Count == 0;

        [Header("Visuals")]
        public Transform lidTransform;
        public Renderer bodyRenderer;
        public Renderer trimRenderer;
        public Light glowLight;

        private float baseY;
        private float lidTargetAngle;
        private float currentLidAngle;

        private void Awake()
        {
            baseY = transform.localPosition.y;
            ApplyTierVisuals();
            TryAttach3DChestModel();
        }

        private void TryAttach3DChestModel()
        {
            if (transform.Find("ChestModel3D") != null) return;
            ModelAssetLibrary lib = ModelAssetLibrary.Load();
            if (lib == null) return;
            GameObject prefab = (tier == ChestTier.Gold || tier == ChestTier.Silver) ? lib.chestSpecial : lib.chestNormal;
            if (prefab == null) return;

            Renderer[] oldRends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < oldRends.Length; i++) oldRends[i].enabled = false;

            GameObject model = Instantiate(prefab, transform);
            model.name = "ChestModel3D";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            Material shared = Resources.Load<Material>("ZombiePack_URP");
            if (shared != null)
            {
                Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i].sharedMaterial == null || rends[i].sharedMaterial.shader == null || rends[i].sharedMaterial.shader.name == "Standard")
                    {
                        rends[i].sharedMaterial = shared;
                    }
                }
            }
        }

        public void Configure(ChestTier newTier)
        {
            tier = newTier;
            IsOpened = false;
            InitialCapacity = 0;
            containedItems.Clear();
            lidTargetAngle = 0f;
            currentLidAngle = 0f;
            if (lidTransform != null)
            {
                lidTransform.localRotation = Quaternion.identity;
            }
            ApplyTierVisuals();
        }

        private void ApplyTierVisuals()
        {
            Color bodyColor = LootTable.GetTierColor(tier);
            Color trimColor = LootTable.GetTierTrimColor(tier);

            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                bodyRenderer.material.color = bodyColor;
            }
            if (trimRenderer != null && trimRenderer.material != null)
            {
                trimRenderer.material.color = trimColor;
            }
            if (glowLight != null)
            {
                glowLight.color = trimColor;
                glowLight.intensity = tier == ChestTier.Gold ? 2.6f :
                                      tier == ChestTier.Silver ? 1.8f :
                                      tier == ChestTier.Bronze ? 1.1f : 0.4f;
                glowLight.enabled = !IsEmpty;
            }
        }

        private void Update()
        {
            if (lidTransform != null)
            {
                currentLidAngle = lidTargetAngle;
                lidTransform.localRotation = Quaternion.Euler(-currentLidAngle, 0f, 0f);
            }

            if (!IsEmpty && glowLight != null)
            {
                float baseIntensity = tier == ChestTier.Gold ? 2.6f :
                                      tier == ChestTier.Silver ? 1.8f :
                                      tier == ChestTier.Bronze ? 1.1f : 0.4f;
                glowLight.intensity = baseIntensity;
            }
        }

        public bool OpenContainer()
        {
            bool firstTime = !IsOpened;
            if (firstTime)
            {
                IsOpened = true;
                lidTargetAngle = 110f;
                containedItems.Clear();
                List<LootItemDefinition> rolled = LootTable.RollItems(tier);
                containedItems.AddRange(rolled);
                InitialCapacity = Mathf.Max(8, rolled.Count);
            }

            if (IsEmpty && glowLight != null)
            {
                glowLight.enabled = false;
            }

            return firstTime;
        }

        public void RemoveItemAt(int index)
        {
            if (index < 0 || index >= containedItems.Count) return;
            containedItems.RemoveAt(index);
            if (IsEmpty && glowLight != null)
            {
                glowLight.enabled = false;
            }
        }

        public string GetPromptText()
        {
            if (IsOpened)
            {
                return $"[E] Xem {LootTable.GetTierDisplayName(tier)} ({containedItems.Count} món)";
            }
            return $"[E] Mở {LootTable.GetTierDisplayName(tier)}";
        }
    }
}
