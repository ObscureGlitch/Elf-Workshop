using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // Santa's test: shake the wrapped toy harder and harder, then drop it. Paper whose glue is weaker
    // than the force rips off (taking everything glued on top). Then coverage + integrity + piece count
    // go through ScoreCalculator.
    public class GiftJudge : MonoBehaviour
    {
        [SerializeField] Wrappable toy;
        [SerializeField] WrapTool wrapTool;
        [SerializeField] float shakeSeconds = 1.5f;      // the shaking part of Game art's ShakeCurve
        [SerializeField] float shakeForce = 0.45f;       // rips sheets with Glue below this at full shake
        [SerializeField] float dropForce = 0.55f;        // rips sheets with Glue below this on landing

        public bool Judging { get; private set; }
        public GiftResult LastResult { get; private set; }
        public int LastScore { get; private set; }
        public event Action<GiftResult, int> Judged;

        public Wrappable Toy => toy;
        public void SetToy(Wrappable newToy) => toy = newToy;

        // NightFlow calls this when a turn ends.
        // multiplier: game-flow modifiers applied after ScoreCalculator (unfixed emergency, final round).
        public void Judge(float buildShortfall = 0f, float multiplier = 1f)
        {
            if (!Judging && toy) StartCoroutine(Run(buildShortfall, multiplier));
        }

        IEnumerator Run(float buildShortfall, float multiplier)
        {
            Judging = true;
            bool toolWasOn = wrapTool.enabled;
            wrapTool.enabled = false;
            var t = toy.transform;
            var rb = t.GetComponent<Rigidbody>();
            Vector3 home = t.position;
            Quaternion homeRot = t.rotation;
            int before = GiftMeasure.StuckSheets(t);
            t.GetComponentsInChildren(sheetsOnToy);
            // Game art's ShakeCurve: wind-up lift and tilt, hold, k² shake, drop, landing bounces.
            Juice.ShakeWindup(t.position);
            float total = ShakeCurve.Total(shakeSeconds);
            float shakeEnd = ShakeCurve.ShakeStart + shakeSeconds;
            float landAt = shakeEnd + ShakeCurve.Drop;
            bool rattling = false, landed = false;
            for (float time = 0f; time <= total; time += Time.fixedDeltaTime)
            {
                ShakeCurve.Pose(time, shakeSeconds, out var offset, out var rot);
                rb.MovePosition(home + offset);
                rb.MoveRotation(homeRot * rot);
                if (!rattling && time >= ShakeCurve.ShakeStart) { rattling = true; Sfx.Play("sfx_shake_rattle", t.position); }
                if (time >= ShakeCurve.ShakeStart && time < shakeEnd)
                {
                    float k = (time - ShakeCurve.ShakeStart) / shakeSeconds;
                    RipWeakerThan(shakeForce * k, t, new Vector3(Mathf.Sign(offset.x), 0.5f, 0f) * 3f);
                }
                if (!landed && time >= landAt) { landed = true; RipWeakerThan(dropForce, t, Vector3.up * 2.5f); }
                yield return new WaitForFixedUpdate();
            }
            rb.MovePosition(home);
            rb.MoveRotation(homeRot);
            yield return new WaitForSeconds(0.5f); // let scraps clear before Santa looks

            int after = GiftMeasure.StuckSheets(t);
            var result = new GiftResult
            {
                coverage = GiftMeasure.Coverage(t),
                integrity = before == 0 ? 0f : (float)after / before,
                pieceCount = before,
                buildShortfall = buildShortfall,
            };
            LastResult = result;
            LastScore = Mathf.RoundToInt(ScoreCalculator.Score(result, ScoreWeights.Default) * multiplier);
            Debug.Log($"Santa's verdict: {LastScore} / {ScoreCalculator.MaxScore}  (coverage {result.coverage:P0}, integrity {result.integrity:P0}, {result.pieceCount} pieces)");
            Judged?.Invoke(result, LastScore);

            wrapTool.enabled = toolWasOn;
            Judging = false;
        }

        readonly List<PaperSheet> sheetsOnToy = new List<PaperSheet>(); // filled once per test, no per-step GC

        void RipWeakerThan(float force, Transform t, Vector3 fling)
        {
            foreach (var s in sheetsOnToy)
            {
                if (!s) continue;
                if (!s.Stuck || s.Glue >= force || !s.transform.IsChildOf(t)) continue;
                var outward = (s.transform.position - t.position).normalized;
                s.Detach(fling + outward * 2f + UnityEngine.Random.insideUnitSphere);
            }
        }
    }
}
