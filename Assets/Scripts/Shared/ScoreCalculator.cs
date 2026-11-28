using System;

namespace ElfWorkshop
{
    [Serializable]
    public struct ScoreWeights
    {
        public float coverage;
        public float integrity;
        public float absurdity;

        // Santa's mood swaps these (tidy = more coverage, weird = more absurdity).
        public static ScoreWeights Default => new ScoreWeights { coverage = 0.4f, integrity = 0.4f, absurdity = 0.2f };
    }

    public struct GiftResult
    {
        public float coverage;     // 0..1 share of the toy hidden by paper
        public float integrity;    // 0..1 share of paper and tape still attached after the test
        public int pieceCount;     // paper + tape + ribbon pieces used
        public float buildShortfall; // 0..1, 0 = every part correct (the default), 1 = nothing right; missing or wrong parts raise it
    }

    // Plain static class, no Unity types: the physics side measures a GiftResult, this turns it into points.
    public static class ScoreCalculator
    {
        public const int MaxScore = 1000;
        const float AbsurdityRamp = 6f;     // pieces at which absurdity peaks (folded flaps + tape: a neat wrap is ~5-11)
        const float AbsurdityPlateau = 12f; // past this, more pieces start to cost points
        const float AbsurdityDecay = 10f;
        const float MaxBuildPenalty = 0.4f; // a toy with every part wrong keeps 60% of its score

        // Peaks at 6-12 pieces and falls after, so spamming paper can't farm points.
        public static float Absurdity01(int pieceCount)
        {
            float n = Math.Max(0, pieceCount);
            return Math.Min(1f, n / AbsurdityRamp) * (float)Math.Exp(-Math.Max(0f, n - AbsurdityPlateau) / AbsurdityDecay);
        }

        public static int Score(GiftResult r, ScoreWeights w)
        {
            float sum = w.coverage + w.integrity + w.absurdity;
            if (sum <= 0f) throw new ArgumentException("Score weights must add up to more than zero.", nameof(w));

            float weighted = w.coverage * Clamp01(r.coverage)
                           + w.integrity * Clamp01(r.integrity)
                           + w.absurdity * Absurdity01(r.pieceCount);
            float buildFactor = 1f - MaxBuildPenalty * Clamp01(r.buildShortfall);
            return (int)Math.Round(MaxScore * weighted / sum * buildFactor);
        }

        static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));

        // Call once from a test or a debug button: throws if the balance rules above ever break.
        public static void SelfCheck()
        {
            var w = ScoreWeights.Default;
            int clean = Score(new GiftResult { coverage = 1f, integrity = 1f, pieceCount = 0 }, w);
            int spam = Score(new GiftResult { coverage = 0f, integrity = 0f, pieceCount = 10000 }, w);
            if (clean != 800) throw new InvalidOperationException($"clean wrap should score 800, got {clean}");
            int lopsided = Score(new GiftResult { coverage = 1f, integrity = 1f, pieceCount = 0, buildShortfall = 1f }, w);
            if (spam >= clean) throw new InvalidOperationException("piece spam must not beat a clean wrap");
            int half = Score(new GiftResult { coverage = 1f, integrity = 1f, pieceCount = 0, buildShortfall = 0.5f }, w);
            if (!(clean > half && half > lopsided)) throw new InvalidOperationException("a complete build must beat a half-built one, which must beat a fully wrong one");
            if (lopsided != 480) throw new InvalidOperationException($"a fully wrong build should keep 60% (480), got {lopsided}");
            // The real contest: a neat 20-piece wrap must beat a 150-piece paper spam that rips half off.
            int neat = Score(new GiftResult { coverage = 0.85f, integrity = 1f, pieceCount = 20 }, w);
            int realSpam = Score(new GiftResult { coverage = 0.95f, integrity = 0.5f, pieceCount = 150 }, w);
            if (neat <= realSpam) throw new InvalidOperationException($"a neat wrap ({neat}) must beat paper spam ({realSpam})");
            // Tape: the same wrap holding together better must score higher.
            int untaped = Score(new GiftResult { coverage = 0.8f, integrity = 0.6f, pieceCount = 20 }, w);
            int taped = Score(new GiftResult { coverage = 0.8f, integrity = 0.95f, pieceCount = 24 }, w);
            if (taped <= untaped) throw new InvalidOperationException($"a taped wrap ({taped}) must beat the same wrap untaped ({untaped})");
        }
    }
}
