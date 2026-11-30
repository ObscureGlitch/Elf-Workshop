using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElfWorkshop
{
    // When an emergency fires, the workshop's practical lights stutter for ~1.5 s: every point light dips
    // and the lantern/lamp glow meshes dim with it (ART_DIRECTION v2 §9). Visual only, no scene edits:
    // it creates itself after each scene load and listens to EventDirector.Changed.
    // 4 dips in 1.5 s (2.7 Hz, under the 3 Hz flash limit). Off under Reduce motion. Switch: LanternFlicker.Enabled.
    public class LanternFlicker : MonoBehaviour
    {
        public static bool Enabled = true;
        public static int LightCount, GlowCount;   // what it found, for checks

        const float Seconds = 1.5f;
        static readonly float[] Dips = { 0.08f, 0.42f, 0.8f, 1.18f };   // dip centres (s)
        const float DipHalfWidth = 0.07f, DipDepth = 0.75f;              // 0.75 = down to 25% light
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        readonly List<Light> lights = new List<Light>();
        readonly List<float> baseIntensity = new List<float>();
        readonly List<Renderer> glows = new List<Renderer>();
        readonly List<Color> baseGlow = new List<Color>();
        MaterialPropertyBlock block;
        float clock = Seconds;   // >= Seconds: idle
        bool rescan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Spawn(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            SceneManager.sceneLoaded -= Spawn;
            SceneManager.sceneLoaded += Spawn;
        }

        static void Spawn(Scene scene, LoadSceneMode mode)
        {
            var live = FindAnyObjectByType<LanternFlicker>();
            if (mode == LoadSceneMode.Additive && live) { live.rescan = true; return; }   // e.g. Env_Hub arriving after us
            new GameObject("Lantern Flicker").AddComponent<LanternFlicker>();
        }

        void Start() => Scan();

        // (Re)collects lights and glow meshes; runs again a frame after any additive scene load.
        void Scan()
        {
            if (clock < Seconds) { Apply(1f); clock = Seconds; }   // never rescan mid-dip
            block ??= new MaterialPropertyBlock();
            lights.Clear(); baseIntensity.Clear(); glows.Clear(); baseGlow.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Point) { lights.Add(l); baseIntensity.Add(l.intensity); }
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var m = r.sharedMaterial;
                if (!m || !m.name.Contains("Glow") || !m.HasProperty(Emission)) continue;
                if (!IsPractical(r.transform)) continue;
                glows.Add(r); baseGlow.Add(m.GetColor(Emission));
            }
            LightCount = lights.Count; GlowCount = glows.Count;
        }

        // Lanterns, lamps and string lights; not windows, signs or the tree.
        static bool IsPractical(Transform t)
        {
            for (; t; t = t.parent)
            {
                var n = t.name;
                if (n.Contains("Lantern") || n.Contains("Lamp") || n.Contains("Lights")) return true;
            }
            return false;
        }

        void OnEnable() => EventDirector.Changed += OnEmergency;
        void OnDisable() { EventDirector.Changed -= OnEmergency; if (clock < Seconds) Apply(1f); clock = Seconds; }

        void OnEmergency(int round, EventDirector.Kind kind)
        {
            if (kind != EventDirector.Kind.None) Play();
        }

        public void Play()
        {
            if (!Enabled || Juice.ReduceMotion) return;
            if (clock >= Seconds)   // idle: take the lights as they are now, in case something else changed them
                for (int i = 0; i < lights.Count; i++) if (lights[i]) baseIntensity[i] = lights[i].intensity;
            clock = 0f;
        }

        public static float Level(float t)
        {
            float dip = 0f;
            foreach (var c in Dips) dip = Mathf.Max(dip, 1f - Mathf.Abs(t - c) / DipHalfWidth);
            return 1f - DipDepth * Mathf.Clamp01(dip);
        }

        void Update()
        {
            if (rescan) { rescan = false; Scan(); }
            if (clock >= Seconds) return;
            clock += Time.deltaTime;
            Apply(clock >= Seconds ? 1f : Level(clock));
        }

        void Apply(float k)
        {
            for (int i = 0; i < lights.Count; i++) if (lights[i]) lights[i].intensity = baseIntensity[i] * k;
            for (int i = 0; i < glows.Count; i++)
            {
                var r = glows[i];
                if (!r) continue;
                if (k >= 1f) { r.SetPropertyBlock(null); continue; }   // back to the material's own glow
                r.GetPropertyBlock(block);
                block.SetColor(Emission, baseGlow[i] * k);
                r.SetPropertyBlock(block);
            }
        }
    }
}
