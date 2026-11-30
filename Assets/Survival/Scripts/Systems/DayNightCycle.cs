using UnityEngine;

namespace Survival
{
    /// <summary>Sun, moon, sky, fog and the clock. Nights are dark and dangerous.</summary>
    public class DayNightCycle : MonoBehaviour
    {
        public float hour = GameConfig.StartHour;
        public int day = 1;
        public Light sun;
        Material sky;
        bool wasNight;
        public System.Action<bool> NightChanged; // true = night started

        public bool IsNight => hour >= 19.5f || hour < 5.5f;
        public float Darkness { get; private set; } // 0 = full day, 1 = deep night

        public string ClockText
        {
            get
            {
                int h = Mathf.FloorToInt(hour);
                int m = Mathf.FloorToInt((hour - h) * 60f);
                return $"{day}일차 {h:00}:{m:00} {(IsNight ? "밤" : "낮")}";
            }
        }

        public void Init(Light existing)
        {
            sun = existing;
            if (sun == null)
            {
                var go = new GameObject("Sun");
                go.transform.SetParent(transform, false);
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox); // copy so the project asset is never changed
                RenderSettings.skybox = sky;
            }
            wasNight = IsNight;
            Apply();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing && gm.State != GameState.Inventory) return;
            hour += Time.deltaTime * 24f / (GameConfig.DayLengthMinutes * 60f);
            if (hour >= 24f) { hour -= 24f; day++; }
            Apply();
            if (IsNight != wasNight)
            {
                wasNight = IsNight;
                NightChanged?.Invoke(IsNight);
            }
        }

        public void Apply()
        {
            if (sun == null) return;
            // sun goes up at 6:00 in the east and down at 18:00 in the west
            float sunAngle = (hour - 6f) / 12f * 180f;
            float sunHeight = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
            float day01 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.25f, sunHeight));
            Darkness = 1f - day01;

            if (sunHeight > -0.05f)
            {
                sun.transform.rotation = Quaternion.Euler(Mathf.Clamp(sunAngle, 2f, 178f), -35f, 0f);
                sun.color = Color.Lerp(new Color(1f, 0.62f, 0.38f), new Color(1f, 0.96f, 0.9f), Mathf.Clamp01(sunHeight * 2.5f));
                sun.intensity = Mathf.Lerp(0.15f, 1.25f, day01);
            }
            else
            {
                // moonlight
                float moonAngle = sunAngle - 180f;
                sun.transform.rotation = Quaternion.Euler(Mathf.Clamp(moonAngle, 10f, 170f), 145f, 0f);
                sun.color = new Color(0.55f, 0.65f, 0.95f);
                sun.intensity = 0.13f;
            }

            var ambientDay = new Color(0.52f, 0.55f, 0.6f);
            var ambientNight = new Color(0.055f, 0.065f, 0.1f);
            RenderSettings.ambientLight = Color.Lerp(ambientNight, ambientDay, day01);

            var fogDay = new Color(0.72f, 0.78f, 0.85f);
            var fogDusk = new Color(0.75f, 0.55f, 0.45f);
            var fogNight = new Color(0.02f, 0.025f, 0.04f);
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(sunHeight) * 5f) * day01;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(fogNight, fogDay, day01), fogDusk, dusk * 0.6f);
            RenderSettings.fogStartDistance = Mathf.Lerp(8f, 70f, day01);
            RenderSettings.fogEndDistance = Mathf.Lerp(75f, 230f, day01);

            if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(0.06f, 1.2f, day01));
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
        }
    }
}
