using System;
using UnityEngine;

namespace HighwayFog3D
{
    public class SurvivalStats : MonoBehaviour
    {
        [Header("Max Values")]
        public float maxHealth = 100f;
        public float maxHunger = 100f;
        public float maxThirst = 100f;
        public float maxFuel = 100f;
        public float maxDurability = 100f;

        [Header("Current Values")]
        public float health = 100f;
        public float hunger = 100f;
        public float thirst = 100f;
        public float fuel = 100f;
        public float durability = 100f;

        [Header("Drain Rates (per second)")]
        public bool enableHungerThirst = false;
        public float hungerDrainRate = 0f;
        public float thirstDrainRate = 0f;
        public float starvationHealthDrain = 2.5f;
        public float dehydrationHealthDrain = 3.0f;
        public float baseFuelDrainDriving = 1.8f;
        public float boostFuelMultiplier = 2.1f;
        public float fogHealthDrainRate = 18f;

        [Header("Buffs & Progression")]
        public int ammo = 32;
        public WeaponType equippedWeapon = WeaponType.Pistol;
        public bool hasShotgun = false;
        public bool hasRifle = false;
        public float speedBuffTimer = 0f;
        public float distanceTraveled = 0f;
        public int chestsOpened = 0;
        public int itemsPickedUp = 0;
        public float carSpeedBonus = 0f;
        public float playerSpeedBonus = 0f;
        public float damageReduction = 0f;

        public bool IsDead => health <= 0f;
        public bool HasSpeedBuff => speedBuffTimer > 0f;

        public event Action<string> OnToastMessage;
        public event Action OnPlayerDied;

        private float startZ;
        private bool deathTriggered;
        private bool warnedHunger;
        private bool warnedThirst;

        public void Initialize(float initialZ)
        {
            startZ = initialZ;
            health = maxHealth;
            hunger = maxHunger;
            thirst = maxThirst;
            fuel = maxFuel;
            durability = maxDurability;
            ammo = 32;
            equippedWeapon = WeaponType.Pistol;
            hasShotgun = false;
            hasRifle = false;
            speedBuffTimer = 0f;
            distanceTraveled = 0f;
            chestsOpened = 0;
            itemsPickedUp = 0;
            carSpeedBonus = 0f;
            playerSpeedBonus = 0f;
            damageReduction = 0f;
            deathTriggered = false;
            warnedHunger = false;
            warnedThirst = false;
        }

        public void TickSurvival(float dt, float currentZ, bool isInFog)
        {
            if (IsDead) return;

            distanceTraveled = Mathf.Max(distanceTraveled, currentZ - startZ);

            if (speedBuffTimer > 0f)
            {
                speedBuffTimer = Mathf.Max(0f, speedBuffTimer - dt);
            }

            if (!enableHungerThirst) return;

            hunger = Mathf.Max(0f, hunger - hungerDrainRate * dt);
            thirst = Mathf.Max(0f, thirst - thirstDrainRate * dt);

            if (hunger > 5f) warnedHunger = false;
            if (thirst > 5f) warnedThirst = false;

            if (hunger <= 0f)
            {
                if (!warnedHunger)
                {
                    warnedHunger = true;
                    ShowToast("Cảnh báo: Bạn đang mất máu vì ĐÓI! Nhấn [2] hoặc mở Balo để ăn.");
                }
                TakeDamage(starvationHealthDrain * dt);
            }
            if (thirst <= 0f)
            {
                if (!warnedThirst)
                {
                    warnedThirst = true;
                    ShowToast("Cảnh báo: Bạn đang mất máu vì KHÁT! Nhấn [1] hoặc mở Balo để uống.");
                }
                TakeDamage(dehydrationHealthDrain * dt);
            }

            if (isInFog)
            {
                TakeDamage(fogHealthDrainRate * dt);
            }
        }

        public bool ConsumeFuel(float dt, float throttleAbs, bool isBoosting)
        {
            if (fuel <= 0f) return false;
            float drain = baseFuelDrainDriving * (0.2f + 0.8f * throttleAbs);
            if (isBoosting) drain *= boostFuelMultiplier;
            fuel = Mathf.Max(0f, fuel - drain * dt);
            return fuel > 0f;
        }

