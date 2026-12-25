using UnityEngine;

namespace HighwayFog3D
{
    public enum EnemyAttackType
    {
        Melee,
        Ranged
    }

    public class EnemyAI : MonoBehaviour
    {
        [Header("Type")]
        public EnemyAttackType attackType = EnemyAttackType.Ranged;

        [Header("Stats")]
        public float maxHealth = 75f;
        public float currentHealth = 75f;

        [Header("AI")]
        public float detectRange = 20f;
        public float visionHalfAngle = 70f; // 140° front vision cone
        public float preferredShootRange = 12f;
        public float meleeRange = 2.4f;
        public float meleeDamage = 14f;
        public float meleeInterval = 1.05f;
        public float moveSpeed = 3.8f;
        public float patrolRadius = 5f;
        public float fireInterval = 1.45f;
        public float bulletDamage = 11f;
        public float bulletSpeed = 16f;
        [Range(0f, 1f)] public float crystalDropChance = 0.50f;

        public bool IsDead { get; private set; }

        private Vector3 homePos;
        private Vector3 patrolTarget;
        private float fireTimer;
        private float patrolTimer;
        private Transform hpBarFill;
        private PlayerController cachedPlayer;
        private SurvivalStats cachedStats;
        private System.Action<Transform, Vector3, ChestTier> onDeathDropCallback;

        public void Initialize(Vector3 spawnWorldPos, System.Action<Transform, Vector3, ChestTier> dropCallback)
        {
            homePos = spawnWorldPos;
            patrolTarget = homePos;

            // 60% Melee (rusher), 40% Ranged (shooter)
            attackType = Random.value < 0.60f ? EnemyAttackType.Melee : EnemyAttackType.Ranged;
            if (attackType == EnemyAttackType.Melee)
            {
                maxHealth = 95f;
                moveSpeed = 5.6f;
                detectRange = 22f;
                meleeRange = 2.4f;
                meleeDamage = 14f;
                meleeInterval = 1.05f;
            }
            else
            {
                maxHealth = 65f;
                moveSpeed = 3.6f;
                detectRange = 24f;
                preferredShootRange = 13f;
                fireInterval = 1.55f;
                bulletDamage = 11f;
            }

            currentHealth = maxHealth;
            IsDead = false;
            fireTimer = Random.Range(0.4f, 1.0f);
            patrolTimer = Random.Range(1f, 3f);
            onDeathDropCallback = dropCallback;
            BuildVisual();
        }

        private void BuildVisual()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material bodyMat = new Material(shader) { color = new Color(0.76f, 0.16f, 0.16f) };
            Material headMat = new Material(shader) { color = new Color(0.22f, 0.22f, 0.24f) };
            Material gunMat = new Material(shader) { color = new Color(0.12f, 0.12f, 0.14f) };
            Material hpBgMat = new Material(shader) { color = new Color(0.1f, 0.1f, 0.1f) };
            Material hpFillMat = new Material(shader)
            {
                color = attackType == EnemyAttackType.Melee
                    ? new Color(1.0f, 0.42f, 0.14f)   // Orange-red for Melee
                    : new Color(0.86f, 0.24f, 0.95f)  // Purple-pink for Ranged
            };

            // Collider for bullet hits
            CapsuleCollider col = gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.height = 1.8f;
            col.radius = 0.52f;

