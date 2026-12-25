using UnityEngine;
using UnityEngine.InputSystem;

namespace HighwayFog3D
{
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 7.5f;
        public float sprintSpeed = 10.5f;
        public float maxLateralX = 120f;

        [Header("Interaction")]
        public float interactRadius = 3.2f;
        public float itemPickupRadius = 2.8f;
        public float carEnterRadius = 4.2f;

        public string CurrentPrompt { get; private set; } = string.Empty;

        private SurvivalStats stats;
        private CarController car;
        private Inventory inventory;
        private InventoryUI inventoryUI;

        public void Initialize(SurvivalStats survivalStats, CarController targetCar, Inventory targetInventory, InventoryUI targetInventoryUI)
        {
            stats = survivalStats;
            car = targetCar;
            inventory = targetInventory;
            inventoryUI = targetInventoryUI;
            maxLateralX = Mathf.Max(maxLateralX, 120f);
            CurrentPrompt = string.Empty;
        }

        public void TickOnFoot(float dt, out bool wantsEnterCar)
        {
            wantsEnterCar = false;
            var kb = Keyboard.current;

            float moveX = 0f;
            float moveZ = 0f;
            bool sprint = false;
            bool interactPressed = false;
            bool trunkPressed = false;

            if (kb != null)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveZ += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveZ -= 1f;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                interactPressed = kb.eKey.wasPressedThisFrame;
                trunkPressed = kb.fKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame;
            }

            Vector3 inputDir = new Vector3(moveX, 0f, moveZ);
            if (inputDir.sqrMagnitude > 0.001f)
            {
                Vector3 dir = inputDir.normalized;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 camFwd = cam.transform.forward;
                    camFwd.y = 0f;
                    Vector3 camRight = cam.transform.right;
                    camRight.y = 0f;
                    if (camFwd.sqrMagnitude > 0.001f && camRight.sqrMagnitude > 0.001f)
                    {
                        dir = (camFwd.normalized * moveZ + camRight.normalized * moveX).normalized;
                    }
                }

                float buffMult = (stats != null && stats.HasSpeedBuff) ? 1.25f : 1.0f;
                float speedBonus = stats != null ? stats.playerSpeedBonus : 0f;
                float speed = ((sprint ? sprintSpeed : walkSpeed) + speedBonus) * buffMult;
                Vector3 prevPos = transform.position;
                Vector3 nextPos = prevPos + dir * (speed * dt);
                nextPos.x = Mathf.Clamp(nextPos.x, -maxLateralX, maxLateralX);
                nextPos.y = 0f;

