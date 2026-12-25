using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HighwayFog3D
{
    public class GameManager : MonoBehaviour
    {
        public SurvivalStats stats;
        public CarController car;
        public PlayerController player;
        public FogWall fogWall;
        public HighwayGenerator highway;
        public CameraFollow cameraFollow;
        public HighwayHUD hud;
        public Inventory inventory;
        public CarTrunk carTrunk;
        public CarUpgradeSystem upgradeSystem;
        public InventoryUI inventoryUI;
        public HotbarUI hotbarUI;
        public DayNightCycle dayNightCycle;
        public SymbiosisSystem symbiosisSystem;
        private PlayerCombat playerCombat;
        private CarFortressVisuals fortressVisuals;
        private CrystalBoardUI crystalBoardUI;
        private float rearRestCooldown;

        public bool IsDriving { get; private set; } = true;
        private bool isGameOver;

        private void Start()
        {
            if (stats == null || car == null || player == null || fogWall == null || highway == null)
            {
                Debug.LogError("GameManager: Thiếu tham chiếu! Hãy chạy menu HighwayFog3D -> Tạo Scene Chơi Ngay.");
                enabled = false;
                return;
            }

            if (inventory == null)
            {
                inventory = GetComponent<Inventory>();
                if (inventory == null) inventory = gameObject.AddComponent<Inventory>();
            }
            if (carTrunk == null)
            {
                carTrunk = GetComponent<CarTrunk>();
                if (carTrunk == null) carTrunk = gameObject.AddComponent<CarTrunk>();
            }
            if (upgradeSystem == null)
            {
                upgradeSystem = GetComponent<CarUpgradeSystem>();
                if (upgradeSystem == null) upgradeSystem = gameObject.AddComponent<CarUpgradeSystem>();
            }
            if (inventoryUI == null && hud != null)
            {
                inventoryUI = hud.GetComponent<InventoryUI>();
                if (inventoryUI == null) inventoryUI = hud.gameObject.AddComponent<InventoryUI>();
            }
            if (hotbarUI == null && hud != null)
            {
                hotbarUI = hud.GetComponent<HotbarUI>();
                if (hotbarUI == null) hotbarUI = hud.gameObject.AddComponent<HotbarUI>();
            }
            if (dayNightCycle == null)
            {
                dayNightCycle = GetComponent<DayNightCycle>();
                if (dayNightCycle == null) dayNightCycle = gameObject.AddComponent<DayNightCycle>();
            }
            if (symbiosisSystem == null)
            {
                symbiosisSystem = GetComponent<SymbiosisSystem>();
                if (symbiosisSystem == null) symbiosisSystem = gameObject.AddComponent<SymbiosisSystem>();
            }

            car.transform.position = new Vector3(0f, 0f, 0f);
            player.gameObject.SetActive(false);

            stats.Initialize(car.transform.position.z);
            stats.OnToastMessage += HandleToast;
            stats.OnPlayerDied += HandleGameOver;

            inventory.Clear();
            carTrunk.InitializeStarterStash();
            upgradeSystem.ResetUpgrades();
            symbiosisSystem.ResetProgress();
            car.Initialize(stats);
            CharacterAndCarStylizer.UpgradeCarVisuals(car);
            CharacterAndCarStylizer.UpgradePlayerVisuals(player);
            fortressVisuals = car.GetComponent<CarFortressVisuals>();
            if (fortressVisuals == null) fortressVisuals = car.gameObject.AddComponent<CarFortressVisuals>();
            fortressVisuals.Initialize(upgradeSystem, stats, symbiosisSystem);
            crystalBoardUI = GetComponent<CrystalBoardUI>();
            if (crystalBoardUI == null) crystalBoardUI = gameObject.AddComponent<CrystalBoardUI>();
            crystalBoardUI.Initialize(inventory, fortressVisuals, stats);
            if (hotbarUI != null)
            {
                hotbarUI.Initialize(inventory, stats, fogWall);
            }
            if (inventoryUI != null)
            {
                inventoryUI.Initialize(inventory, carTrunk, upgradeSystem, stats, fogWall, hotbarUI, symbiosisSystem, fortressVisuals);
            }
            player.Initialize(stats, car, inventory, inventoryUI);
            playerCombat = player.GetComponent<PlayerCombat>();
            if (playerCombat == null) playerCombat = player.gameObject.AddComponent<PlayerCombat>();
            playerCombat.Initialize(stats, symbiosisSystem);
            dayNightCycle.Initialize(car, player, stats);
            fogWall.ResetWall(-65f);
            highway.ResetRoad(0f);

            IsDriving = true;
            isGameOver = false;

            if (cameraFollow != null) cameraFollow.SetMode(car.transform, true);
            if (hud != null)
            {
                hud.HideGameOver();
                hud.ShowToast("Đồ nhặt được sẽ cất vào Balo. Nhấn [Tab] hoặc [B] để mở và dùng!");
            }
        }

        private void OnDestroy()
        {
            if (stats != null)
            {
                stats.OnToastMessage -= HandleToast;
                stats.OnPlayerDied -= HandleGameOver;
            }
        }

        private void Update()
        {
            if (isGameOver) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)
                {
                    if (inventoryUI != null) inventoryUI.ToggleBackpack();
                }
                else if (kb.gKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)
                {
                    if (inventoryUI != null) inventoryUI.ToggleCarTrunk();
                }
                else if (kb.tKey.wasPressedThisFrame && IsDriving && crystalBoardUI != null)
                {
                    if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
                    crystalBoardUI.Toggle();
                }
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (crystalBoardUI != null && crystalBoardUI.IsOpen) crystalBoardUI.Close();
                    else if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
                }

                // Hotbar quick-use keys 1-4 (works anytime while playing)
                if (hotbarUI != null && (inventoryUI == null || !inventoryUI.IsOpen))
                {
                    if (kb.digit1Key.wasPressedThisFrame) hotbarUI.TriggerSlot(0);
                    else if (kb.digit2Key.wasPressedThisFrame) hotbarUI.TriggerSlot(1);
                    else if (kb.digit3Key.wasPressedThisFrame) hotbarUI.TriggerSlot(2);
                    else if (kb.digit4Key.wasPressedThisFrame) hotbarUI.TriggerSlot(3);
                }
            }

            bool bagOpen = (inventoryUI != null && inventoryUI.IsOpen) || (crystalBoardUI != null && crystalBoardUI.IsOpen);
            float dt = Time.deltaTime;
            float activeZ = IsDriving ? car.transform.position.z : player.transform.position.z;

            if (bagOpen)
            {
                car.TickParked(dt);
            }
            else if (IsDriving)
            {
                if (rearRestCooldown > 0f) rearRestCooldown -= dt;

                bool canSteerCar = cameraFollow == null || cameraFollow.IsInDriverSeat;
                if (canSteerCar)
                {
                    car.TickDriving(dt, out bool wantsExit);
                    if (wantsExit)
                    {
                        ExitCar();
                    }
                }
                else
                {
                    car.TickParked(dt);
                    CabinStation nearestStation = FindNearestCabinStation();
                    if (kb != null && kb.eKey.wasPressedThisFrame)
                    {
                        if (nearestStation != null)
                        {
                            nearestStation.Use(stats, inventoryUI);
                        }
                        else if (car.CanExit)
                        {
                            ExitCar();
                        }
                    }
                    // Rest in rear cabin shortcut [H]
                    if (kb != null && kb.hKey.wasPressedThisFrame && cameraFollow != null && cameraFollow.IsInRearCabin)
                    {
                        if (rearRestCooldown <= 0f)
                        {
                            rearRestCooldown = 8f;
                            stats.health = Mathf.Min(stats.maxHealth, stats.health + 35f);
                            stats.hunger = Mathf.Min(stats.maxHunger, stats.hunger + 25f);
                            stats.thirst = Mathf.Min(stats.maxThirst, stats.thirst + 25f);
                            stats.ShowToast("Đã nghỉ ngơi ở khoang sau! +35 HP, +25 Đói/Khát.");
                        }
                        else
                        {
                            stats.ShowToast($"Cần chờ {Mathf.CeilToInt(rearRestCooldown)}s mới có thể nghỉ tiếp.");
                        }
                    }
                }
            }
            else
            {
                car.TickParked(dt);
                player.TickOnFoot(dt, out bool wantsEnterCar);
                if (playerCombat != null) playerCombat.TickCombat(dt);
                if (wantsEnterCar)
                {
                    EnterCar();
                }
            }

            activeZ = IsDriving ? car.transform.position.z : player.transform.position.z;
            highway.UpdateRoad(activeZ);
            fogWall.Tick(dt, activeZ, stats.distanceTraveled);

            bool inFog = fogWall.IsEngulfing(activeZ);
            stats.TickSurvival(dt, activeZ, inFog);
            if (symbiosisSystem != null) symbiosisSystem.TickPassiveSkills(dt, stats);

            if (hud != null)
            {
                int curCarLvl = fortressVisuals != null ? fortressVisuals.carLevel : 0;
                CabinStation activeStation = (IsDriving && cameraFollow != null && cameraFollow.IsRoamingCabin) ? FindNearestCabinStation() : null;
                string seatHint = activeStation != null
                    ? $"{activeStation.GetPrompt()}  |  [V] Về ghế lái"
                    : (cameraFollow != null && cameraFollow.IsRoamingCabin
                        ? "[WASD] Đi lại trong khoang  |  [V] Về ghế lái"
                        : (curCarLvl >= 2 ? "[V] Vào khoang sau" : "[V] Đổi ghế"));
                string carPrompt = (car.CanExit && activeStation == null)
                    ? $"[E] Xuống xe  |  {seatHint}  |  [T] Tinh thạch (Lv{curCarLvl}/{CarFortressVisuals.MaxCarLevel})"
                    : $"{seatHint}  |  [T] Tinh thạch (Lv{curCarLvl}/{CarFortressVisuals.MaxCarLevel})";
                string prompt = bagOpen ? string.Empty : (IsDriving ? carPrompt : player.CurrentPrompt);
                hud.UpdateHUD(stats, car, fogWall.GetDistanceTo(activeZ), IsDriving, prompt, inventory != null ? inventory.TotalItemCount : 0);
            }
        }

        private CabinStation FindNearestCabinStation()
        {
            if (car == null || cameraFollow == null || !cameraFollow.IsRoamingCabin) return null;
            Vector3 playerWorld = car.transform.TransformPoint(cameraFollow.CabinLocalPos);
            CabinStation[] stations = car.GetComponentsInChildren<CabinStation>(false);
            CabinStation best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < stations.Length; i++)
            {
                CabinStation st = stations[i];
                if (st == null || !st.gameObject.activeInHierarchy) continue;
                Vector3 a = new Vector3(playerWorld.x, 0f, playerWorld.z);
                Vector3 b = new Vector3(st.transform.position.x, 0f, st.transform.position.z);
                float d = Vector3.Distance(a, b);
                if (d <= st.interactRadius && d < bestDist)
                {
                    bestDist = d;
                    best = st;
                }
            }
            return best;
        }

        private void ExitCar()
        {
            if (crystalBoardUI != null && crystalBoardUI.IsOpen) crystalBoardUI.Close();
            IsDriving = false;
            player.transform.position = car.GetExitPosition();
            player.transform.rotation = car.transform.rotation;
            player.gameObject.SetActive(true);
            if (cameraFollow != null) cameraFollow.SetMode(player.transform, false);
        }

        private void EnterCar()
        {
            IsDriving = true;
            player.gameObject.SetActive(false);
            if (cameraFollow != null) cameraFollow.SetMode(car.transform, true);
        }

        private void HandleToast(string msg)
        {
            if (hud != null) hud.ShowToast(msg);
        }

        private void HandleGameOver()
        {
            isGameOver = true;
            if (hud != null) hud.ShowGameOver(stats);
        }

        public void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
