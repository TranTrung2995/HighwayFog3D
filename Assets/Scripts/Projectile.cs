using UnityEngine;

namespace HighwayFog3D
{
    public class Projectile : MonoBehaviour
    {
        public Vector3 direction = Vector3.forward;
        public float speed = 32f;
        public float damage = 25f;
        public bool fromPlayer = true;
        public float lifeTime = 1.6f;

        private float age;

        public void Initialize(Vector3 dir, float projSpeed, float projDamage, bool isFromPlayer, Color tracerColor)
        {
            direction = dir.normalized;
            speed = projSpeed;
            damage = projDamage;
            fromPlayer = isFromPlayer;
            age = 0f;

            Renderer rend = GetComponent<Renderer>();
            if (rend != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                rend.material = new Material(shader) { color = tracerColor };
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            transform.position += direction * (speed * dt);
            age += dt;
            if (age >= lifeTime)
            {
                Destroy(gameObject);
                return;
            }

            if (fromPlayer)
            {
                Collider[] hits = Physics.OverlapSphere(transform.position, 0.55f);
                for (int i = 0; i < hits.Length; i++)
                {
                    EnemyAI enemy = hits[i].GetComponentInParent<EnemyAI>();
                    if (enemy != null && !enemy.IsDead)
                    {
                        enemy.TakeDamage(damage);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            else
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null && player.gameObject.activeInHierarchy)
                {
                    float dist = Vector3.Distance(transform.position, player.transform.position + Vector3.up * 0.9f);
                    if (dist < 0.8f)
                    {
                        SurvivalStats stats = FindFirstObjectByType<SurvivalStats>();
                        if (stats != null)
                        {
                            stats.TakeDamage(damage);
                            stats.ShowToast($"Bị bắn trúng! -{Mathf.RoundToInt(damage)} HP");
                        }
                        Destroy(gameObject);
                    }
                }
            }
        }

        public static Projectile Spawn(Vector3 origin, Vector3 dir, float speed, float damage, bool fromPlayer, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = fromPlayer ? "PlayerBullet" : "EnemyBullet";
            go.transform.position = origin;
            go.transform.localScale = fromPlayer ? new Vector3(0.24f, 0.24f, 0.24f) : new Vector3(0.32f, 0.32f, 0.32f);
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Projectile p = go.AddComponent<Projectile>();
            p.Initialize(dir, speed, damage, fromPlayer, color);
            return p;
        }
    }
}
