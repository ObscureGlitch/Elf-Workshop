using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine.InputSystem;
using UnityEngine;

namespace ElfWorkshop
{
    // Owner-authoritative elf poses: every device sends its own elf's feet position, yaw and fixing/carrying flags ~15 times a second;
    // the host forwards each one to the other players, who draw it as a RemoteElf. Your own elf is never
    // spawned, so it can't get in your first-person camera.
    public class ElfSync : MonoBehaviour
    {
        const string Msg = "elf";
        const float SendInterval = 1f / 15f;
        const float DropAfter = 4f; // seconds of silence before a remote elf is removed (left or disconnected)

        readonly Dictionary<ulong, RemoteElf> remotes = new Dictionary<ulong, RemoteElf>();
        readonly List<ulong> stale = new List<ulong>();
        CustomMessagingManager registered;
        ElfController local;
        CharacterController localBody;
        ElfAvatars avatars;
        EventDirector director;
        float nextSend, emoteUntil;
        byte emote; // 1-4 while showing, 0 none

        void Awake() => avatars = Resources.Load<ElfAvatars>("ElfAvatars");

        void Update()
        {
            var nm = NetworkManager.Singleton;
            bool live = nm && nm.IsListening && nm.CustomMessagingManager != null;
            if (!live) { registered = null; Clear(); return; }
            if (registered != nm.CustomMessagingManager)
            {
                registered = nm.CustomMessagingManager;
                registered.RegisterNamedMessageHandler(Msg, Receive);
            }

            ReadEmote();
            if (Time.unscaledTime >= nextSend && (nm.IsServer || nm.IsConnectedClient))
            {
                nextSend = Time.unscaledTime + SendInterval;
                SendLocal(nm);
            }

            stale.Clear();
            foreach (var kv in remotes) if (!kv.Value || Time.unscaledTime - kv.Value.LastHeard > DropAfter) stale.Add(kv.Key);
            foreach (var id in stale) { if (remotes[id]) Destroy(remotes[id].gameObject); remotes.Remove(id); }
        }

        void SendLocal(NetworkManager nm)
        {
            if (!local) { local = FindAnyObjectByType<ElfController>(); localBody = local ? local.GetComponent<CharacterController>() : null; }
            if (!local) return;
            var feet = localBody ? new Vector3(local.transform.position.x, localBody.bounds.min.y, local.transform.position.z) : local.transform.position;
            if (!director) director = FindAnyObjectByType<EventDirector>();
            byte flags = (byte)((director && (director.PanelOpen || director.FixProgress > 0f) ? RemoteElf.Fixing : 0) | (local.Carrying ? RemoteElf.Carrying : 0));
            Send(nm, nm.LocalClientId, feet, local.transform.eulerAngles.y, flags, Time.unscaledTime < emoteUntil ? emote : (byte)0, nm.LocalClientId);
        }

        // Server: to everyone except the sender. Client: to the server, which forwards it.
        void Send(NetworkManager nm, ulong id, Vector3 pos, float yaw, byte flags, byte emote, ulong except)
        {
            using var w = new FastBufferWriter(32, Allocator.Temp);
            w.WriteValueSafe(id);
            w.WriteValueSafe(pos);
            w.WriteValueSafe(yaw);
            w.WriteValueSafe(flags);
            w.WriteValueSafe(emote);
            if (!nm.IsServer) { nm.CustomMessagingManager.SendNamedMessage(Msg, NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced); return; }
            foreach (var c in nm.ConnectedClientsIds)
                if (c != except && c != nm.LocalClientId) nm.CustomMessagingManager.SendNamedMessage(Msg, c, w, NetworkDelivery.UnreliableSequenced);
        }

        void Receive(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            r.ReadValueSafe(out ulong id);
            r.ReadValueSafe(out Vector3 pos);
            r.ReadValueSafe(out float yaw);
            r.ReadValueSafe(out byte flags);
            r.ReadValueSafe(out byte emote);
            if (nm.IsServer) { id = sender; Send(nm, id, pos, yaw, flags, emote, sender); } // trust the connection, not the payload
            if (id == nm.LocalClientId) return;
            if (remotes.TryGetValue(id, out var elf) && elf) { elf.SetPose(pos, yaw, flags, emote); return; }
            int player = (int)(id % 4);
            var prefab = avatars && avatars.elves != null && avatars.elves.Length > player ? avatars.elves[player] : null;
            remotes[id] = RemoteElf.Spawn(prefab, player, pos, yaw);
            remotes[id].SetPose(pos, yaw, flags, emote);
        }

        // Keys 1-4 (online only; offline they pick the player count): an arm gesture on your elf for the others (wave, point, thumbs-up, facepalm).
        // Rides in the pose message as a short-lived byte, so it needs no message of its own.
        void ReadEmote()
        {
            var kb = Keyboard.current;
            if (kb == null || !local || !local.CanMove) return; // only while playing: title, finale and shop use 1-4 too
            byte k = kb.digit1Key.wasPressedThisFrame ? (byte)1 : kb.digit2Key.wasPressedThisFrame ? (byte)2
                   : kb.digit3Key.wasPressedThisFrame ? (byte)3 : kb.digit4Key.wasPressedThisFrame ? (byte)4 : (byte)0;
            if (k == 0) return;
            emote = k;
            emoteUntil = Time.unscaledTime + ElfGesture.Duration;
        }

        void Clear()
        {
            if (remotes.Count == 0) return;
            foreach (var e in remotes.Values) if (e) Destroy(e.gameObject);
            remotes.Clear();
        }
    }
}
