using System;

namespace ElfWorkshop
{
    // Coins, the night quota and the star grade. Pure logic: no UI, no saving, no UnityEngine.
    // Game Dev wires it: coins per gift after each judging, the quota at night start,
    // Stars / Overflow at night end. Overflow becomes the team's spendable coins (see Shop.cs).
    public static class Economy
    {
        public const int BasePerElf = 180;      // night 1 quota per elf, in coins
        public const int RisePerNight = 30;     // the quota grows by this per elf each night
        public const float SoloFactor = 0.9f;   // solo has nobody to help with emergencies

        // Higher value = more coins for the same wrap. Matches vault/Design/Toy Recipes.md.
        public static int ToyValue(string toyName)
        {
            string n = (toyName ?? "").ToLowerInvariant();
            if (n.Contains("block")) return 20;
            if (n.Contains("teddy")) return 30;
            if (n.Contains("train")) return 35;
            if (n.Contains("rocket")) return 45;
            if (n.Contains("robot")) return 50;
            return 30;
        }

        // coins = toy value x score quality (score/1000) x 2. Pass the score after the emergency penalty.
        // doubleFinal = true on round 5 (the double-points round pays double coins).
        public static int CoinsForGift(int toyValue, int score, bool doubleFinal = false)
        {
            int coins = (int)Math.Round(Math.Max(0, toyValue) * Math.Max(0, score) / 500.0);
            return doubleFinal ? coins * 2 : coins;
        }

        // Team quota in coins for a night (night 1 = the first). Rises every night.
        public static int Quota(int players, int night)
        {
            int p = Math.Max(1, players);
            int perElf = BasePerElf + RisePerNight * (Math.Max(1, night) - 1);
            double total = (double)perElf * p * (p == 1 ? SoloFactor : 1f);
            return (int)Math.Round(total);
        }

        // 0 = Christmas is cancelled (below quota), 1 = quota, 2 = +25%, 3 = +50%. Integer maths, exact edges.
        public static int Stars(int teamCoins, int quota)
        {
            if (quota <= 0) throw new ArgumentOutOfRangeException(nameof(quota), "Quota must be above zero.");
            long t = Math.Max(0, teamCoins);
            return t * 2 >= (long)quota * 3 ? 3 : t * 4 >= (long)quota * 5 ? 2 : t >= quota ? 1 : 0;
        }

        // Coins above the quota. This is what the team can spend in the shop.
        public static int Overflow(int teamCoins, int quota) => Math.Max(0, teamCoins - quota);

        // Coins still needed for the next star, or 0 at 3 stars. Drives "12 coins from the next star!".
        public static int ToNextStar(int teamCoins, int quota)
        {
            int[] needs = { quota, (quota * 5 + 3) / 4, (quota * 3 + 1) / 2 };
            foreach (int need in needs)
                if (teamCoins < need) return need - Math.Max(0, teamCoins);
            return 0;
        }

        // Call once from a test or a debug button: throws if the money rules ever break.
        public static void SelfCheck()
        {
            Check(ToyValue("Toy_BlockTower") == 20 && ToyValue("Toy_Robot") == 50 && ToyValue("???") == 30, "toy values");
            Check(CoinsForGift(50, 1000) == 100 && CoinsForGift(20, 500) == 20 && CoinsForGift(45, 0) == 0, "coins per gift");
            Check(CoinsForGift(45, 600, true) == 108, "double final pays double coins");
            Check(Quota(2, 1) == 360 && Quota(4, 1) == 720, "night 1 quota per player count");
            Check(Quota(1, 1) == 162, "solo quota is scaled down");
            Check(Quota(2, 3) == 480 && Quota(2, 3) > Quota(2, 2), "quota rises each night");
            int q = Quota(2, 1);
            Check(Stars(0, q) == 0 && Stars(359, q) == 0, "below quota = 0 stars (cancelled)");
            Check(Stars(360, q) == 1 && Stars(449, q) == 1, "quota = 1 star");
            Check(Stars(450, q) == 2 && Stars(539, q) == 2, "+25% = 2 stars");
            Check(Stars(540, q) == 3 && Stars(9999, q) == 3, "+50% = 3 stars");
            Check(Overflow(500, q) == 140 && Overflow(300, q) == 0, "overflow");
            Check(ToNextStar(300, q) == 60 && ToNextStar(400, q) == 50 && ToNextStar(540, q) == 0, "coins to next star");
        }

        static void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Economy self-check failed: " + what);
        }
    }
}