            // Use real 3D Zombie FBX model if ModelAssetLibrary has been generated
            ModelAssetLibrary lib = ModelAssetLibrary.Load();
            GameObject zombiePrefab = lib != null ? lib.GetRandomZombie() : null;
            if (zombiePrefab != null)
            {
                GameObject model = Instantiate(zombiePrefab, transform);
                model.name = "ZombieModel3D";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                ApplyAtlasIfPink(model);
            }
            else
            {
                CreatePart(PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.66f, 0.9f, 0.66f), bodyMat);
                CreatePart(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.65f, 0f), new Vector3(0.44f, 0.44f, 0.44f), headMat);
                CreatePart(PrimitiveType.Cube, "Gun", new Vector3(0.28f, 1.0f, 0.52f), new Vector3(0.14f, 0.16f, 0.72f), gunMat);
            }

            // Overhead HP bar
            CreatePart(PrimitiveType.Cube, "HPBG", new Vector3(0f, 2.25f, 0f), new Vector3(1.1f, 0.12f, 0.08f), hpBgMat);
            GameObject fill = CreatePart(PrimitiveType.Cube, "HPFill", new Vector3(0f, 2.25f, 0f), new Vector3(1.06f, 0.10f, 0.10f), hpFillMat);
            hpBarFill = fill.transform;
        }

        private static void ApplyAtlasIfPink(GameObject root)
        {
            Material shared = Resources.Load<Material>("ZombiePack_URP");
            if (shared == null) return;
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i].sharedMaterial == null || rends[i].sharedMaterial.shader == null || rends[i].sharedMaterial.shader.name == "Standard")
                {
                    rends[i].sharedMaterial = shared;
                }
            }
        }

        private GameObject CreatePart(PrimitiveType type, string partName, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = partName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            return go;
        }

        private void Update()
        {
            if (IsDead) return;

            if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<PlayerController>();
            if (cachedStats == null) cachedStats = FindFirstObjectByType<SurvivalStats>();

            float dt = Time.deltaTime;
            bool playerActive = cachedPlayer != null && cachedPlayer.gameObject.activeInHierarchy;
            float distToPlayer = playerActive ? Vector3.Distance(transform.position, cachedPlayer.transform.position) : float.MaxValue;
            bool canSeePlayer = playerActive && distToPlayer <= detectRange && CanSeePlayer(cachedPlayer.transform);

            if (canSeePlayer)
            {
                Vector3 toPlayer = cachedPlayer.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    Vector3 dir = toPlayer.normalized;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 8f);

                    if (attackType == EnemyAttackType.Melee)
                    {
                        // Melee: rush straight at the player and strike up close
                        if (distToPlayer > meleeRange * 0.85f)
                        {
                            transform.position += dir * (moveSpeed * dt);
                        }

                        fireTimer -= dt;
                        if (distToPlayer <= meleeRange && fireTimer <= 0f)
                        {
                            fireTimer = meleeInterval;
                            if (cachedStats != null)
                            {
                                cachedStats.TakeDamage(meleeDamage);
                                cachedStats.ShowToast($"Quái cận chiến tấn công! -{Mathf.RoundToInt(meleeDamage)} HP");
                            }
                        }
                    }
                    else
                    {
                        // Ranged: keep distance and fire projectiles
                        if (distToPlayer > preferredShootRange)
                        {
                            transform.position += dir * (moveSpeed * dt);
                        }

                        fireTimer -= dt;
                        if (fireTimer <= 0f)
                        {
                            fireTimer = fireInterval;
                            Vector3 muzzle = transform.position + Vector3.up * 1.0f + dir * 0.8f;
                            Projectile.Spawn(muzzle, dir, bulletSpeed, bulletDamage, false, new Color(0.92f, 0.22f, 1.0f));
                        }
                    }
                }
            }
            else
            {
                // Patrol gently around home POI
                patrolTimer -= dt;
                if (patrolTimer <= 0f)
                {
                    patrolTimer = Random.Range(2.5f, 5f);
                    Vector2 offset = Random.insideUnitCircle * patrolRadius;
                    patrolTarget = homePos + new Vector3(offset.x, 0f, offset.y);
                }

                Vector3 toTarget = patrolTarget - transform.position;
                toTarget.y = 0f;
                if (toTarget.magnitude > 0.5f)
                {
                    Vector3 dir = toTarget.normalized;
                    transform.position += dir * (moveSpeed * 0.45f * dt);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 5f);
                }
            }
        }

        private bool CanSeePlayer(Transform player)
        {
            Vector3 eyePos = transform.position + Vector3.up * 1.4f;
            Vector3 targetPos = player.position + Vector3.up * 1.0f;
            Vector3 toPlayer = targetPos - eyePos;
            Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flatDir.magnitude;
            if (dist < 0.1f) return true;

            // 1. Must be inside the enemy's front vision cone (FOV)
            float angle = Vector3.Angle(transform.forward, flatDir.normalized);
            if (angle > visionHalfAngle) return false;

            // 2. Line-of-Sight raycast: walls, buildings, containers or cars block sight
            if (Physics.Raycast(eyePos, toPlayer.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(player) && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead) return;
            currentHealth = Mathf.Max(0f, currentHealth - amount);

            if (hpBarFill != null)
            {
                float ratio = currentHealth / Mathf.Max(1f, maxHealth);
                hpBarFill.localScale = new Vector3(1.06f * ratio, 0.10f, 0.10f);
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            IsDead = true;
            bool droppedCrystal = false;

            if (Random.value < crystalDropChance)
            {
                CarFortressVisuals fv = FindFirstObjectByType<CarFortressVisuals>();
                int dropLvl = fv != null ? Mathf.Clamp(fv.carLevel + 1, 1, CarFortressVisuals.MaxCarLevel) : 1;
                LootItemId crystalId = LootTable.GetCrystalIdForLevel(dropLvl);
                if (LootTable.TryGetItemById(crystalId, out LootItemDefinition crystalDef))
                {
                    droppedCrystal = true;
                    GameObject dropObj = new GameObject($"WorldLoot_CrystalLv{dropLvl}");
                    if (transform.parent != null) dropObj.transform.SetParent(transform.parent, true);
                    Vector3 dropPos = new Vector3(transform.position.x + Random.Range(-0.8f, 0.8f), 0f, transform.position.z + Random.Range(-0.8f, 0.8f));
                    WorldLootItem worldItem = dropObj.AddComponent<WorldLootItem>();
                    worldItem.Initialize(crystalDef, transform.position + Vector3.up * 0.8f, dropPos);
                }
            }

            if (cachedStats != null)
            {
                cachedStats.ShowToast(droppedCrystal
                    ? "Đã hạ quái vật! Rơi TINH THẠCH NÂNG CẤP XE!"
                    : "Đã hạ kẻ canh giữ! Rơi rương vật phẩm.");
            }

            if (onDeathDropCallback != null && transform.parent != null)
            {
                ChestTier dropTier = Random.value < 0.35f ? ChestTier.Bronze : ChestTier.Wood;
                onDeathDropCallback(transform.parent, transform.localPosition, dropTier);
            }

            Destroy(gameObject);
        }
    }
}
