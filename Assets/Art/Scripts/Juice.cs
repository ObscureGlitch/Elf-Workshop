using System.Collections;
using UnityEngine;

namespace ElfWorkshop
{
    // The feel layer that sells the physics. Visual and audio only; Game Dev calls one line per event:
    //   Juice.SheetLanded(sheetVisual, collision.relativeVelocity.magnitude);   // when a sheet sticks
    //   Juice.Ripped(hitPoint, piecesInTheStack);                               // when paper tears off in the shake
    //   Juice.ShakeWindup(toy.position);                                        // right before the shake starts
    //   Juice.PickedUp(part);              // NightFlow, before the part is hidden in the bag
    //   Juice.Folded(flap.transform, at);  // PaperFlap, when a fold finishes
    //   Juice.TapeCut(lastPoint);          // WrapStation.Cut
    //   Juice.TapeGrip(point);             // WrapStation.Cut, where a strip reinforces a flap
    //   Juice.Landed(toy);                 // GiftJudge, at the drop landing
    // Snap FX ride on GlideTo (only ToyAssembly.TryPlace uses it). Score FX live in ScorePop.
    // No per-frame allocations: fixed-size squash slots and one reused particle system per effect.
    public static class Juice
    {
        // On/off per effect group, so any of them can be cut if it costs frames.
        public static bool PickupFx = true, SnapFx = true, WrapFx = true, JudgeFx = true, ScoreFx = true;

        // Turns off hand kick, FOV kick and flashing. Saved between visits. Game Dev's settings toggle sets it.
        const string ReduceKey = "fx.reduceMotion";
        static int reduce = -1;
        public static bool ReduceMotion
        {
            get { if (reduce < 0) reduce = PlayerPrefs.GetInt(ReduceKey, 0); return reduce == 1; }
            set { reduce = value ? 1 : 0; PlayerPrefs.SetInt(ReduceKey, reduce); PlayerPrefs.Save(); }
        }

        // Impact speed (m/s) mapped to 0..1. Soft taps are quiet and high, hard slaps are loud and lower.
        public static float Impact01(float speed) => Mathf.InverseLerp(0.5f, 8f, speed);

        public static void SheetLanded(Transform sheet, float impactSpeed)
        {
            if (!sheet) return;
            float k = Impact01(impactSpeed);
            Sfx.Play("sfx_crinkle", sheet.position, Mathf.Lerp(0.25f, 1f, k), 0.06f, Mathf.Lerp(1.15f, 0.85f, k));
            JuiceRunner.Get().Squash(sheet, Mathf.Lerp(0.12f, 0.35f, k));
        }

        public static void Ripped(Vector3 at, int pieces)
        {
            float k = Mathf.Clamp01(pieces / 12f);   // a big stack sounds bigger and lower
            Sfx.Play("sfx_tear", at, Mathf.Lerp(0.5f, 1f, k), 0.05f, Mathf.Lerp(1.1f, 0.85f, k));
            JuiceRunner.Get().Scraps(at, Mathf.Clamp(pieces * 3, 6, 40));
        }

        public static void ShakeWindup(Vector3 at) => Sfx.Play("sfx_windup", at);

        // Eased move into a local pose, then a squash pop, a sparkle ring and a flash (the part snapping in).
        // Parent first with worldPositionStays = true, so the glide starts where the part is now:
        //   t.SetParent(toy, true); Juice.GlideTo(t, localPos, localRot);
        public static void GlideTo(Transform t, Vector3 localPos, Quaternion localRot, float dur = 0.15f)
        {
            if (!t) return;
            JuiceRunner.Get().Glide(t, localPos, localRot, Mathf.Max(0.01f, dur));
        }

        public static void PickedUp(Transform part)
        {
            if (!PickupFx || !part) return;
            JuiceRunner.Get().Burst(JuiceRunner.Fx.Sparkle, part.position, 12, PartColour(part), 1.4f);
        }

        public static void Folded(Transform flap, Vector3 at)
        {
            if (!WrapFx) return;
            var r = JuiceRunner.Get();
            r.Scraps(at, 8);
            if (flap) r.Squash(flap, 0.12f);
        }

        public static void TapeCut(Vector3 at)
        {
            if (WrapFx) JuiceRunner.Get().Burst(JuiceRunner.Fx.Sparkle, at, 8, Palette.Highlight, 1f);
        }

        // "Stuck": a small flat ring where the tape grips a flap.
        public static void TapeGrip(Vector3 at)
        {
            if (WrapFx) JuiceRunner.Get().Ring(at, 8, Palette.Highlight, 0.6f);
        }

        public static void Landed(Transform toy)
        {
            if (!JudgeFx || !toy) return;
            JuiceRunner.Get().Ring(toy.position, 10, Palette.Dust, 1.2f, JuiceRunner.Fx.Dust);
            Kick(0.5f);
        }

