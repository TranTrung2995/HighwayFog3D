using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HighwayFog3D
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 drivingEyeOffset = new Vector3(-0.57f, 1.66f, 0.14f);
        public Vector3 onFootEyeOffset = new Vector3(0f, 1.58f, 0f);

        [Header("First-Person Look Settings")]
        public bool lockCursorForFreeLook = true;
        public float yawAngle = 0f;
        public float pitchAngle = 0f;
        public float minPitch = -75f;
        public float maxPitch = 75f;
        public float drivingMaxYawOffset = 85f;
        public float drivingMinPitch = -35f;
        public float drivingMaxPitch = 35f;
        public float lookSensitivity = 0.18f;

        public bool IsInsideCar => isDriving;
        public bool IsInDriverSeat { get; private set; } = true;
        public bool IsRoamingCabin { get; private set; } = false;
        public bool IsInRearCabin => IsRoamingCabin && cabinLocalPos.z < -0.55f;
        public Vector3 CabinLocalPos => cabinLocalPos;

        private bool isDriving = true;
        private int currentSeatIndex = 0; // 0 = Driver (left), 1 = Passenger (right)
        private Vector3 cabinLocalPos = new Vector3(-0.57f, 1.66f, 0.14f);
        private float drivingYawOffset = 0f;
        private float drivingPitch = 4f;
        private InventoryUI cachedInventoryUI;
        private CrystalBoardUI cachedCrystalBoardUI;
        private SurvivalStats cachedStats;
        private CarFortressVisuals cachedFortress;

        private Transform hiddenTarget;
        private GameObject activeInterior;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();

        private static readonly HashSet<string> CarCabPartsToHide = new HashSet<string>
        {
            "Cab", "Windshield", "RearGlass", "SideGlassL", "SideGlassR"
        };

        public void SetMode(Transform newTarget, bool driving)
        {
            RestoreHiddenRenderers();

            target = newTarget;
            isDriving = driving;

            if (isDriving)
            {
                currentSeatIndex = 0;
                IsInDriverSeat = true;
                IsRoamingCabin = false;
                cabinLocalPos = drivingEyeOffset;
                drivingYawOffset = 0f;
                drivingPitch = 4f;
            }
            else if (target != null)
            {
                yawAngle = target.eulerAngles.y;
                pitchAngle = 0f;
            }

            ApplyFirstPersonVisibility();

            Camera cam = GetComponent<Camera>();
            if (cam != null)
            {
                // Tight near clip plane inside the cabin prevents slicing/seeing through the kitchen counter & walls
                cam.nearClipPlane = isDriving ? 0.04f : 0.2f;
            }
        }

        public void AddShake(float amount)
        {
            // Camera shake disabled
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (cachedInventoryUI == null)
            {
                cachedInventoryUI = FindFirstObjectByType<InventoryUI>();
            }
            if (cachedCrystalBoardUI == null)
            {
                cachedCrystalBoardUI = FindFirstObjectByType<CrystalBoardUI>();
            }
            if (cachedStats == null)
            {
                cachedStats = FindFirstObjectByType<SurvivalStats>();
            }
            if (cachedFortress == null && target != null)
            {
                cachedFortress = target.GetComponent<CarFortressVisuals>();
            }

            bool uiOpen = (cachedInventoryUI != null && cachedInventoryUI.IsOpen) || (cachedCrystalBoardUI != null && cachedCrystalBoardUI.IsOpen);
            bool isDead = cachedStats != null && cachedStats.IsDead;

            if (uiOpen || isDead || !lockCursorForFreeLook)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                HandleLookInput();
                if (isDriving)
                {
                    HandleInCarMovement();
                }
            }

            if (isDriving)
            {
                Vector3 localEye = IsRoamingCabin
                    ? cabinLocalPos
                    : (currentSeatIndex == 0 ? drivingEyeOffset : new Vector3(Mathf.Abs(drivingEyeOffset.x) + 0.04f, drivingEyeOffset.y, drivingEyeOffset.z));
                transform.position = target.TransformPoint(localEye);
                transform.rotation = Quaternion.Euler(drivingPitch, target.eulerAngles.y + drivingYawOffset, 0f);
            }
            else
            {
                transform.position = target.TransformPoint(onFootEyeOffset);
                transform.rotation = Quaternion.Euler(pitchAngle, yawAngle, 0f);
                target.rotation = Quaternion.Euler(0f, yawAngle, 0f);
            }
        }

        private void HandleLookInput()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (isDriving)
                {
                    drivingYawOffset = Mathf.Clamp(drivingYawOffset + delta.x * lookSensitivity, -drivingMaxYawOffset, drivingMaxYawOffset);
                    drivingPitch = Mathf.Clamp(drivingPitch - delta.y * lookSensitivity, drivingMinPitch, drivingMaxPitch);
                }
                else
                {
                    yawAngle += delta.x * lookSensitivity;
                    pitchAngle = Mathf.Clamp(pitchAngle - delta.y * lookSensitivity, minPitch, maxPitch);
                }
            }

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                if (isDriving)
                {
                    drivingYawOffset = 0f;
                    drivingPitch = 4f;
                }
                else
                {
                    pitchAngle = 0f;
                }
            }
        }

        private void HandleInCarMovement()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            int carLvl = cachedFortress != null ? cachedFortress.carLevel : 0;

            if (kb.vKey.wasPressedThisFrame)
            {
                if (carLvl < 2)
                {
                    // Lv0-Lv1: Only switch between Driver seat and Passenger seat!
                    currentSeatIndex = currentSeatIndex == 0 ? 1 : 0;
                    IsInDriverSeat = (currentSeatIndex == 0);
                    IsRoamingCabin = false;
                    if (cachedStats != null)
                    {
                        cachedStats.ShowToast(IsInDriverSeat ? "Đã sang Ghế lái (có thể lái xe)." : "Đã sang Ghế phụ (xe Lv2 mới mở khoang sau!).");
                    }
                }
                else
                {
                    // Lv2+: Toggle between Driver Seat and walking freely around the expanding cabin!
                    if (IsInDriverSeat)
                    {
                        IsInDriverSeat = false;
                        IsRoamingCabin = true;
                        cabinLocalPos = new Vector3(0.03f, 1.68f, 0.06f);
                        drivingYawOffset = 180f; // turn to face the rear cabin
                        drivingMaxYawOffset = 180f;
                        if (cachedStats != null)
                        {
                            cachedStats.ShowToast("Đang đi lại trong xe! [WASD] di chuyển | [H] nghỉ ngơi khoang sau | [V] về ghế lái");
                        }
                    }
                    else
                    {
                        IsInDriverSeat = true;
                        IsRoamingCabin = false;
                        currentSeatIndex = 0;
                        drivingYawOffset = 0f;
                        drivingMaxYawOffset = 85f;
                        if (cachedStats != null)
                        {
                            cachedStats.ShowToast("Đã quay về Ghế lái.");
                        }
                    }
                }
            }

            if (!IsRoamingCabin) return;

            float moveX = 0f;
            float moveZ = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveZ += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveZ -= 1f;

            if (Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveZ) > 0.01f)
            {
                Vector3 localFwd = Quaternion.Euler(0f, drivingYawOffset, 0f) * Vector3.forward;
                Vector3 localRight = Quaternion.Euler(0f, drivingYawOffset, 0f) * Vector3.right;
                Vector3 move = (localFwd * moveZ + localRight * moveX).normalized * (2.4f * Time.deltaTime);
                Vector3 prev = cabinLocalPos;
                Vector3 desired = prev + move;

                // Bounds expand as car levels up (matched to 1.42x wider, 1.18x longer cabin!)
                const float sx = 1.42f;
                const float sz = 1.18f;
                float minX = (carLvl >= 4 ? -0.96f : (carLvl == 3 ? -0.84f : -0.68f)) * sx;
                float maxX = (carLvl >= 4 ? 0.96f : (carLvl == 3 ? 0.84f : 0.68f)) * sx;
                float minZ = (carLvl >= 4 ? -3.45f : (carLvl == 3 ? -2.60f : -1.80f)) * sz;
                float maxZ = 0.28f * sz;

                desired.x = Mathf.Clamp(desired.x, minX, maxX);
                desired.z = Mathf.Clamp(desired.z, minZ, maxZ);
                desired.y = 1.68f;

                // Solid collision against cabin furniture with smooth corner sliding
                cabinLocalPos = ResolveCabinWalk(prev, desired, carLvl);
            }
        }

        private Vector3 ResolveCabinWalk(Vector3 prev, Vector3 desired, int carLvl)
        {
            const float radius = 0.34f;
            if (!HitsCabinFurniture(desired.x, desired.z, radius, carLvl)) return desired;

            if (!HitsCabinFurniture(desired.x, prev.z, radius, carLvl))
                return new Vector3(desired.x, prev.y, prev.z);

            if (!HitsCabinFurniture(prev.x, desired.z, radius, carLvl))
                return new Vector3(prev.x, prev.y, desired.z);

            return prev;
        }

        private bool HitsCabinFurniture(float x, float z, float r, int carLvl)
        {
            const float sx = 1.42f;
            const float sz = 1.18f;
            // Lv2+: Bed (right) and Kitchen (left)
            if (carLvl >= 2)
            {
                if (OverlapsBox(x, z, r, 0.50f * sx, -1.36f * sz, 0.38f * sx, 0.62f * sz)) return true; // Bed
                if (OverlapsBox(x, z, r, -0.56f * sx, -1.28f * sz, 0.32f * sx, 0.52f * sz)) return true; // Kitchen
            }
            // Lv3+: Desk (left) and Toilet (right)
            if (carLvl >= 3)
            {
                if (OverlapsBox(x, z, r, -0.68f * sx, -2.42f * sz, 0.33f * sx, 0.40f * sz)) return true; // Desk
                if (OverlapsBox(x, z, r, 0.68f * sx, -2.42f * sz, 0.28f * sx, 0.30f * sz)) return true; // Toilet
            }
            // Lv4+: Shower (right) and Tactical Table (left)
            if (carLvl >= 4)
            {
                if (OverlapsBox(x, z, r, 0.72f * sx, -3.30f * sz, 0.40f * sx, 0.40f * sz)) return true; // Shower
                if (OverlapsBox(x, z, r, -0.38f * sx, -3.30f * sz, 0.46f * sx, 0.31f * sz)) return true; // Tactical Table
            }
            return false;
        }

        private static bool OverlapsBox(float px, float pz, float r, float cx, float cz, float halfX, float halfZ)
        {
            return Mathf.Abs(px - cx) < (halfX + r) && Mathf.Abs(pz - cz) < (halfZ + r);
        }

        private void ApplyFirstPersonVisibility()
        {
            if (target == null) return;
            hiddenTarget = target;
            hiddenRenderers.Clear();

            Transform bodyRoot = target.Find("BodyRoot");
            Transform interior = bodyRoot != null ? bodyRoot.Find("CarInteriorRoot") : null;
            if (interior != null)
            {
                activeInterior = interior.gameObject;
                activeInterior.SetActive(isDriving);
            }

            // Hide real 3D exterior vehicle model when camera is inside cabin so it never clips
            Transform ext3D = bodyRoot != null ? bodyRoot.Find("ExteriorVehicleModel3D") : null;
            if (ext3D != null)
            {
                ext3D.gameObject.SetActive(!isDriving);
            }

            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled) continue;

                if (isDriving)
                {
                    if (CarCabPartsToHide.Contains(r.gameObject.name))
                    {
                        r.enabled = false;
                        hiddenRenderers.Add(r);
                    }
                }
                else
                {
                    r.enabled = false;
                    hiddenRenderers.Add(r);
                }
            }
        }

        private void RestoreHiddenRenderers()
        {
            if (activeInterior != null)
            {
                activeInterior.SetActive(false);
                activeInterior = null;
            }

            if (hiddenTarget != null)
            {
                Transform bodyRoot = hiddenTarget.Find("BodyRoot");
                Transform ext3D = bodyRoot != null ? bodyRoot.Find("ExteriorVehicleModel3D") : null;
                if (ext3D != null) ext3D.gameObject.SetActive(true);
            }

            for (int i = 0; i < hiddenRenderers.Count; i++)
            {
                if (hiddenRenderers[i] != null)
                {
                    hiddenRenderers[i].enabled = true;
                }
            }
            hiddenRenderers.Clear();
            hiddenTarget = null;
        }

        private void OnDisable()
        {
            RestoreHiddenRenderers();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
