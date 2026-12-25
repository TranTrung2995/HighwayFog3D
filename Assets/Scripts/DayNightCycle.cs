using UnityEngine;
using UnityEngine.InputSystem;

namespace HighwayFog3D
{
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Cycle Settings")]
        public float dayDurationSeconds = 150f;
        [Range(0f, 1f)]
        public float timeOfDay = 0.28f; // 0.0 = midnight, 0.25 = dawn, 0.5 = noon, 0.75 = sunset
        public bool lightsForcedOn = false;

        private Light sunLight;
        private Camera mainCam;
        private Light carHeadlightL;
        private Light carHeadlightR;
        private Light playerFlashlight;
        private SurvivalStats stats;

        public bool IsNight => timeOfDay < 0.22f || timeOfDay > 0.78f;

        public void Initialize(CarController car, PlayerController player, SurvivalStats survivalStats)
        {
            stats = survivalStats;
            mainCam = Camera.main;

            // Find existing Directional Light
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    sunLight = lights[i];
                    break;
                }
            }

            if (car != null)
            {
                carHeadlightL = CreateOrGetSpotLight(car.transform, "HeadlightBeamL", new Vector3(-0.68f, 0.72f, 2.2f), 42f, 52f, new Color(1.0f, 0.94f, 0.76f), 4.5f);
                carHeadlightR = CreateOrGetSpotLight(car.transform, "HeadlightBeamR", new Vector3(0.68f, 0.72f, 2.2f), 42f, 52f, new Color(1.0f, 0.94f, 0.76f), 4.5f);
            }

            if (player != null)
            {
                playerFlashlight = CreateOrGetSpotLight(player.transform, "PlayerFlashlight", new Vector3(0.22f, 1.15f, 0.55f), 26f, 50f, new Color(0.95f, 0.96f, 1.0f), 3.6f);
            }

            ApplyLighting();
        }

        private Light CreateOrGetSpotLight(Transform parent, string lightName, Vector3 localPos, float range, float spotAngle, Color color, float intensity)
        {
            Transform existing = parent.Find(lightName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(lightName);
            if (existing == null)
            {
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            }

            Light l = go.GetComponent<Light>();
            if (l == null) l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = range;
            l.spotAngle = spotAngle;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.lKey.wasPressedThisFrame)
                {
                    lightsForcedOn = !lightsForcedOn;
                    if (stats != null)
                    {
                        stats.ShowToast(lightsForcedOn ? "Đã bật đèn pha / đèn pin" : "Đèn về chế độ tự động theo giờ");
                    }
                }
                if (kb.tKey.isPressed)
                {
                    // Hold T to fast-forward time and preview dusk/night/dawn
                    timeOfDay = (timeOfDay + Time.deltaTime * 0.18f) % 1f;
                }
            }

            if (dayDurationSeconds > 1f)
            {
                timeOfDay = (timeOfDay + Time.deltaTime / dayDurationSeconds) % 1f;
            }

            ApplyLighting();
        }

        private void ApplyLighting()
        {
            // Sun elevation: highest at 0.5 (noon), lowest at 0.0 / 1.0 (midnight)
            float sunAngle = (timeOfDay - 0.25f) * 360f;
            float dayFactor = Mathf.Clamp01(Mathf.Sin((timeOfDay - 0.20f) * Mathf.PI / 0.60f));
            bool nearHorizon = timeOfDay > 0.16f && timeOfDay < 0.30f || timeOfDay > 0.70f && timeOfDay < 0.84f;

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(sunAngle, -32f, 0f);
                sunLight.intensity = Mathf.Lerp(0.18f, 1.40f, dayFactor);
                Color dayColor = new Color(1.0f, 0.96f, 0.88f);
                Color duskColor = new Color(1.0f, 0.58f, 0.32f);
                Color nightColor = new Color(0.42f, 0.52f, 0.78f);

                sunLight.color = nearHorizon ? Color.Lerp(nightColor, duskColor, dayFactor * 1.4f + 0.25f) : Color.Lerp(nightColor, dayColor, dayFactor);
            }

            Color skyNight = new Color(0.06f, 0.09f, 0.16f);
            Color skyDusk = new Color(0.72f, 0.44f, 0.30f);
            Color skyDay = new Color(0.56f, 0.66f, 0.76f);
            Color currentSky = nearHorizon ? Color.Lerp(skyNight, skyDusk, Mathf.Clamp01(dayFactor * 1.5f + 0.2f)) : Color.Lerp(skyNight, skyDay, dayFactor);

            if (mainCam != null)
            {
                mainCam.backgroundColor = currentSky;
            }
            RenderSettings.ambientLight = Color.Lerp(new Color(0.14f, 0.18f, 0.26f), new Color(0.50f, 0.52f, 0.56f), dayFactor);
            RenderSettings.fogColor = currentSky;

            // Headlights & flashlight automatically turn on at dusk/night or when forced with [L]
            bool turnOnLights = lightsForcedOn || dayFactor < 0.45f;
            float beamIntensity = turnOnLights ? Mathf.Lerp(5.5f, 3.0f, dayFactor) : 0f;

            if (carHeadlightL != null)
            {
                carHeadlightL.enabled = turnOnLights;
                carHeadlightL.intensity = beamIntensity;
            }
            if (carHeadlightR != null)
            {
                carHeadlightR.enabled = turnOnLights;
                carHeadlightR.intensity = beamIntensity;
            }
            if (playerFlashlight != null)
            {
                playerFlashlight.enabled = turnOnLights;
                playerFlashlight.intensity = beamIntensity * 0.85f;
            }
        }
    }
}
