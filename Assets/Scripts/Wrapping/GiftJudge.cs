using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // Santa's verdict, instantly (user: "remove Santa's shaking it part and just give the player the value").
    // No physics roll: every piece still on the gift holds 95% if it's taped down, 55% if it isn't.
    // Coverage + integrity + piece count go through ScoreCalculator as before.
    public class GiftJudge : MonoBehaviour
    {
        [SerializeField] Wrappable toy;
        [SerializeField] float tapedGlue = 0.8f;         // untaped flaps glue 0.35-0.75; one strip of tape adds 0.5
        const float TapedHold = 0.95f, LooseHold = 0.55f;

        public bool Judging => false;                    // instant now; ScorePop still asks
        public GiftResult LastResult { get; private set; }
        public int LastScore { get; private set; }
        public event Action<GiftResult, int> Judged;

        public Wrappable Toy => toy;
        public void SetToy(Wrappable newToy) => toy = newToy;

        // NightFlow calls this at hand-in. multiplier: unfixed emergency, final round.
        public void Judge(float buildShortfall = 0f, float multiplier = 1f)
        {
            if (!toy) return;
            var t = toy.transform;
            Physics.SyncTransforms();
            t.GetComponentsInChildren(sheetsOnToy);
            int pieces = 0; float held = 0f;
            foreach (var s in sheetsOnToy)
            {
                if ((s as UnityEngine.Object) == null || !s.Stuck) continue;
                pieces++;
                held += s.Glue >= tapedGlue ? TapedHold : LooseHold;
            }
            var result = new GiftResult
            {
                coverage = GiftMeasure.Coverage(t),
                integrity = pieces == 0 ? 0f : held / pieces,
                pieceCount = pieces,
                buildShortfall = buildShortfall,
            };
            LastResult = result;
            LastScore = Mathf.RoundToInt(ScoreCalculator.Score(result, ScoreWeights.Default) * multiplier);
            Debug.Log($"Santa's verdict: {LastScore} / {ScoreCalculator.MaxScore}  (coverage {result.coverage:P0}, integrity {result.integrity:P0}, {result.pieceCount} pieces)");
            Juice.Landed(t);
            Judged?.Invoke(result, LastScore);
        }

        readonly List<IWrapPiece> sheetsOnToy = new List<IWrapPiece>(); // flaps, tape, sheets: filled once per test, no per-step GC
    }
}