        // A bad wrap falls apart in one cartoon burst (ScorePop calls this on a low-integrity result).
        public static void Burst(Vector3 at)
        {
            if (!JudgeFx) return;
            var r = JuiceRunner.Get();
            r.Scraps(at, 40);
            r.Ring(at, 12, Palette.Dust, 1.6f, JuiceRunner.Fx.Dust);
            Kick(1f);
        }

        public static void Coins(Vector3 at, int count)
        {
            if (ScoreFx) JuiceRunner.Get().Burst(JuiceRunner.Fx.Coin, at, Mathf.Clamp(count, 0, 30), Palette.Accent, 2.5f);
        }

        // "+N coins" flies from the gift into the HUD quota bar, which flashes and counts up.
        public static void CoinsEarned(int coins, Vector3 giftWorldPos) => QuotaBar.Earned(coins, giftWorldPos);

        // Tiny first-person "nudge" on the hands (the camera itself belongs to ElfController).
        public static void Kick(float amount)
        {
            if (!ReduceMotion) ViewModelSway.Kick(amount);
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static Color PartColour(Transform t)
        {
            var r = t.GetComponentInChildren<Renderer>();
            var m = r ? r.sharedMaterial : null;
            return m && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Palette.Highlight;
        }
    }

    // Hidden helper that runs the squashes and owns the pooled particle systems. Created on first use.
    public class JuiceRunner : MonoBehaviour
    {
        public enum Fx { Sparkle, Dust, Coin }

        const int Slots = 64;
        const float SquashSeconds = 0.22f;

        static JuiceRunner instance;
        readonly Transform[] targets = new Transform[Slots];
        readonly Vector3[] baseScale = new Vector3[Slots];
        readonly float[] age = new float[Slots];
        readonly float[] amp = new float[Slots];
        ParticleSystem scraps;
        readonly ParticleSystem[] pools = new ParticleSystem[3];
        bool scrapsLoaded;

        // Glide slots (separate from squash so a part can glide and later squash).
        readonly Transform[] gTarget = new Transform[Slots];
        readonly Vector3[] gFromPos = new Vector3[Slots], gToPos = new Vector3[Slots], gScale = new Vector3[Slots];
        readonly Quaternion[] gFromRot = new Quaternion[Slots], gToRot = new Quaternion[Slots];
        readonly float[] gAge = new float[Slots], gDur = new float[Slots];

        public void Glide(Transform t, Vector3 toPos, Quaternion toRot, float dur)
        {
            int slot = -1;
            for (int i = 0; i < Slots; i++)
            {
                if (gTarget[i] == t) { slot = i; t.localScale = gScale[i]; break; } // restart from the true scale
                if (slot < 0 && !gTarget[i]) slot = i;
            }
            if (slot < 0) { t.localPosition = toPos; t.localRotation = toRot; return; } // all busy: just snap
            gTarget[slot] = t;
            gFromPos[slot] = t.localPosition; gFromRot[slot] = t.localRotation; gScale[slot] = t.localScale;
            gToPos[slot] = toPos; gToRot[slot] = toRot;
            gAge[slot] = 0f; gDur[slot] = dur;
        }

        void UpdateGlides(float dt)
        {
            for (int i = 0; i < Slots; i++)
            {
                var t = gTarget[i];
                if (!t) { gTarget[i] = null; continue; }
                gAge[i] += dt;
                float x = gAge[i] / gDur[i];
                if (x >= 1f)
                {
                    t.localPosition = gToPos[i]; t.localRotation = gToRot[i]; t.localScale = gScale[i];
                    gTarget[i] = null;
                    Snapped(t);
                    continue;
                }
                float e = 1f - (1f - x) * (1f - x) * (1f - x); // ease-out cubic
                t.localPosition = Vector3.LerpUnclamped(gFromPos[i], gToPos[i], e);
                t.localRotation = Quaternion.SlerpUnclamped(gFromRot[i], gToRot[i], e);
            }
        }

        // Arrival: squash pop always (it replaces the old 8% bump); ring, flash and kick when SnapFx is on.
        void Snapped(Transform t)
        {
            Squash(t, 0.25f);
            if (!Juice.SnapFx) return;
            Ring(t.position, 16, Palette.Highlight, 1.3f);
            if (!Juice.ReduceMotion) StartCoroutine(Flash(t));
            Juice.Kick(0.35f);
        }

        // One 0.1 s solid flash (well under 3 per second), then the part's own colours come back.
        static MaterialPropertyBlock flashBlock;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        IEnumerator Flash(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();   // allocates once per snap; snaps are rare
            flashBlock ??= new MaterialPropertyBlock();
            flashBlock.SetColor(BaseColorId, Palette.Highlight);
            foreach (var r in rs) r.SetPropertyBlock(flashBlock);
            yield return new WaitForSeconds(0.1f);
            foreach (var r in rs) if (r) r.SetPropertyBlock(null);
        }

