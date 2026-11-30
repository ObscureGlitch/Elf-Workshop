using System;
using System.Text;

namespace ElfWorkshop
{
    public enum ShopItem { BigRoll, TapeGun, HotGlue, StressScanner, Handcart, Clamp } // append only: the save flags follow this order

    public readonly struct ShopItemInfo
    {
        public readonly ShopItem Item;
        public readonly string Name;
        public readonly int Price;
        public readonly string Blurb;   // English fallback. The real copy is in vault/Design/UI Text.md.

        public ShopItemInfo(ShopItem item, string name, int price, string blurb)
        {
            Item = item; Name = name; Price = price; Blurb = blurb;
        }
    }

    // The team's shop: one wallet and four one-time upgrades, shared by every elf in the night.
    // Pure logic: no UI, no saving, no UnityEngine. Game Dev saves Serialize() in PlayerPrefs and the host
    // can sync the same string as one session property. Spendable coins = Economy.Overflow after a night.
    // The team wallet as gameplay sees it. ShopState is the local/host copy; Netcode's mirror implements the same
    // interface (vault/Tech/Net-Coop-M1.md "Team wallet"): Buy on a client sends a request and returns false until
    // the host's answer arrives and Changed fires.
    public interface IWallet
    {
        int Coins { get; }
        bool Owns(ShopItem item);
        bool CanBuy(ShopItem item);
        bool Buy(ShopItem item);
        void AddCoins(int amount);
        string Serialize();
        event Action Changed;
    }

    // Item effects, read by gameplay where it already holds the number. Work on any wallet (local or mirror).
    public static class WalletEffects
    {
        public static float SheetScale(this IWallet w) => w.Owns(ShopItem.BigRoll) ? 1.25f : 1f;          // flat-sheet size
        public static float MaxTapeLength(this IWallet w) => w.Owns(ShopItem.TapeGun) ? 0.9f : 0.6f;      // metres per strip
        public static int TapeStripCap(this IWallet w) => w.Owns(ShopItem.TapeGun) ? 20 : 12;             // strips per round
        public static int HotGlueFixesPerNight(this IWallet w) => w.Owns(ShopItem.HotGlue) ? 3 : 0;       // instant fixes
        public static bool ShowWeakSpots(this IWallet w) => w.Owns(ShopItem.StressScanner);                // red spots before the shake
        public static bool HasHandcart(this IWallet w) => w.Owns(ShopItem.Handcart);                        // solo Big Order carry (Spec-Coop-M1 4)
        public static int ClampsPerRound(this IWallet w) => w.Owns(ShopItem.Clamp) ? 2 : 0;                 // solo springy-flap holder
    }

    public sealed class ShopState : IWallet
    {
        public static readonly ShopItemInfo[] Catalog =
        {
            new ShopItemInfo(ShopItem.BigRoll,       "Big Roll",       50, "Bigger paper sheets."),
            new ShopItemInfo(ShopItem.TapeGun,       "Tape Gun",       50, "Longer tape strips, more of them."),
            new ShopItemInfo(ShopItem.HotGlue,       "Hot Glue",       80, "3 instant emergency fixes per night."),
            new ShopItemInfo(ShopItem.StressScanner, "Stress Scanner", 70, "Weak spots glow red before the shake."),
            new ShopItemInfo(ShopItem.Handcart,      "Handcart",       90, "Push a Big Order to the belt on your own."),
            new ShopItemInfo(ShopItem.Clamp,         "Clamp",          60, "Clamps hold springy flaps down: 2 per round."),
        };

        readonly bool[] owned = new bool[Catalog.Length];

        public int Coins { get; private set; }

        public static int PriceOf(ShopItem item) => Catalog[(int)item].Price;

        public bool Owns(ShopItem item) => owned[(int)item];

        public bool CanBuy(ShopItem item) => !Owns(item) && Coins >= PriceOf(item);

        // Returns true if bought. False (and nothing changes) if already owned or not enough coins.
        public bool Buy(ShopItem item)
        {
            if (!CanBuy(item)) return false;
            Coins -= PriceOf(item);
            owned[(int)item] = true;
            Changed?.Invoke();
            return true;
        }

        public event Action Changed;

        // The host's 5 s undo (co-op buy announcement): gives the price back. False if the item isn't owned.
        public bool Refund(ShopItem item)
        {
            if (!Owns(item)) return false;
            Coins = Math.Min(Coins + PriceOf(item), 99999);
            owned[(int)item] = false;
            Changed?.Invoke();
            return true;
        }

        // Call at the end of a night with Economy.Overflow(teamCoins, quota). Negative amounts are ignored.
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins = (int)Math.Min((long)Coins + amount, 99999);
            Changed?.Invoke();
        }

