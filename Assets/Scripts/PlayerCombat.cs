using UnityEngine;
using UnityEngine.InputSystem;

namespace HighwayFog3D
{
    public class PlayerCombat : MonoBehaviour
    {
        private float cooldownTimer;
        private float emptyAmmoToastCooldown;
        private SurvivalStats stats;
        private SymbiosisSystem symbiosis;
        private Camera mainCam;

        public void Initialize(SurvivalStats survivalStats, SymbiosisSystem sym = null)
        {
            stats = survivalStats;
            symbiosis = sym;
            mainCam = Camera.main;
            cooldownTimer = 0f;
            emptyAmmoToastCooldown = 0f;
        }

        public void TickCombat(float dt)
        {
            if (cooldownTimer > 0f) cooldownTimer -= dt;
            if (emptyAmmoToastCooldown > 0f) emptyAmmoToastCooldown -= dt;
            if (mainCam == null) mainCam = Camera.main;

            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null || mainCam == null) return;

            // Press X to cycle unlocked weapons (Pistol / Shotgun / Rifle)
            if (kb != null && kb.xKey.wasPressedThisFrame && stats != null)
            {
                stats.CycleWeapon();
            }

            Vector3 aimDir = transform.forward;
            Vector3 flatAimDir = transform.forward;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                aimDir = mainCam.transform.forward.normalized;
                Vector3 camFwd = aimDir;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude > 0.001f) flatAimDir = camFwd.normalized;
            }
            else
            {
                Vector2 mousePos = mouse.position.ReadValue();
                Ray ray = mainCam.ScreenPointToRay(mousePos);
                Plane ground = new Plane(Vector3.up, new Vector3(0f, 0.9f, 0f));
                if (ground.Raycast(ray, out float enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    Vector3 flat = hitPoint - transform.position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.05f)
                    {
                        aimDir = flat.normalized;
                        flatAimDir = aimDir;
                    }
                }
            }

            bool firePressed = mouse.leftButton.isPressed || (kb != null && kb.spaceKey.isPressed);
            if (!firePressed || cooldownTimer > 0f) return;

            WeaponType weapon = stats != null ? stats.equippedWeapon : WeaponType.Pistol;
            int ammoCost = weapon == WeaponType.Shotgun ? 2 : 1;

            if (stats != null && stats.ammo < ammoCost)
            {
                if (emptyAmmoToastCooldown <= 0f)
                {
                    stats.ShowToast("Hết đạn! Dùng Hộp đạn [4] hoặc mở rương tìm thêm.");
                    emptyAmmoToastCooldown = 2.0f;
                }
                return;
            }

            transform.rotation = Quaternion.LookRotation(flatAimDir, Vector3.up);
            if (stats != null) stats.ammo -= ammoCost;

            Vector3 spawnPos = Cursor.lockState == CursorLockMode.Locked
                ? mainCam.transform.position + aimDir * 0.65f - mainCam.transform.up * 0.12f
                : transform.position + Vector3.up * 1.0f + aimDir * 0.85f;
            float dmgMult = symbiosis != null ? symbiosis.DamageMultiplier : 1f;

            switch (weapon)
            {
                case WeaponType.Shotgun:
                    cooldownTimer = 0.72f;
                    float[] spreadAngles = { -14f, -7f, 0f, 7f, 14f };
                    for (int i = 0; i < spreadAngles.Length; i++)
                    {
                        Vector3 pelletDir = Quaternion.Euler(0f, spreadAngles[i], 0f) * aimDir;
                        Projectile.Spawn(spawnPos, pelletDir, 30f, 17f * dmgMult, true, new Color(1.0f, 0.56f, 0.16f));
                    }
                    break;

                case WeaponType.Rifle:
                    cooldownTimer = 0.11f;
                    Vector3 rifleDir = Quaternion.Euler(0f, Random.Range(-2.5f, 2.5f), 0f) * aimDir;
                    Projectile.Spawn(spawnPos, rifleDir, 44f, 20f * dmgMult, true, new Color(0.45f, 0.92f, 1.0f));
                    break;

                default: // Pistol
                    cooldownTimer = 0.26f;
                    Projectile.Spawn(spawnPos, aimDir, 36f, 28f * dmgMult, true, new Color(1.0f, 0.92f, 0.35f));
                    break;
            }
        }
    }
}
