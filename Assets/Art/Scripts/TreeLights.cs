using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElfWorkshop
{
    // The hub's giant tree shows the night's quota (vault/Design/Art-Hub.md §2):
    //   bulb bands light bottom to top as team coins climb to 100% (band k of N at k/N),
    //   the garland lights at 100%, the ornaments glow at 125%, the star light comes on at 150%.
    // Lit bulbs chase slowly gold -> red -> green -> blue (one colour peaks every 0.8 s, x0.6-1.0, never a strobe).
    // Reads QuotaBar.Progress; until a night sets it, Game art's "good night" scene look is left alone.
    // Finds the parts by name under HUB_GiantTree at runtime (no scene edits) and rescans after additive loads.
    // Reduce motion holds the chase steady and skips the pops. Switch: TreeLights.Enabled.
    public class TreeLights : MonoBehaviour
    {
        public static bool Enabled = true;
        public static int Bands;           // found, for checks
        public static float Shown = -1f;   // the progress the tree currently shows, for checks

        const string TreeName = "HUB_GiantTree";
        static readonly Regex BandName = new Regex(@"^Bulbs(Dim)?_B(\d+)$");
        static readonly string[] ChaseOrder = { "F5C542", "D2393D", "3CB05A", "5AA0FF" };   // gold, red, green, blue
        const float ChaseStep = 0.8f, PopSeconds = 0.25f, StarIntensityBoost = 1.4f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        class Band { public GameObject lit, dim; public int number; }
        struct Glow { public Renderer r; public Color baseColor; public int chase; }   // chase: 0-3, or -1 = no chase

        readonly List<Band> bands = new List<Band>();
        readonly List<Glow> bulbGlows = new List<Glow>();      // lit bulbs (chase)
        readonly List<Glow> ornamentGlows = new List<Glow>();  // lit ornaments (soft pulse)
        readonly List<Glow> starGlows = new List<Glow>();
        GameObject garland, garlandLit, ornaments, ornamentsLit;
        Transform garlandLitT, starT;
        Vector3 garlandLitScale;
        Light starLight;
        float starBase;
        MaterialPropertyBlock block;
        int litBands = -1; int stage = -1;   // stage: 0 under 100%, 1 garland, 2 ornaments, 3 star
        float popClock = 1f, starClock = 1f;
        bool found, rescan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Spawn(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            SceneManager.sceneLoaded -= Spawn;
            SceneManager.sceneLoaded += Spawn;
        }

        static void Spawn(Scene scene, LoadSceneMode mode)
        {
            var live = FindAnyObjectByType<TreeLights>();
            if (mode == LoadSceneMode.Additive && live) { live.rescan = true; return; }   // Env_Hub usually arrives after us
            new GameObject("Tree Lights").AddComponent<TreeLights>();
        }

        void Start() => Scan();

        void Scan()
        {
            block ??= new MaterialPropertyBlock();
            bands.Clear(); bulbGlows.Clear(); ornamentGlows.Clear(); starGlows.Clear();
            garland = garlandLit = ornaments = ornamentsLit = null; starLight = null; starT = null;
            litBands = -1; stage = -1; found = false;
            Transform tree = null;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == TreeName && t.gameObject.scene.isLoaded) { tree = t; break; }
            if (!tree) { Bands = 0; return; }

            var byNumber = new SortedDictionary<int, Band>();
            foreach (Transform c in tree)
            {
                var m = BandName.Match(c.name);
                if (m.Success)
                {
                    int n = int.Parse(m.Groups[2].Value);
                    if (!byNumber.TryGetValue(n, out var b)) byNumber[n] = b = new Band { number = n };
                    if (m.Groups[1].Success) b.dim = c.gameObject; else b.lit = c.gameObject;
                    ActivateChildren(c);
                    if (!m.Groups[1].Success) Collect(c, bulbGlows, true);
                    continue;
                }
                switch (c.name)
                {
                    case "Tree_Garland": garland = c.gameObject; ActivateChildren(c); break;
                    case "Tree_GarlandLit": garlandLit = c.gameObject; garlandLitT = c; garlandLitScale = c.localScale; ActivateChildren(c); break;
                    case "Tree_Ornaments": ornaments = c.gameObject; ActivateChildren(c); break;
                    case "Tree_OrnamentsLit": ornamentsLit = c.gameObject; ActivateChildren(c); Collect(c, ornamentGlows, false); break;
                    case "Tree_Star": starT = c; Collect(c, starGlows, false); break;
                    case "Light Star": starLight = c.GetComponent<Light>(); if (starLight) starBase = starLight.intensity; break;
                }
            }
            foreach (var b in byNumber.Values) if (b.lit) bands.Add(b);   // bottom to top (B1 is lowest)
            Bands = bands.Count;
            found = bands.Count > 0;
        }

        // The children must be on; visibility is driven by each group's root object.
        static void ActivateChildren(Transform t) { foreach (Transform c in t) c.gameObject.SetActive(true); }

        void Collect(Transform root, List<Glow> into, bool chase)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (!m || !m.HasProperty(Emission)) continue;
                int c = -1;
                if (chase) for (int i = 0; i < ChaseOrder.Length; i++) if (m.name.Contains(ChaseOrder[i])) c = i;
                into.Add(new Glow { r = r, baseColor = m.GetColor(Emission), chase = c });
            }
        }

        void Update()
        {
            if (rescan) { rescan = false; Scan(); }
            if (!found || !Enabled) return;
            float p = QuotaBar.Progress;
            if (p < 0f) return;   // no night yet: keep the scene's good-night look
            Shown = p;
            bool calm = Juice.ReduceMotion;

            int lit = Mathf.Clamp(Mathf.FloorToInt(p * bands.Count + 1e-4f), 0, bands.Count);
            if (lit != litBands)
            {
                for (int i = 0; i < bands.Count; i++)
                {
                    bands[i].lit.SetActive(i < lit);
                    if (bands[i].dim) bands[i].dim.SetActive(i >= lit);
                }
                litBands = lit;
            }

            int s = p >= 1.5f ? 3 : p >= 1.25f ? 2 : p >= 1f ? 1 : 0;
            if (s != stage)
            {
                if (garland) garland.SetActive(s < 1);
                if (garlandLit) garlandLit.SetActive(s >= 1);
                if (ornaments) ornaments.SetActive(s < 2);
                if (ornamentsLit) ornamentsLit.SetActive(s >= 2);
                if (starLight) starLight.enabled = s >= 3;
                if (stage >= 0 && s > stage && !calm)   // a step up while you watch: pop it
                {
                    if (s == 1) popClock = 0f;
                    if (s == 3) StarMoment();
                }
                stage = s;
            }

            Animate(Time.time, calm);
        }

        void StarMoment()
        {
            starClock = 0f;
            var sr = starT ? starT.GetComponentInChildren<Renderer>() : null;
            var at = sr ? sr.bounds.center : starLight ? starLight.transform.position : transform.position;
            FxPool.Play("FX_StarShine", at);
            FxPool.Play("FX_SparkleBurst", at);
            Sfx.Play("sfx_score_great", at, 0.8f);
        }

        void Animate(float t, bool calm)
        {
            // Bulb chase: each colour peaks in turn, one every ChaseStep seconds.
            for (int i = 0; i < bulbGlows.Count; i++)
            {
                var g = bulbGlows[i];
                if (!g.r || !g.r.gameObject.activeInHierarchy) continue;
                float k = 1f;
                if (!calm && g.chase >= 0)
                {
                    float phase = t / (ChaseStep * ChaseOrder.Length) - g.chase / (float)ChaseOrder.Length;
                    k = 0.6f + 0.4f * (0.5f + 0.5f * Mathf.Cos(phase * 2f * Mathf.PI));
                }
                SetGlow(g, k);
            }
            // Ornaments: a soft 0.25 Hz breathe once lit.
            float o = calm ? 1f : 0.8f + 0.2f * Mathf.Sin(t * 0.5f * Mathf.PI);
            for (int i = 0; i < ornamentGlows.Count; i++) if (ornamentGlows[i].r && ornamentGlows[i].r.gameObject.activeInHierarchy) SetGlow(ornamentGlows[i], o);
            // Star glow: dim until 150%, then full.
            float sg = stage >= 3 ? 1f : 0.25f;
            for (int i = 0; i < starGlows.Count; i++) if (starGlows[i].r) SetGlow(starGlows[i], sg);

            if (popClock < 1f && garlandLitT)
            {
                popClock = Mathf.Min(1f, popClock + Time.deltaTime / PopSeconds);
                const float s = 1.70158f; float x = popClock - 1f;
                garlandLitT.localScale = garlandLitScale * Mathf.Lerp(0.96f, 1f, x * x * ((s + 1f) * x + s) + 1f);
            }
            if (starClock < 1f && starLight)
            {
                starClock = Mathf.Min(1f, starClock + Time.deltaTime / 0.6f);
                starLight.intensity = starBase * Mathf.Lerp(StarIntensityBoost, 1f, starClock);   // a warm swell, then settle
            }
        }

        void SetGlow(Glow g, float k)
        {
            g.r.GetPropertyBlock(block);
            block.SetColor(Emission, g.baseColor * k);
            g.r.SetPropertyBlock(block);
        }
    }
}
