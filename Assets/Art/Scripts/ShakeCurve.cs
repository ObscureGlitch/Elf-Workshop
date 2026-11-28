using UnityEngine;

namespace ElfWorkshop
{
    // The shake test as a pose curve. GiftJudge keeps the Rigidbody and does:
    //   ShakeCurve.Pose(t, shakeSeconds, out var offset, out var rot);
    //   rb.MovePosition(home + offset); rb.MoveRotation(homeRot * rot);
    // for t from 0 to ShakeCurve.Total(shakeSeconds). Pure math, no allocations, no state.
    //
    // Phases: anticipation (lift 5 cm, tilt back 10°, eased) -> 0.15 s hold at the top ->
    // shake ramping as k² (slow start, violent end) -> quick drop -> 3 small landing bounces (2 cm) that settle.
    public static class ShakeCurve
    {
        public const float Anticipation = 0.5f;
        public const float Hold = 0.15f;
        public const float Drop = 0.12f;
        public const float Bounce = 0.45f;
        const float Lift = 0.05f, Tilt = -10f;
        const float ShakeX = 0.035f, ShakeY = 0.02f, RollDeg = 22f, PitchDeg = 12f;
        const float BounceHeight = 0.02f;

        public static float Total(float shakeSeconds) => Anticipation + Hold + shakeSeconds + Drop + Bounce;

        // Seconds from the start at which the shake itself begins (useful to time the rattle sound).
        public static float ShakeStart => Anticipation + Hold;

        public static void Pose(float t, float shakeSeconds, out Vector3 offset, out Quaternion rotation)
        {
            float s0 = Anticipation + Hold, s1 = s0 + shakeSeconds, d1 = s1 + Drop;
            if (t <= 0f) { offset = Vector3.zero; rotation = Quaternion.identity; return; }

            if (t < Anticipation) // wind-up: ease in and out of the lift
            {
                float a = Smooth(t / Anticipation);
                offset = new Vector3(0f, Lift * a, 0f);
                rotation = Quaternion.Euler(Tilt * a, 0f, 0f);
                return;
            }
            if (t < s0) { offset = new Vector3(0f, Lift, 0f); rotation = Quaternion.Euler(Tilt, 0f, 0f); return; }

            if (t < s1) { Shake(t - s0, shakeSeconds, out offset, out rotation); return; }

            if (t < d1) // drop: from the last shake pose down to rest, accelerating like gravity
            {
                Shake(shakeSeconds, shakeSeconds, out var endOff, out var endRot);
                float u = (t - s1) / Drop;
                float g = u * u;
                offset = Vector3.LerpUnclamped(endOff, Vector3.zero, g);
                rotation = Quaternion.Slerp(endRot, Quaternion.identity, g);
                return;
            }

            float b = (t - d1) / Bounce;
            if (b >= 1f) { offset = Vector3.zero; rotation = Quaternion.identity; return; }
            // Three humps, each lower than the last.
            float hop = Mathf.Abs(Mathf.Sin(b * Mathf.PI * 3f)) * Mathf.Exp(-4f * b) * (1f - b);
            offset = new Vector3(0f, BounceHeight * hop, 0f);
            rotation = Quaternion.Euler(0f, 0f, 3f * hop * (b < 0.33f ? 1f : -1f));
        }

        // k² ramp; the tilt from the wind-up fades out as the shake takes over.
        static void Shake(float local, float shakeSeconds, out Vector3 offset, out Quaternion rotation)
        {
            float k = Mathf.Clamp01(local / Mathf.Max(0.01f, shakeSeconds));
            float amp = k * k;
            float w1 = local * 2f * Mathf.PI * 7.3f, w2 = local * 2f * Mathf.PI * 9.1f; // two out-of-step wobbles
            offset = new Vector3(Mathf.Sin(w1) * ShakeX * amp, Lift + Mathf.Sin(w2) * ShakeY * amp, 0f);
            rotation = Quaternion.Euler(Tilt * (1f - k) + Mathf.Sin(w2 + 1f) * PitchDeg * amp, 0f, Mathf.Sin(w1) * RollDeg * amp);
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);

        // Run once (script eval or a test): throws if the curve starts or ends off rest, or ever jumps.
        public static void SelfCheck(float shakeSeconds = 2f)
        {
            Pose(0f, shakeSeconds, out var o, out var r);
            if (o != Vector3.zero || r != Quaternion.identity) throw new System.Exception("ShakeCurve must start at rest");
            Pose(Total(shakeSeconds), shakeSeconds, out o, out r);
            if (o != Vector3.zero || r != Quaternion.identity) throw new System.Exception("ShakeCurve must end at rest");
            const float step = 1f / 240f;
            Pose(0f, shakeSeconds, out var prev, out var prevR);
            for (float t = step; t <= Total(shakeSeconds); t += step)
            {
                Pose(t, shakeSeconds, out o, out r);
                if ((o - prev).magnitude > 0.02f || Quaternion.Angle(r, prevR) > 8f)
                    throw new System.Exception($"ShakeCurve jumps at t={t:F3}s");
                prev = o; prevR = r;
            }
        }
    }
}
