using System;

namespace ElfWorkshop
{
    // Team quota and 0-3 stars per night. Pure logic: no UI, no saving, no UnityEngine.
    // Game Dev wires it: add up the players' night totals (solo: your own total), then Stars(total, Quota(...)).
    // Saving the best stars (PlayerPrefs) is Game Dev's job; BestStars says which value to keep.
    public static class Progression
    {
        public const int ScorePerRound = 400;   // the pace the quota expects from each elf per round

        // Team goal for a night. Pass doubleFinal = true when round 5 is worth double (Santa's Mood on),
        // so the goal counts it as one extra round.
        public static int Quota(int players, int rounds, bool doubleFinal = false) =>
            Math.Max(1, players) * (Math.Max(1, rounds) + (doubleFinal ? 1 : 0)) * ScorePerRound;

        // 0 = failed, 1 = 60% of quota, 2 = 100%, 3 = 140%. Integer maths, so the edges are exact.
        public static int Stars(int total, int quota)
        {
            if (quota <= 0) throw new ArgumentOutOfRangeException(nameof(quota), "Quota must be above zero.");
            long t = Math.Max(0, total);
            return t * 5 >= (long)quota * 7 ? 3 : t >= quota ? 2 : t * 5 >= (long)quota * 3 ? 1 : 0;
        }

        // Points still needed for the next star, or 0 at 3 stars. Drives "10 points from the next star!".
        public static int ToNextStar(int total, int quota)
        {
            if (quota <= 0) throw new ArgumentOutOfRangeException(nameof(quota), "Quota must be above zero.");
            int[] needs = { (quota * 3 + 4) / 5, quota, (quota * 7 + 4) / 5 };
            foreach (int need in needs)
                if (total < need) return need - Math.Max(0, total);
            return 0;
        }

        // The stars value to keep after a night: never goes down.
        public static int BestStars(int saved, int now) =>
            Math.Max(Math.Max(0, saved), Math.Max(0, Math.Min(3, now)));

        // Call once from a test or a debug button: throws if the star rules ever break.
        public static void SelfCheck()
        {
            int q = Quota(2, 5);
            Check(q == 4000, "two elves, five rounds = 4000");
            Check(Quota(1, 5) == 2000, "solo quota is one elf's share");
            Check(Quota(2, 5, true) == 4800, "double final counts as an extra round");
            Check(Stars(2000, q) == 0 && Stars(2399, q) == 0, "under 60% = 0 stars");
            Check(Stars(2400, q) == 1 && Stars(3999, q) == 1, "60% = 1 star");
            Check(Stars(4000, q) == 2 && Stars(5599, q) == 2, "100% = 2 stars");
            Check(Stars(5600, q) == 3 && Stars(99999, q) == 3, "140% = 3 stars");
            Check(Stars(-50, q) == 0, "negative total = 0 stars");
            Check(ToNextStar(2000, q) == 400 && ToNextStar(3990, q) == 10 && ToNextStar(5000, q) == 600, "points to next star");
            Check(ToNextStar(5600, q) == 0 && ToNextStar(6000, q) == 0, "no next star at 3");
            Check(BestStars(2, 1) == 2 && BestStars(1, 3) == 3 && BestStars(-1, 0) == 0 && BestStars(0, 9) == 3, "best stars never goes down");
        }

        static void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Progression self-check failed: " + what);
        }
    }
}
