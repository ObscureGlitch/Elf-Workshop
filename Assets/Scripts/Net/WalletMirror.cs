using System;

namespace ElfWorkshop
{
    // A client's read-only copy of the host's team wallet (vault/Tech/Net-Coop-M1.md). NightFlow uses it through
    // IWallet like the local shop; buying only asks the host, and coins only change when the host says so.
    public sealed class WalletMirror : IWallet
    {
        ShopState state = new ShopState();
        readonly Action<ShopItem> requestBuy;

        public WalletMirror(Action<ShopItem> requestBuy) => this.requestBuy = requestBuy;

        public int Coins => state.Coins;
        public bool Owns(ShopItem item) => state.Owns(item);
        public bool CanBuy(ShopItem item) => state.CanBuy(item);
        public event Action Changed;

        // False now; the purchase lands when the host's Wallet message arrives (Changed fires then).
        public bool Buy(ShopItem item)
        {
            if (CanBuy(item)) requestBuy(item);
            return false;
        }

        public void AddCoins(int amount) { } // the host adds the team's overflow; a client adding its own copy would double count
        public string Serialize() => state.Serialize();

        // The host's wallet, as ShopState.Serialize text. Deserialize never throws, so a bad message gives an empty wallet.
        public void Apply(string serialized)
        {
            state = ShopState.Deserialize(serialized);
            Changed?.Invoke();
        }

        // Call from a test or batchmode (-executeMethod ElfWorkshop.WalletMirror.SelfCheck): throws if the mirror rules break.
        public static void SelfCheck()
        {
            ShopItem? asked = null;
            int changes = 0;
            var m = new WalletMirror(i => asked = i);
            m.Changed += () => changes++;
            m.AddCoins(500);
            Check(m.Coins == 0, "a client never adds coins itself");
            var host = new ShopState(); host.AddCoins(500);
            m.Apply(host.Serialize());
            Check(m.Coins == 500 && changes == 1, "applies the host's wallet");
            Check(!m.Buy(ShopItem.BigRoll) && asked == ShopItem.BigRoll && m.Coins == 500, "buying only asks the host");
            asked = null; m.Apply("v1|0|0000");
            Check(!m.Buy(ShopItem.BigRoll) && asked == null, "no request it can't afford");
            m.Apply("garbage");
            Check(m.Coins == 0, "bad text gives an empty wallet, no throw");
            UnityEngine.Debug.Log("WalletMirror.SelfCheck passed");
        }

        static void Check(bool ok, string what) { if (!ok) throw new Exception("WalletMirror self-check failed: " + what); }
    }
}
