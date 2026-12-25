using UnityEngine;
using UnityEngine.InputSystem;

namespace HighwayFog3D
{
    public class CarController : MonoBehaviour
    {
        [Header("Speed & Handling")]
        public float baseMaxSpeed = 24f;
        public float boostExtraSpeed = 9f;
        public float acceleration = 18f;
        public float braking = 26f;
        public float drag = 5.0f;
        public float turnRateDegrees = 92f;
        public float maxLateralX = 120f;

        [Header("Exit / Enter")]
        public float maxSpeedToExit = 9f; // ~32 km/h
        public Vector3 exitLocalOffset = new Vector3(-2.3f, 0f, 0f);

        [Header("Visuals")]
        public Transform bodyTransform;
        public Transform[] wheels;

        public float CurrentSpeed { get; private set; }
        public float SpeedKmh => Mathf.Abs(CurrentSpeed) * 3.6f;
        public bool IsBoosting { get; private set; }
        public bool CanExit => Mathf.Abs(CurrentSpeed) <= maxSpeedToExit;

        private SurvivalStats stats;
        private float headingAngle;
        private float currentTiltZ;
        private float collisionCooldown;

        public void Initialize(SurvivalStats survivalStats)
        {
            stats = survivalStats;
            maxLateralX = Mathf.Max(maxLateralX, 120f);
            CurrentSpeed = 0f;
            headingAngle = transform.eulerAngles.y;
            currentTiltZ = 0f;
            collisionCooldown = 0f;
        }

        public Vector3 GetExitPosition()
        {
            Vector3 pos = transform.position + transform.TransformDirection(exitLocalOffset);
            pos.x = Mathf.Clamp(pos.x, -maxLateralX - 2.5f, maxLateralX + 2.5f);
            pos.y = 0f;
            return pos;
        }

        public void TickDriving(float dt, out bool wantsExit)
        {
            wantsExit = false;
            if (collisionCooldown > 0f) collisionCooldown -= dt;

            var kb = Keyboard.current;
            float throttle = 0f;
            float steer = 0f;
            bool shiftHeld = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                shiftHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (kb.eKey.wasPressedThisFrame)
                {
                    if (CanExit)
                    {
                        wantsExit = true;
                    }
                    else if (stats != null)
                    {
                        stats.ShowToast("Giảm tốc độ trước khi xuống xe!");
                    }
                }
            }

            float durabilityFactor = stats != null ? Mathf.Lerp(0.55f, 1f, stats.durability / Mathf.Max(1f, stats.maxDurability)) : 1f;
            float buffExtra = (stats != null && stats.HasSpeedBuff) ? 5.5f : 0f;
            float maxSpeed = (baseMaxSpeed + (stats != null ? stats.carSpeedBonus : 0f) + buffExtra) * durabilityFactor;

            bool hasFuel = stats == null || stats.fuel > 0f;
            IsBoosting = hasFuel && shiftHeld && throttle > 0.1f;