        public void TakeDamage(float amount)
        {
            if (deathTriggered) return;
            float reduced = amount * (1f - Mathf.Clamp(damageReduction, 0f, 0.7f));
            health = Mathf.Max(0f, health - reduced);
            if (health <= 0f)
            {
                deathTriggered = true;
                OnPlayerDied?.Invoke();
            }
        }

        public void DamageCar(float amount)
        {
            durability = Mathf.Max(0f, durability - amount);
            if (durability <= 0f)
            {
                ShowToast("Xe hỏng nặng! Hãy tìm bộ sửa chữa!");
            }
        }

        public void RegisterChestOpened()
        {
            chestsOpened++;
        }

        public void ApplyLootItem(LootItemDefinition item, bool isFromInventory = false)
        {
            if (!isFromInventory) itemsPickedUp++;

            if (item.water > 0f)
                thirst = Mathf.Min(maxThirst, thirst + item.water);
            if (item.food > 0f)
                hunger = Mathf.Min(maxHunger, hunger + item.food);
            if (item.fuel > 0f)
                fuel = Mathf.Min(maxFuel, fuel + item.fuel);
            if (item.health > 0f)
                health = Mathf.Min(maxHealth, health + item.health);
            if (item.repair > 0f)
                durability = Mathf.Min(maxDurability, durability + item.repair);
            if (item.ammoAmount > 0)
                ammo += item.ammoAmount;
            if (item.id == LootItemId.ShotgunWeapon)
            {
                hasShotgun = true;
                equippedWeapon = WeaponType.Shotgun;
                ammo += 8;
            }
            else if (item.id == LootItemId.RifleWeapon)
            {
                hasRifle = true;
                equippedWeapon = WeaponType.Rifle;
                ammo += 20;
            }
            if (item.maxFuelBonus > 0f)
            {
                maxFuel += item.maxFuelBonus;
                fuel = Mathf.Min(maxFuel, fuel + item.maxFuelBonus);
            }
            if (item.speedBonus > 0f)
            {
                carSpeedBonus += item.speedBonus;
            }
            if (item.boostBuffSeconds > 0f)
            {
                speedBuffTimer = Mathf.Max(speedBuffTimer, item.boostBuffSeconds);
            }

            if (LootTable.GetCrystalLevel(item.id) > 0)
            {
                CarFortressVisuals fv = FindFirstObjectByType<CarFortressVisuals>();
                if (fv != null)
                {
                    fv.TryApplyCrystalItem(item.id, this, out string upgradeMsg);
                    ShowToast(upgradeMsg);
                }
                else
                {
                    ShowToast("Hãy vào xe và nhấn [T] để đặt tinh thạch vào bảng!");
                }
                return;
            }

            string verb = isFromInventory ? "Đã dùng" : "Đã nhặt";
            ShowToast($"{verb} {item.displayName}: {item.EffectSummary}");
        }

        public string GetWeaponDisplayName()
        {
            switch (equippedWeapon)
            {
                case WeaponType.Shotgun: return "Shotgun";
                case WeaponType.Rifle: return "Súng trường";
                default: return "Súng lục";
            }
        }

        public void CycleWeapon()
        {
            if (equippedWeapon == WeaponType.Pistol)
            {
                if (hasShotgun) equippedWeapon = WeaponType.Shotgun;
                else if (hasRifle) equippedWeapon = WeaponType.Rifle;
            }
            else if (equippedWeapon == WeaponType.Shotgun)
            {
                if (hasRifle) equippedWeapon = WeaponType.Rifle;
                else equippedWeapon = WeaponType.Pistol;
            }
            else
            {
                equippedWeapon = WeaponType.Pistol;
            }

            ShowToast($"Đang cầm: {GetWeaponDisplayName()}");
        }

        public void RegisterItemPickedUp()
        {
            itemsPickedUp++;
        }

        public void ShowToast(string message)
        {
            OnToastMessage?.Invoke(message);
        }
    }
}
