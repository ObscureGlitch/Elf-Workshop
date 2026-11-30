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
        const string WalletMsg = "wallet", BuyMsg = "buy";

        CustomMessagingManager registered;
        NightFlow flow;
        WalletMirror mirror;   // set while we're a client
        IWallet watched;       // the host's wallet we listen to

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
                if (nm.IsServer) nm.OnClientConnectedCallback += SendWalletTo; // late joiners get the wallet once
            }
            if (nm.IsServer)
            {
                if (watched != flow.Wallet) // NightFlow can swap its wallet (e.g. reload from the save): follow it
                {
                    if (watched != null) watched.Changed -= SendWalletToAll;
                    watched = flow.Wallet;
                    watched.Changed += SendWalletToAll;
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
            if (watched != null) watched.Changed -= SendWalletToAll;
            watched = null;
            if (registered != null && NetworkManager.Singleton) NetworkManager.Singleton.OnClientConnectedCallback -= SendWalletTo;
            registered = null;
        }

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
            if (!flow.Wallet.Buy((ShopItem)b)) { SendWalletTo(sender); return; } // refused: resend so their mirror is right
            if (flow.Wallet is ShopState) { SaveGame.Current.shop = flow.Wallet.Serialize(); SaveGame.Save(); } // same as NightFlow.SaveShop
        }
    }
}
