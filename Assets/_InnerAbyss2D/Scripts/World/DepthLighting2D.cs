using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Volume lighting for normal-mapped actors (protagonists, enemies, boss): a distant, grazing key
    /// light that follows the camera (soft "sun" from the upper left of the screen) plus normal-map
    /// shading on every local Light2D (lanterns, glows, cores), so actors pick up rims from nearby
    /// light like painted 3D forms. Flat sprites (no normal map) receive almost the same light as
    /// before: the key's flat contribution is subtracted from the scene's global light.
    /// Light2D exposes normal-map settings read-only at runtime; they are set through their
    /// serialized fields (URP 17.x: m_NormalMapQuality / m_NormalMapDistance).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DepthLighting2D : MonoBehaviour
    {
        // Key light placement relative to the camera (units) and its virtual height above the plane.
        private static readonly Vector2 KeyOffset = new Vector2(-34f, 30f);
        private const float KeyHeight = 26f;
        private const float KeyIntensity = .5f;
        private const float LocalLightHeight = 6f;   // normal-map distance for local lights (keeps their flat look)

        private static readonly FieldInfo QualityField = typeof(Light2D).GetField("m_NormalMapQuality", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo DistanceField = typeof(Light2D).GetField("m_NormalMapDistance", BindingFlags.NonPublic | BindingFlags.Instance);

        private Light2D key;
        private Light2D global;
        private float globalBase;
        private float scanTimer;
        private readonly HashSet<Light2D> processed = new HashSet<Light2D>();

        public Light2D Key => key;
        public int NormalMappedLights => processed.Count;
        public static bool Supported => QualityField != null && DistanceField != null;

        public static DepthLighting2D Install()
        {
            var existing = FindAnyObjectByType<DepthLighting2D>();
            if (existing != null) return existing;
            if (!Supported)
            {
                Debug.LogWarning("[DepthLighting2D] Light2D normal-map fields not found (URP changed); actors stay flat-lit.");
                return null;
            }
            var go = new GameObject("[INNER ABYSS] Depth lighting");
            return go.AddComponent<DepthLighting2D>();
        }

        /// <summary>Enables normal-map shading on a light (no-op if unsupported).</summary>
        public static void EnableNormals(Light2D light, float height)
        {
            if (light == null || !Supported) return;
            QualityField.SetValue(light, Light2D.NormalMapQuality.Accurate);
            DistanceField.SetValue(light, height);
        }

        private void Start()
        {
            // anything no painted plane covers (deep caves) reads as dark living tissue, not teal void
            if (Camera.main != null) Camera.main.backgroundColor = new Color(.075f, .022f, .035f, 1f);
            foreach (var l in FindObjectsByType<Light2D>())
                if (l.lightType == Light2D.LightType.Global) { global = l; break; }

            var keyObject = new GameObject("Key light (grazing, normal-mapped)");
            keyObject.transform.SetParent(transform, false);
            key = keyObject.AddComponent<Light2D>();
            key.lightType = Light2D.LightType.Point;
            key.pointLightInnerRadius = 70f;
            key.pointLightOuterRadius = 110f;
            key.falloffIntensity = .5f;
            key.color = new Color(1f, .93f, .86f, 1f);   // warm, against the cool global fill
            key.intensity = KeyIntensity;
            key.shadowsEnabled = false;
            EnableNormals(key, KeyHeight);
            processed.Add(key);

            if (global != null)
            {
                // a flat (camera-facing) surface receives cos(elevation) of the key
                float flat = KeyHeight / Mathf.Sqrt(KeyOffset.sqrMagnitude + KeyHeight * KeyHeight);
                globalBase = global.intensity;
                global.intensity = Mathf.Max(.2f, globalBase - KeyIntensity * flat);
                processed.Add(global);
            }
            ScanLights();
            LateUpdate();
        }

        private void OnDestroy()
        {
            if (global != null && globalBase > 0f) global.intensity = globalBase;
        }

        private void ScanLights()
        {
            foreach (var l in FindObjectsByType<Light2D>())
            {
                if (processed.Contains(l) || l.lightType == Light2D.LightType.Global) continue;
                EnableNormals(l, LocalLightHeight);
                processed.Add(l);
            }
            processed.RemoveWhere(l => l == null);
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (key != null && cam != null)
                key.transform.position = new Vector3(cam.transform.position.x + KeyOffset.x, cam.transform.position.y + KeyOffset.y, 0f);
            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer > 0f) return;
            scanTimer = 1f;   // lights spawned at runtime (pickups, checkpoints, boss) join within a second
            ScanLights();
        }
    }
}