        // Effects: see WalletEffects (extension methods on IWallet).

        // "v1|120|0101": version, coins, one 0/1 per catalog item.
        public string Serialize()
        {
            var sb = new StringBuilder("v1|");
            sb.Append(Coins).Append('|');
            foreach (bool o in owned) sb.Append(o ? '1' : '0');
            return sb.ToString();
        }

        // Never throws: any bad, empty or unknown string gives a fresh empty shop. Extra or missing flags are tolerated.
        public static ShopState Deserialize(string text)
        {
            var s = new ShopState();
            if (string.IsNullOrEmpty(text)) return s;
            string[] parts = text.Split('|');
            if (parts.Length != 3 || parts[0] != "v1") return s;
            if (!int.TryParse(parts[1], out int coins) || coins < 0) return s;
            s.Coins = Math.Min(coins, 99999);
            for (int i = 0; i < s.owned.Length && i < parts[2].Length; i++)
                s.owned[i] = parts[2][i] == '1';
            return s;
        }

        // Call once from a test or a debug button: throws if the shop rules ever break.
        public static void SelfCheck()
        {
            Check(Catalog.Length == 6 && PriceOf(ShopItem.Handcart) == 90 && PriceOf(ShopItem.Clamp) == 60 && PriceOf(ShopItem.BigRoll) == 50 && PriceOf(ShopItem.HotGlue) == 80, "catalog");
            var s = new ShopState();
            Check(s.Coins == 0 && !s.Owns(ShopItem.BigRoll), "starts empty");
            Check(!s.Buy(ShopItem.BigRoll), "can't buy with no coins");
            s.AddCoins(-30); Check(s.Coins == 0, "negative coins ignored");
            var r = new ShopState(); r.AddCoins(60);
            Check(r.Buy(ShopItem.BigRoll) && r.Refund(ShopItem.BigRoll) && r.Coins == 60 && !r.Owns(ShopItem.BigRoll) && !r.Refund(ShopItem.BigRoll), "refund undoes a buy once");
            s.AddCoins(130);
            Check(s.CanBuy(ShopItem.BigRoll) && s.Buy(ShopItem.BigRoll) && s.Coins == 80, "buy Big Roll");
            Check(!s.Buy(ShopItem.BigRoll) && s.Coins == 80, "can't buy the same item twice");
            Check(s.Buy(ShopItem.HotGlue) && s.Coins == 0, "buy Hot Glue with exact coins");
            Check(s.SheetScale() == 1.25f && s.HotGlueFixesPerNight() == 3 && s.MaxTapeLength() == 0.6f && !s.ShowWeakSpots(), "effects");
            s.AddCoins(70); s.Buy(ShopItem.StressScanner); s.AddCoins(50); s.Buy(ShopItem.TapeGun);
            Check(s.ShowWeakSpots() && s.TapeStripCap() == 20 && s.MaxTapeLength() == 0.9f, "all effects on");

            string text = s.Serialize();
            var back = Deserialize(text);
            Check(text == "v1|0|111100" && back.Coins == 0 && back.Owns(ShopItem.TapeGun) && back.Owns(ShopItem.BigRoll), "round trip " + text);
            var mid = new ShopState(); mid.AddCoins(75); mid.Buy(ShopItem.TapeGun);
            var mid2 = Deserialize(mid.Serialize());
            Check(mid2.Coins == 25 && mid2.Owns(ShopItem.TapeGun) && !mid2.Owns(ShopItem.HotGlue), "partial round trip");
            foreach (string bad in new[] { null, "", "garbage", "v2|1|0000", "v1|-5|0000", "v1|x|0000", "v1|5", "v1|5|0|0" })
            {
                var f = Deserialize(bad);
                Check(f.Coins == 0 && !f.Owns(ShopItem.BigRoll), "bad string gives an empty shop: " + bad);
            }
            Check(Deserialize("v1|0|1111").Owns(ShopItem.StressScanner) && !Deserialize("v1|0|1111").Owns(ShopItem.Clamp), "old 4-flag saves load");
            var tools = new ShopState(); tools.AddCoins(150); tools.Buy(ShopItem.Handcart); tools.Buy(ShopItem.Clamp);
            Check(tools.Coins == 0 && tools.HasHandcart() && tools.ClampsPerRound() == 2 && Deserialize(tools.Serialize()).Owns(ShopItem.Clamp), "solo tools");
            Check(Deserialize("v1|10|1").Owns(ShopItem.BigRoll) && !Deserialize("v1|10|1").Owns(ShopItem.TapeGun), "short flags tolerated");
        }

        static void Check(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Shop self-check failed: " + what);
        }
    }
}
