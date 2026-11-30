using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ElfWorkshop
{
    // The team wallet is the host's (vault/Tech/Net-Coop-M1.md): the host's own ShopState is the truth and is the
    // only one saved; clients plug a WalletMirror into NightFlow and send buy requests. The host sends the
    // whole wallet (ShopState text, a few bytes) on every change and to every elf that connects.
    public class WalletSync : MonoBehaviour
    {
        const string WalletMsg = "wallet", BuyMsg = "buy", NewsMsg = "buynews";
        public const float UndoSeconds = 5f;

        // For the TV / hub toast (Particle-UI), raised on every PC, host included:
        public static event System.Action<ShopItem, int, int> Bought; // item, buyer's lobby seat (0-3, -1 unknown), team coins left after it
        public static event System.Action<ShopItem> Undone;      // the host took a purchase back within UndoSeconds

        static WalletSync instance;
        readonly bool[] knownOwned = new bool[ShopState.Catalog.Length];   // host: last owned flags, to spot buys and undos
        readonly float[] boughtAt = new float[ShopState.Catalog.Length];
        int nextBuyerSeat = -1;                                            // host: set while applying a client's buy

        CustomMessagingManager registered;
        NightFlow flow;
        WalletMirror mirror;   // set while we're a client
        IWallet watched;       // the host's wallet we listen to

        void Awake() => instance = this;

        // Host only, for the undo button: true while the purchase is younger than UndoSeconds.
        public static bool CanUndo(ShopItem item)
        {
            var nm = NetworkManager.Singleton;
            return instance && instance.watched != null && nm && nm.IsServer && instance.watched.Owns(item)
                && Time.unscaledTime - instance.boughtAt[(int)item] <= UndoSeconds;
        }

        public static void Undo(ShopItem item)
        {
            if (!CanUndo(item) || !(instance.watched is ShopState s) || !s.Refund(item)) return;
            SaveGame.Current.shop = s.Serialize(); SaveGame.Save();
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!flow) flow = FindAnyObjectByType<NightFlow>();
            if (!flow || !nm || !nm.IsListening || nm.CustomMessagingManager == null) { Stop(); return; }
            if (registered != nm.CustomMessagingManager)
            {
                registered = nm.CustomMessagingManager;
                registered.RegisterNamedMessageHandler(WalletMsg, OnWallet);
                registered.RegisterNamedMessageHandler(BuyMsg, OnBuy);
                registered.RegisterNamedMessageHandler(NewsMsg, OnNews);
                if (nm.IsServer) nm.OnClientConnectedCallback += SendWalletTo; // late joiners get the wallet once
            }
            if (nm.IsServer)
            {
                if (watched != flow.Wallet) // NightFlow can swap its wallet (e.g. reload from the save): follow it
                {
                    if (watched != null) watched.Changed -= OnHostWalletChanged;
                    watched = flow.Wallet;
                    for (int i = 0; i < knownOwned.Length; i++) knownOwned[i] = watched.Owns((ShopItem)i);
                    watched.Changed += OnHostWalletChanged;
                }
            }
            else if (nm.IsConnectedClient && mirror == null)
            {
                mirror = new WalletMirror(RequestBuy);
                flow.Wallet = mirror;
            }
        }

        void Stop()
        {
            if (mirror != null && flow) flow.Wallet = null; // back to this PC's own saved wallet
            mirror = null;
            if (watched != null) watched.Changed -= OnHostWalletChanged;
            watched = null;
            if (registered != null && NetworkManager.Singleton) NetworkManager.Singleton.OnClientConnectedCallback -= SendWalletTo;
            registered = null;
        }

        // Host: every wallet change goes to everyone; a newly owned item is a purchase, a lost one an undo.
        void OnHostWalletChanged()
        {
            SendWalletToAll();
            for (int i = 0; i < knownOwned.Length; i++)
            {
                bool owns = watched.Owns((ShopItem)i);
                if (owns == knownOwned[i]) continue;
                knownOwned[i] = owns;
                int seat = owns ? (nextBuyerSeat >= 0 ? nextBuyerSeat : SeatOf(NetworkManager.Singleton.LocalClientId)) : -1;
                if (owns) boughtAt[i] = Time.unscaledTime;
                SendNews((ShopItem)i, owns, seat, watched.Coins);
                Announce((ShopItem)i, owns, seat, watched.Coins);
            }
        }

        static void Announce(ShopItem item, bool bought, int seat, int coinsLeft)
        {
            if (bought) Bought?.Invoke(item, seat, coinsLeft); else Undone?.Invoke(item);
        }

        void SendNews(ShopItem item, bool bought, int seat, int coinsLeft)
        {
            var nm = NetworkManager.Singleton;
            using var w = new FastBufferWriter(8, Allocator.Temp);
            w.WriteValueSafe((byte)item);
            w.WriteValueSafe(bought);
            w.WriteValueSafe((sbyte)seat);
            w.WriteValueSafe(coinsLeft);
            foreach (var c in nm.ConnectedClientsIds)
                if (c != nm.LocalClientId) nm.CustomMessagingManager.SendNamedMessage(NewsMsg, c, w, NetworkDelivery.ReliableSequenced);
        }

        void OnNews(ulong sender, FastBufferReader r)
        {
            if (sender != NetworkManager.ServerClientId) return;
            r.ReadValueSafe(out byte b);
            r.ReadValueSafe(out bool bought);
            r.ReadValueSafe(out sbyte seat);
            r.ReadValueSafe(out int coinsLeft);
            if (b < ShopState.Catalog.Length) Announce((ShopItem)b, bought, seat, coinsLeft);
        }

        int SeatOf(ulong client) { var e = GetComponent<ElfSync>(); return e ? e.SeatOf(client) : -1; }

        void SendWalletToAll()
        {
            var nm = NetworkManager.Singleton;
            foreach (var c in nm.ConnectedClientsIds) if (c != nm.LocalClientId) SendWalletTo(c);
        }

        void SendWalletTo(ulong client)
        {
            var nm = NetworkManager.Singleton;
            if (client == nm.LocalClientId || flow == null) return;
            using var w = new FastBufferWriter(64, Allocator.Temp);
            w.WriteValueSafe(flow.Wallet.Serialize());
            nm.CustomMessagingManager.SendNamedMessage(WalletMsg, client, w, NetworkDelivery.ReliableSequenced);
        }

        void OnWallet(ulong sender, FastBufferReader r)
        {
            if (sender != NetworkManager.ServerClientId || mirror == null) return; // only the host speaks for the wallet
            r.ReadValueSafe(out string text);
            mirror.Apply(text);
        }

        void RequestBuy(ShopItem item)
        {
            var nm = NetworkManager.Singleton;
            using var w = new FastBufferWriter(4, Allocator.Temp);
            w.WriteValueSafe((byte)item);
            nm.CustomMessagingManager.SendNamedMessage(BuyMsg, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced);
        }

        // Host: anyone may spend the team's coins; the host's own rules (price, already owned) decide.
        void OnBuy(ulong sender, FastBufferReader r)
        {
            if (!NetworkManager.Singleton.IsServer || flow == null) return;
            r.ReadValueSafe(out byte b);
            if (b >= ShopState.Catalog.Length) return; // not an item we know
            nextBuyerSeat = SeatOf(sender); // read by OnHostWalletChanged during Buy
            bool ok = flow.Wallet.Buy((ShopItem)b);
            nextBuyerSeat = -1;
            if (!ok) { SendWalletTo(sender); return; } // refused: resend so their mirror is right
            if (flow.Wallet is ShopState) { SaveGame.Current.shop = flow.Wallet.Serialize(); SaveGame.Save(); } // same as NightFlow.SaveShop
        }
    }
}
