using UnityEngine;

namespace HighwayFog3D
{
    public class FogWall : MonoBehaviour
    {
        [Header("Toggle")]
        public bool fogEnabled = false;

        [Header("Speed Settings")]
        public float baseSpeed = 1.6f;
        public float speedIncreasePer1000m = 1.1f;
        public float maxSpeed = 7.5f;
        public float maxLagDistance = 160f;

        [Header("Atmosphere")]
        public float baseFogDensity = 0.006f;
        public float dangerFogDensity = 0.042f;
        public float dangerDistanceThreshold = 22f;

        public float CurrentSpeed { get; private set; }
        public float CurrentZ => transform.position.z;

        private void ApplyVisualState()
        {
            Renderer[] rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                rends[i].enabled = fogEnabled;
            }
            RenderSettings.fog = fogEnabled;
            if (fogEnabled)
            {
                RenderSettings.fogDensity = baseFogDensity;
            }
        }

        public void ResetWall(float startZ)
        {
            Vector3 pos = transform.position;
            pos.z = startZ;
            transform.position = pos;
            CurrentSpeed = fogEnabled ? baseSpeed : 0f;
            ApplyVisualState();
        }

        public void PushBack(float meters)
        {
            if (!fogEnabled) return;
            Vector3 pos = transform.position;
            pos.z -= meters;
            transform.position = pos;
        }

        public void Tick(float dt, float targetZ, float distanceTraveled)
        {
            ApplyVisualState();
            if (!fogEnabled)
            {
                CurrentSpeed = 0f;
                return;
            }

            CurrentSpeed = Mathf.Min(maxSpeed, baseSpeed + (distanceTraveled / 1000f) * speedIncreasePer1000m);

            Vector3 pos = transform.position;
            pos.z += CurrentSpeed * dt;

            // Keep fog wall from falling infinitely far behind
            if (targetZ - pos.z > maxLagDistance)
            {
                pos.z = targetZ - maxLagDistance;
            }
            transform.position = pos;

            // Increase ambient fog density as fog wall gets close
            float distanceToTarget = targetZ - pos.z;
            float dangerT = 1f - Mathf.Clamp01(distanceToTarget / dangerDistanceThreshold);
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, dangerFogDensity, dangerT * dangerT);
        }

        public float GetDistanceTo(float targetZ)
        {
            if (!fogEnabled) return 999f;
            return targetZ - transform.position.z;
        }

        public bool IsEngulfing(float targetZ)
        {
            if (!fogEnabled) return false;
            return targetZ <= transform.position.z + 2.2f;
        }
    }
}
