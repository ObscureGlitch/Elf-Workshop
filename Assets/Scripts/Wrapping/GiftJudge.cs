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
        [SerializeField] float shakeSeconds = 1.5f;
        [SerializeField] float shakeAmplitude = 0.12f;   // metres at full intensity
        [SerializeField] float shakeFrequency = 9f;      // shakes per second
        [SerializeField] float shakeForce = 0.45f;       // rips sheets with Glue below this at full shake
        [SerializeField] float dropHeight = 0.4f;
        [SerializeField] float dropForce = 0.55f;        // rips sheets with Glue below this on landing

        public bool Judging { get; private set; }
        public GiftResult LastResult { get; private set; }
        public int LastScore { get; private set; }
        public event Action<GiftResult, int> Judged;

        public Wrappable Toy => toy;
        public void SetToy(Wrappable newToy) => toy = newToy;

        // NightFlow calls this when a turn ends.
        public void Judge(float buildShortfall = 0f)
        {
            if (!Judging && toy) StartCoroutine(Run(buildShortfall));
        }

        IEnumerator Run(float buildShortfall)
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
            Juice.ShakeWindup(t.position);
            yield return new WaitForSeconds(0.7f);
            Sfx.Play("sfx_shake_rattle", t.position);

            // Shake: a wobble that grows from nothing to full force.
            for (float time = 0; time < shakeSeconds; time += Time.fixedDeltaTime)
            {
                float k = time / shakeSeconds;
                float wave = Mathf.Sin(time * shakeFrequency * 2f * Mathf.PI);
                rb.MovePosition(home + new Vector3(wave, 0.3f * Mathf.Abs(wave), 0) * shakeAmplitude * k);
                rb.MoveRotation(homeRot * Quaternion.Euler(0, 0, wave * 15f * k));
                RipWeakerThan(shakeForce * k, t, new Vector3(wave, 0.5f, 0) * 3f);
                yield return new WaitForFixedUpdate();
            }

            // Drop: lift, fall under gravity, thud.
            rb.MovePosition(home + Vector3.up * dropHeight);
            rb.MoveRotation(homeRot);
            yield return new WaitForFixedUpdate();
            float fall = Mathf.Sqrt(2f * dropHeight / -Physics.gravity.y);
            for (float time = 0; time < fall; time += Time.fixedDeltaTime)
            {
                rb.MovePosition(home + Vector3.up * (dropHeight + 0.5f * Physics.gravity.y * time * time));
                yield return new WaitForFixedUpdate();
            }
            rb.MovePosition(home);
            RipWeakerThan(dropForce, t, Vector3.up * 2.5f);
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
            LastScore = ScoreCalculator.Score(result, ScoreWeights.Default);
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