                transform.position = ResolveSolidMove(prevPos, nextPos, 0.55f);

                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 14f);
                }
            }

            // Priority: 1. Nearest dropped loot item  2. Nearest unopened chest  3. Car
            WorldLootItem nearestItem = FindNearestLootItem();
            LootChest nearestChest = FindNearestChest();
            float distToCar = car != null ? Vector3.Distance(transform.position, car.transform.position) : float.MaxValue;

            if (nearestItem != null)
            {
                CurrentPrompt = nearestItem.GetPromptText();
                if (interactPressed)
                {
                    if (inventory != null)
                    {
                        if (inventory.AddItem(nearestItem.itemData))
                        {
                            LootItemDefinition picked = nearestItem.Pickup();
                            if (stats != null)
                            {
                                stats.RegisterItemPickedUp();
                                stats.ShowToast($"Đã cất {picked.displayName} vào balo ([Tab/B] để mở)");
                            }
                        }
                        else if (stats != null)
                        {
                            stats.ShowToast("Balo đã đầy! Nhấn [Tab/B] để mở và dùng bớt đồ.");
                        }
                    }
                    else
                    {
                        LootItemDefinition picked = nearestItem.Pickup();
                        if (stats != null) stats.ApplyLootItem(picked, false);
                    }
                }
            }
            else if (nearestChest != null)
            {
                CurrentPrompt = nearestChest.GetPromptText();
                if (interactPressed)
                {
                    bool firstOpen = nearestChest.OpenContainer();
                    if (firstOpen && stats != null)
                    {
                        stats.RegisterChestOpened();
                    }

                    if (inventoryUI != null)
                    {
                        inventoryUI.OpenWithChest(nearestChest);
                    }
                    else if (stats != null)
                    {
                        stats.ShowToast($"Đã mở {LootTable.GetTierDisplayName(nearestChest.tier)}");
                    }
                }
            }
            else if (distToCar <= carEnterRadius)
            {
                CurrentPrompt = "[E] Lên xe  |  [F] Cốp xe";
                if (interactPressed)
                {
                    wantsEnterCar = true;
                }
                else if (trunkPressed && inventoryUI != null)
                {
                    inventoryUI.OpenCarTrunk();
                }
            }
            else
            {
                CurrentPrompt = string.Empty;
            }
        }

        private WorldLootItem FindNearestLootItem()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, itemPickupRadius);
            WorldLootItem best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                WorldLootItem item = hits[i].GetComponentInParent<WorldLootItem>();
                if (item == null || item.IsPickedUp) continue;

                float d = Vector3.Distance(transform.position, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }

            return best;
        }

        private LootChest FindNearestChest()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, interactRadius);
            LootChest best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                LootChest chest = hits[i].GetComponentInParent<LootChest>();
                if (chest == null || chest.IsEmpty) continue;

                float d = Vector3.Distance(transform.position, chest.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = chest;
                }
            }

            return best;
        }

        private Vector3 ResolveSolidMove(Vector3 prevPos, Vector3 desiredPos, float radius)
        {
            // Allow escaping if player spawned slightly inside the car edge
            if (!HitsSolid(desiredPos, radius)) return desiredPos;

            // Smooth wall sliding: try moving along X only, then Z only
            Vector3 tryX = new Vector3(desiredPos.x, 0f, prevPos.z);
            if (!HitsSolid(tryX, radius)) return tryX;

            Vector3 tryZ = new Vector3(prevPos.x, 0f, desiredPos.z);
            if (!HitsSolid(tryZ, radius)) return tryZ;

            if (HitsCarBody(prevPos, radius) && !HitsWorldSolid(desiredPos, radius))
            {
                float prevDist = Vector3.Distance(prevPos, car.transform.position);
                float nextDist = Vector3.Distance(desiredPos, car.transform.position);
                if (nextDist > prevDist) return desiredPos;
            }

            return prevPos;
        }

        private bool HitsSolid(Vector3 pos, float radius)
        {
            if (HitsCarBody(pos, radius)) return true;
            return HitsWorldSolid(pos, radius);
        }

        private bool HitsWorldSolid(Vector3 pos, float radius)
        {
            Collider[] hits = Physics.OverlapSphere(pos + Vector3.up * 0.9f, radius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c.transform.IsChildOf(transform)) continue;
                if (car != null && c.transform.IsChildOf(car.transform)) continue;
                if (c.GetComponentInParent<EnemyAI>() != null) continue;
                return true;
            }
            return false;
        }

        private bool HitsCarBody(Vector3 worldPos, float radius)
        {
            if (car == null) return false;
            Vector3 local = car.transform.InverseTransformPoint(worldPos);

            CarFortressVisuals fv = car.GetComponent<CarFortressVisuals>();
            int carLvl = fv != null ? fv.carLevel : 0;

            float halfWidth = carLvl >= 4 ? 1.55f : (carLvl >= 2 ? 1.35f : 1.18f);
            float frontZ = 2.38f;
            float rearZ = carLvl >= 4 ? -4.45f : (carLvl == 3 ? -3.50f : (carLvl == 2 ? -2.65f : -2.35f));

            bool insideX = Mathf.Abs(local.x) < (halfWidth + radius);
            bool insideZ = local.z < (frontZ + radius) && local.z > (rearZ - radius);
            return insideX && insideZ;
        }
    }
}