        public static JuiceRunner Get()
        {
            if (instance) return instance;
            var go = new GameObject("Juice Runner");
            DontDestroyOnLoad(go);
            return instance = go.AddComponent<JuiceRunner>();
        }

        // Flat sheet slap: spreads out and flattens, then wobbles back. Re-squashing the same sheet restarts it.
        public void Squash(Transform t, float amount)
        {
            int free = -1;
            for (int i = 0; i < Slots; i++)
            {
                if (targets[i] == t) { age[i] = 0f; amp[i] = amount; return; }
                if (free < 0 && !targets[i]) free = i;
            }
            if (free < 0) return; // shortcut: drops squashes past 64 at once; raise Slots if a big spray ever looks flat
            targets[free] = t; baseScale[free] = t.localScale; age[free] = 0f; amp[free] = amount;
        }

        public void Scraps(Vector3 at, int count)
        {
            LoadScraps();
            if (!scraps) return;
            var p = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            scraps.Emit(p, count);
        }

        // Puff in every direction (sparkles shoot up, coins arc out and fall).
        public void Burst(Fx kind, Vector3 at, int count, Color colour, float speed)
        {
            var ps = Pool(kind);
            if (!ps || count <= 0) return;
            var p = new ParticleSystem.EmitParams { position = at, startColor = colour, applyShapeToPosition = true };
            for (int i = 0; i < count; i++)
            {
                var v = Random.onUnitSphere; v.y = Mathf.Abs(v.y) + 0.6f;
                p.velocity = v.normalized * speed * Random.Range(0.6f, 1f);
                ps.Emit(p, 1);
            }
        }

        // Flat ring on the bench plane: snap sparkles, tape grip, dust on landing.
        public void Ring(Vector3 at, int count, Color colour, float speed, Fx kind = Fx.Sparkle)
        {
            var ps = Pool(kind);
            if (!ps) return;
            var p = new ParticleSystem.EmitParams { startColor = colour };
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                var d = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a));
                p.position = at + d * 0.05f;
                p.velocity = d * speed;
                ps.Emit(p, 1);
            }
        }

        void LoadScraps()
        {
            if (scrapsLoaded) return;
            scrapsLoaded = true;
            var prefab = Resources.Load<ParticleSystem>("FX_PaperScraps");
            if (prefab) scraps = Instantiate(prefab, transform);
        }

        // Every pool is a clone of FX_PaperScraps (same mesh and M_Confetti material), retuned here,
        // so there are no new assets and nothing for WebGL to strip. Budget (max alive): sparkle 80, dust 40, coin 60.
        ParticleSystem Pool(Fx kind)
        {
            int i = (int)kind;
            if (pools[i]) return pools[i];
            var prefab = Resources.Load<ParticleSystem>("FX_PaperScraps");
            if (!prefab) return null;
            var ps = pools[i] = Instantiate(prefab, transform);
            ps.name = "FX_" + kind;
            var main = ps.main;
            var shape = ps.shape;
            var size = ps.sizeOverLifetime;
            size.enabled = true; size.separateAxes = false;
            main.startSize3D = false;   // the scraps are flat 3D sizes; sparkle and dust are little cubes
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            switch (kind)
            {
                case Fx.Sparkle:
                    main.maxParticles = 80; main.startLifetime = 0.35f; main.gravityModifier = 0.2f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.025f);
                    shape.radius = 0.03f;
                    break;
                case Fx.Dust:
                    main.maxParticles = 40; main.startLifetime = 0.45f; main.gravityModifier = -0.05f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
                    shape.radius = 0.05f;
                    break;
                case Fx.Coin:
                    main.maxParticles = 60; main.startLifetime = 0.9f; main.gravityModifier = 1.2f;
                    main.startSize3D = true;
                    main.startSizeX = 0.05f; main.startSizeY = 0.012f; main.startSizeZ = 0.05f; // flat gold discs
                    shape.radius = 0.05f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0.7f, 1f, 1f, 0f));
                    break;
            }
            var col = ps.colorOverLifetime;
            col.enabled = false;   // keep the colour we emit with (all from Palette)
            return ps;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateGlides(dt);
            for (int i = 0; i < Slots; i++)
            {
                var t = targets[i];
                if (!t) { targets[i] = null; continue; }
                age[i] += dt;
                float x = age[i] / SquashSeconds;
                if (x >= 1f) { t.localScale = baseScale[i]; targets[i] = null; continue; }
                // Damped wobble: big spread at impact, small overshoot back, settles at 1.
                float w = amp[i] * Mathf.Cos(x * Mathf.PI * 1.5f) * (1f - x);
                var b = baseScale[i];
                t.localScale = new Vector3(b.x * (1f + w), b.y * (1f - w), b.z * (1f + w));
            }
        }
    }
}