            if (hasFuel && Mathf.Abs(throttle) > 0.01f)
            {
                if (stats != null)
                {
                    hasFuel = stats.ConsumeFuel(dt, Mathf.Abs(throttle), IsBoosting);
                }

                float targetSpeed = throttle > 0f
                    ? (IsBoosting ? maxSpeed + boostExtraSpeed : maxSpeed)
                    : -10f;

                float accelRate = (throttle * CurrentSpeed < 0f) ? braking : acceleration;
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, accelRate * dt);
            }
            else
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, drag * dt);
                IsBoosting = false;
            }

            // Real 3D car steering — turn headingAngle based on speed and reverse direction
            float steerFactor = Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / 3.5f);
            float reverseSign = CurrentSpeed >= -0.05f ? 1f : -1f;
            headingAngle += steer * turnRateDegrees * steerFactor * reverseSign * dt;
            transform.rotation = Quaternion.Euler(0f, headingAngle, 0f);

            // Move along actual car forward direction with solid obstacle collision
            Vector3 prevPos = transform.position;
            Vector3 nextPos = prevPos + transform.forward * (CurrentSpeed * dt);
            nextPos.x = Mathf.Clamp(nextPos.x, -maxLateralX, maxLateralX);
            nextPos.y = 0f;

            if (!HitsSolid(nextPos, 1.35f))
            {
                transform.position = nextPos;
            }
            else
            {
                // Slide softly along walls or bounce gently off solid props
                Vector3 tryX = new Vector3(nextPos.x, 0f, prevPos.z);
                Vector3 tryZ = new Vector3(prevPos.x, 0f, nextPos.z);
                if (!HitsSolid(tryX, 1.35f)) transform.position = tryX;
                else if (!HitsSolid(tryZ, 1.35f)) transform.position = tryZ;
                CurrentSpeed *= 0.25f;
            }

            // Keep car body flat without tilt/pitch or wheel spin animations
            if (bodyTransform != null)
            {
                currentTiltZ = 0f;
                bodyTransform.localRotation = Quaternion.identity;
            }

            // Ramming monsters deals speed-based damage to them & reduces car armor/durability
            if (Mathf.Abs(CurrentSpeed) > 3.5f && collisionCooldown <= 0f)
            {
                CheckRamEnemies();
            }
        }

        private void CheckRamEnemies()
        {
            Vector3 frontCenter = transform.position + transform.forward * 1.4f + Vector3.up * 0.9f;
            Collider[] hits = Physics.OverlapSphere(frontCenter, 2.2f);
            float impactSpeed = Mathf.Abs(CurrentSpeed);

            for (int i = 0; i < hits.Length; i++)
            {
                EnemyAI enemy = hits[i].GetComponentInParent<EnemyAI>();
                if (enemy == null || enemy.IsDead) continue;

                collisionCooldown = 0.45f;

                CarFortressVisuals fv = GetComponent<CarFortressVisuals>();
                int armorLvl = fv != null ? fv.carArmorLvl : 0;

                float enemyDamage = Mathf.Clamp(impactSpeed * 5.2f + armorLvl * 14f, 24f, 140f);
                float selfArmorMitigation = Mathf.Max(0.50f, 1f - armorLvl * 0.10f);
                float carDamage = Mathf.Clamp(impactSpeed * 0.45f * selfArmorMitigation, 4f, 14f);

                enemy.TakeDamage(enemyDamage);
                enemy.transform.position += transform.forward * 2.2f;

                if (stats != null)
                {
                    stats.DamageCar(carDamage);
                    stats.ShowToast($"Đâm trúng quái! -{Mathf.RoundToInt(enemyDamage)} HP quái | -{Mathf.RoundToInt(carDamage)} Giáp xe");
                }

                CurrentSpeed *= 0.72f;
                break;
            }
        }

        public void TickParked(float dt)
        {
            IsBoosting = false;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, braking * dt);
            Vector3 pos = transform.position + transform.forward * (CurrentSpeed * dt);
            pos.x = Mathf.Clamp(pos.x, -maxLateralX, maxLateralX);
            pos.y = 0f;
            transform.position = pos;

            if (bodyTransform != null)
            {
                currentTiltZ = 0f;
                bodyTransform.localRotation = Quaternion.identity;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collisionCooldown > 0f) return;

            if (other.CompareTag("Obstacle"))
            {
                collisionCooldown = 0.55f;
                float impactSpeed = Mathf.Abs(CurrentSpeed);
                if (impactSpeed > 3f)
                {
                    float damage = Mathf.Clamp(impactSpeed * 0.9f, 6f, 26f);
                    if (stats != null)
                    {
                        stats.DamageCar(damage);
                        stats.ShowToast($"Va chạm! -{Mathf.RoundToInt(damage)} Độ bền xe");
                    }
                    CurrentSpeed *= -0.35f;
                }
            }
        }

        private bool HitsSolid(Vector3 pos, float radius)
        {
            Collider[] hits = Physics.OverlapSphere(pos + Vector3.up * 1.0f, radius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.GetComponentInParent<EnemyAI>() != null) continue;
                return true;
            }
            return false;
        }
    }
}
