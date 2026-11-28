using UnityEngine;

namespace ElfWorkshop
{
    // The feel layer that sells the physics. Visual and audio only; Game Dev calls one line per event:
    //   Juice.SheetLanded(sheetVisual, collision.relativeVelocity.magnitude);   // when a sheet sticks
    //   Juice.Ripped(hitPoint, piecesInTheStack);                               // when paper tears off in the shake
    //   Juice.ShakeWindup(toy.position);                                        // right before the shake starts
    // No per-frame allocations: fixed-size squash slots and one reused particle system.
    public static class Juice
    {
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

        // Eased move into a local pose with a small scale overshoot at the end, instead of teleporting.
        // Parent first with worldPositionStays = true, so the glide starts where the part is now:
        //   t.SetParent(toy, true); Juice.GlideTo(t, localPos, localRot);
        public static void GlideTo(Transform t, Vector3 localPos, Quaternion localRot, float dur = 0.15f)
        {
            if (!t) return;
            JuiceRunner.Get().Glide(t, localPos, localRot, Mathf.Max(0.01f, dur));
        }
    }

    // Hidden helper that runs the squashes. Created on first use.
    public class JuiceRunner : MonoBehaviour
    {
        const int Slots = 64;
        const float SquashSeconds = 0.22f;

        static JuiceRunner instance;
        readonly Transform[] targets = new Transform[Slots];
        readonly Vector3[] baseScale = new Vector3[Slots];
        readonly float[] age = new float[Slots];
        readonly float[] amp = new float[Slots];
        ParticleSystem scraps;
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
                if (gTarget[i] == t) { slot = i; t.localScale = gScale[i]; break; } // restart: undo any overshoot first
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
                    // Overshoot tail: a quick 8% scale bump after arriving, then exact rest pose.
                    float tail = (gAge[i] - gDur[i]) / 0.12f;
                    t.localPosition = gToPos[i]; t.localRotation = gToRot[i];
                    if (tail >= 1f) { t.localScale = gScale[i]; gTarget[i] = null; continue; }
                    t.localScale = gScale[i] * (1f + 0.08f * Mathf.Sin(tail * Mathf.PI));
                    continue;
                }
                float e = 1f - (1f - x) * (1f - x) * (1f - x); // ease-out cubic
                t.localPosition = Vector3.LerpUnclamped(gFromPos[i], gToPos[i], e);
                t.localRotation = Quaternion.SlerpUnclamped(gFromRot[i], gToRot[i], e);
            }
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
            if (!scrapsLoaded)
            {
                scrapsLoaded = true;
                var prefab = Resources.Load<ParticleSystem>("FX_PaperScraps");
                if (prefab) scraps = Instantiate(prefab, transform);
            }
            if (!scraps) return;
            var p = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            scraps.Emit(p, count);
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
