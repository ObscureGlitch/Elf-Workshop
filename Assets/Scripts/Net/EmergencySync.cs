using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ElfWorkshop
{
    // Shared emergencies: when any device starts or fixes the round's belt jam / pile-up, it tells the host,
    // the host applies it and forwards it to everyone else. A fix by one elf clears it for all.
    // shortcut: the host relays, it doesn't arbitrate; fine for trusted friends, add host checks if cheating matters.
    public class EmergencySync : MonoBehaviour
    {
        const string Msg = "emergency";

        CustomMessagingManager registered;
        EventDirector director;

        void OnEnable() => EventDirector.Changed += Local;
        void OnDisable() => EventDirector.Changed -= Local;

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!nm || !nm.IsListening || nm.CustomMessagingManager == null) { registered = null; return; }
            if (registered == nm.CustomMessagingManager) return;
            registered = nm.CustomMessagingManager;
            registered.RegisterNamedMessageHandler(Msg, Receive);
        }

        bool applying; // a remote change re-fires Changed locally; don't bounce it back

        void Local(int round, EventDirector.Kind kind)
        {
            if (applying) return;
            var nm = NetworkManager.Singleton;
            if (nm && registered != null && (nm.IsServer || nm.IsConnectedClient)) Send(nm, round, kind, nm.LocalClientId);
        }

        void Send(NetworkManager nm, int round, EventDirector.Kind kind, ulong except)
        {
            using var w = new FastBufferWriter(8, Allocator.Temp);
            w.WriteValueSafe(round);
            w.WriteValueSafe((byte)kind);
            if (!nm.IsServer) { nm.CustomMessagingManager.SendNamedMessage(Msg, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableSequenced); return; }
            foreach (var c in nm.ConnectedClientsIds)
                if (c != except && c != nm.LocalClientId) nm.CustomMessagingManager.SendNamedMessage(Msg, c, w, NetworkDelivery.ReliableSequenced);
        }

        void Receive(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            r.ReadValueSafe(out int round);
            r.ReadValueSafe(out byte k);
            var kind = (EventDirector.Kind)k;
            if (kind > EventDirector.Kind.PileUp) return; // not a kind we know
            if (nm.IsServer) Send(nm, round, kind, sender);
            if (!director) director = FindAnyObjectByType<EventDirector>();
            if (!director) return;
            applying = true;
            try { director.ApplyRemote(round, kind); }
            finally { applying = false; }
        }
    }
}
