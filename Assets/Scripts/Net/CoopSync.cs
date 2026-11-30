using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ElfWorkshop
{
    // The three two-person jobs (vault/Design/Spec-Coop-M1.md, vault/Tech/Net-Coop-M1.md). Every job object lives on
    // its OWNER's PC (your own Big Order gift, your own flaps, your own jam's consoles), so the owner's PC decides:
    // it sees a teammate's elf standing at the thing with E held (ElfSync's pose stream), and it streams a light
    // proxy (gift box, flap marker, console) so the helper can see on their own PC where to go.
    // shortcut: the owner decides, not the host; fine for trusted friends, move to the host if cheating ever matters.
    public class CoopSync : MonoBehaviour
    {
        const string Msg = "coopproxy";
        const float ProxyInterval = 0.1f, ProxyLife = 1f;
        const float ReachConsole = 1.5f, ReachFlap = 2f, ReachHandle = 1.8f, LetGo = 2.5f, HoldWindow = 0.5f;
        const float CarrySpeed = 3.5f * 0.7f; // 70% of walking speed (Spec-Coop-M1 rule 2)
        const int CarryBonus = 10, FixBonus = 10, FlapBonus = 5, FlapBonusCap = 15;
        enum ProxyKind : byte { Gift, Flap, Console }

        NightFlow flow; EventDirector events; WrapStation wrap; ElfController me; ElfSync elves;
        CustomMessagingManager registered;
        float nextProxy;
        readonly Dictionary<RemoteElf, bool> lastUse = new Dictionary<RemoteElf, bool>();

        // Job 1: Big Order carry (this PC's gift)
        Transform gift; RemoteElf helper; int myHandle = -1, helperHandle = -1; bool lifted; float liftY;
        // Job 2: springy flaps (this PC's gift): server times a teammate held each flap, and who
        readonly List<double>[] flapHolds = { new List<double>(), new List<double>(), new List<double>(), new List<double>() };
        readonly int[] flapHolder = { -1, -1, -1, -1 };
        int flapBonusPaid;
        // Job 3: this PC's twin consoles
        readonly bool[] consoleRemote = new bool[2];
        int consoleHelper = -1;
        // proxies other PCs stream to us
        readonly Dictionary<(int seat, byte kind, byte idx), (Transform t, Vector3 pos, Quaternion rot, float until)> proxies
            = new Dictionary<(int, byte, byte), (Transform, Vector3, Quaternion, float)>();

        void Awake() => elves = GetComponent<ElfSync>();

        void Bind()
        {
            flow = FindAnyObjectByType<NightFlow>();
            if (!flow) return;
            events = FindAnyObjectByType<EventDirector>();
            wrap = FindAnyObjectByType<WrapStation>();
            me = FindAnyObjectByType<ElfController>();
            flow.GiftReady += t => { if (flow.IsBigOrder) gift = t; };
            flow.HandleHeld += (h, held) => myHandle = held ? h : (myHandle == h ? -1 : myHandle);
            flow.SendPressed += OnSendPressed;
            flow.StageChanged += (elf, stage) => { if (stage == NightFlow.Stage.Hunt) flapBonusPaid = 0; }; // a new round
            if (events) events.JamFixedByTwo += OnJamFixedByTwo;
            if (wrap) wrap.FlapPinned += OnFlapPinned;
        }

        static double ServerNow() => NetworkManager.Singleton.ServerTime.Time;
        int MySeat => elves ? elves.SeatOf(NetworkManager.Singleton.LocalClientId) : 0;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
        bool Pressed(RemoteElf r) => r.UseHeld && !(lastUse.TryGetValue(r, out var was) && was); // rising edge of E

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!flow) Bind();
            bool live = flow && nm && nm.IsListening && (nm.IsServer || nm.IsConnectedClient) && nm.CustomMessagingManager != null;
            if (!live) { Stop(); return; }
            if (registered != nm.CustomMessagingManager)
            {
                registered = nm.CustomMessagingManager;
                registered.RegisterNamedMessageHandler(Msg, OnProxy);
            }
            if (wrap) { wrap.Clock = ServerNow; wrap.IsFlapHeld = FlapHeld; }

            if (events) Consoles();
            if (wrap) Flaps();
            Carry();
            lastUse.Clear();
            foreach (var r in elves.Remotes) if (r) lastUse[r] = r.UseHeld;

            if (Time.unscaledTime >= nextProxy) { nextProxy = Time.unscaledTime + ProxyInterval; SendProxies(nm); }
            ShowProxies();
        }

        void Stop()
        {
            if (wrap) { wrap.Clock = null; wrap.IsFlapHeld = null; }
            for (int i = 0; i < 2; i++) if (consoleRemote[i]) { consoleRemote[i] = false; if (events) events.SetRemoteConsoleHeld(i, false); }
            if (lifted) Drop();
            helper = null; helperHandle = -1;
            foreach (var p in proxies.Values) if (p.t) Destroy(p.t.gameObject);
            proxies.Clear();
            registered = null;
        }

        // ---- Job 3: a teammate at one of my consoles with E held counts as that side held -------------------------

        void Consoles()
        {
            bool jam = events.Active == EventDirector.Kind.BeltJam;
            for (int side = 0; side < 2; side++)
            {
                var c = jam ? events.Console(side) : null;
                bool held = false;
                if (c) foreach (var r in elves.Remotes)
                        if (r && r.UseHeld && Flat(r.Feet, c.position) < ReachConsole) { held = true; consoleHelper = r.Seat; }
                if (held != consoleRemote[side]) { consoleRemote[side] = held; events.SetRemoteConsoleHeld(side, held); }
            }
        }

        void OnJamFixedByTwo()
        {
            if (consoleHelper < 0) return;
            flow.AddTeamworkBonus(MySeat, FixBonus);
            flow.AddTeamworkBonus(consoleHelper, FixBonus);
            consoleHelper = -1;
        }

        // ---- Job 2: a teammate within reach of my springy flap with E held is holding it down ----------------------

        void Flaps()
        {
            double now = ServerNow();
            foreach (var f in wrap.Flaps)
            {
                if (!f || f.Id < 0 || f.Id >= flapHolds.Length) continue;
                var holds = flapHolds[f.Id];
                holds.RemoveAll(t => now - t > 3.0);
                if (!f.Springy || f.Pinned) continue;
                foreach (var r in elves.Remotes)
                    if (r && r.UseHeld && Flat(r.Feet, f.Centre) < ReachFlap) { holds.Add(now); flapHolder[f.Id] = r.Seat; break; }
            }
        }

        // WrapStation asks this 0.5 s after a cut: was a teammate holding the flap at any moment within ±0.5 s of it?
        bool FlapHeld(int id, double cutTime) =>
            id >= 0 && id < flapHolds.Length && flapHolds[id].Exists(t => Math.Abs(t - cutTime) <= HoldWindow);

        void OnFlapPinned(int id)
        {
            if (id < 0 || id >= flapHolds.Length || flapHolder[id] < 0) return;
            if (!flapHolds[id].Exists(t => ServerNow() - t <= HoldWindow * 3)) return; // pinned by the Clamp, not a teammate
            int coins = Mathf.Min(FlapBonus, FlapBonusCap - flapBonusPaid);
            if (coins <= 0) return;
            flapBonusPaid += coins;
            flow.AddTeamworkBonus(flapHolder[id], coins);
        }

        // ---- Job 1: my Big Order lifts once my handle and a teammate's are both held ------------------------------

        void Carry()
        {
            if (!gift || !flow.IsBigOrder) { if (lifted) Drop(); gift = null; helper = null; helperHandle = -1; return; }
            if (lifted && helper && Pressed(helper) && flow.GiftOverBelt) { OnSendPressed(); return; } // the helper's E at the belt sends too
            foreach (var r in elves.Remotes)
            {
                if (!r || !Pressed(r) || Flat(r.Feet, gift.position) > ReachHandle) continue;
                if (helper == r) { helper = null; helperHandle = -1; }         // E again: let go
                else if (!helper)
                {
                    int side = gift.InverseTransformPoint(r.Feet).x < 0f ? 0 : 1;
                    helper = r; helperHandle = side == myHandle ? 1 - side : side;
                }
            }
            if (helper && Flat(helper.Feet, gift.position) > LetGo) { helper = null; helperHandle = -1; } // walked off
            if (!helper) helperHandle = -1;

            bool both = myHandle >= 0 && helperHandle >= 0 && me && Flat(me.transform.position, gift.position) <= LetGo;
            if (both && !lifted) { flow.FreezeGiftForNetwork(); lifted = true; liftY = gift.position.y + 0.3f; }
            else if (!both && lifted) Drop();
            if (!lifted) return;
            var mid = (me.transform.position + helper.Feet) * 0.5f;
            var target = new Vector3(mid.x, liftY, mid.z);
            flow.ApplyGiftPose(Vector3.MoveTowards(gift.position, target, CarrySpeed * Time.deltaTime), gift.rotation);
        }

        // A carrier let go or walked off: the gift sets down gently on whatever is below it (the toy stays kinematic,
        // as NightFlow keeps it; letting physics drop it sends it through the floor) and is a local gift again.
        void Drop()
        {
            lifted = false;
            if (gift && flow)
            {
                var b = new Bounds(gift.position, Vector3.zero);
                foreach (var r in gift.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                float ground = float.MinValue; // the highest surface under the gift that isn't the gift itself
                foreach (var hit in Physics.RaycastAll(b.center, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(gift) && hit.point.y <= b.min.y + 0.05f) ground = Mathf.Max(ground, hit.point.y);
                if (ground > float.MinValue) flow.ApplyGiftPose(gift.position + Vector3.up * (ground - b.min.y), gift.rotation);
            }
            if (flow) flow.UnfreezeGift();
        }

        // E over the belt by either carrier while we carry it together: send (Idea: one press is enough).
        void OnSendPressed()
        {
            if (!lifted || !helper) return;
            int mate = helper.Seat;
            flow.SendGiftNow();
            lifted = false; gift = null; helper = null; helperHandle = -1; // NightFlow rides it out the hatch from here
            flow.AddTeamworkBonus(MySeat, CarryBonus);
            flow.AddTeamworkBonus(mate, CarryBonus);
        }

        // ---- proxies: what my teammates need to see of my jobs on their PC --------------------------------------

        readonly List<(ProxyKind kind, byte idx, Vector3 pos, Quaternion rot, Vector3 size)> outgoing = new List<(ProxyKind, byte, Vector3, Quaternion, Vector3)>();

        void SendProxies(NetworkManager nm)
        {
            outgoing.Clear();
            if (gift && flow.IsBigOrder)
            {
                var b = new Bounds(gift.position, Vector3.one * 0.3f);
                foreach (var r in gift.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                outgoing.Add((ProxyKind.Gift, 0, b.center, Quaternion.identity, b.size));
            }
            if (wrap)
                foreach (var f in wrap.Flaps)
                    if (f && f.Springy && !f.Pinned && f.Folded) outgoing.Add((ProxyKind.Flap, (byte)f.Id, f.Centre, Quaternion.identity, Vector3.one * 0.12f));
            if (events && events.Active == EventDirector.Kind.BeltJam)
                for (int i = 0; i < 2; i++)
                {
                    var c = events.Console(i);
                    if (c) outgoing.Add((ProxyKind.Console, (byte)i, c.position, c.rotation, c.lossyScale));
                }
            if (outgoing.Count == 0) return; // proxies on the other PCs expire by themselves
            Send(nm, (byte)MySeat, nm.LocalClientId);
        }

        void Send(NetworkManager nm, byte seat, ulong except)
        {
            using var w = new FastBufferWriter(8 + outgoing.Count * 42, Allocator.Temp);
            w.WriteValueSafe(seat);
            w.WriteValueSafe((byte)outgoing.Count);
            foreach (var p in outgoing)
            {
                w.WriteValueSafe((byte)p.kind); w.WriteValueSafe(p.idx);
                w.WriteValueSafe(p.pos); w.WriteValueSafe(p.rot); w.WriteValueSafe(p.size);
            }
            if (!nm.IsServer) { nm.CustomMessagingManager.SendNamedMessage(Msg, NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced); return; }
            foreach (var c in nm.ConnectedClientsIds)
                if (c != except && c != nm.LocalClientId) nm.CustomMessagingManager.SendNamedMessage(Msg, c, w, NetworkDelivery.UnreliableSequenced);
        }

        void OnProxy(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            r.ReadValueSafe(out byte seat);
            r.ReadValueSafe(out byte count);
            outgoing.Clear();
            for (int i = 0; i < count && i < 16; i++)
            {
                r.ReadValueSafe(out byte kind); r.ReadValueSafe(out byte idx);
                r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out Quaternion rot); r.ReadValueSafe(out Vector3 size);
                if (kind <= (byte)ProxyKind.Console) outgoing.Add(((ProxyKind)kind, idx, pos, rot, size));
            }
            if (nm.IsServer)
            {
                seat = (byte)Mathf.Max(0, elves.SeatOf(sender)); // trust the connection, not the payload
                Send(nm, seat, sender);
            }
            if (seat == MySeat) return;
            foreach (var p in outgoing) Place(seat, p.kind, p.idx, p.pos, p.rot, p.size);
            outgoing.Clear();
        }

        void Place(int seat, ProxyKind kind, byte idx, Vector3 pos, Quaternion rot, Vector3 size)
        {
            var key = (seat, (byte)kind, idx);
            if (!proxies.TryGetValue(key, out var p) || !p.t)
            {
                var go = GameObject.CreatePrimitive(kind == ProxyKind.Flap ? PrimitiveType.Sphere : PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>()); // a picture of the teammate's object, nothing to bump into
                go.name = $"CoopProxy_{kind}_{seat}_{idx}";
                go.GetComponent<Renderer>().material.color = kind == ProxyKind.Gift ? Palette.Props : Palette.Accent;
                go.transform.SetPositionAndRotation(pos, rot);
                p.t = go.transform;
            }
            p.t.localScale = size;
            proxies[key] = (p.t, pos, rot, Time.unscaledTime + ProxyLife);
        }

        readonly List<(int, byte, byte)> expired = new List<(int, byte, byte)>();

        void ShowProxies()
        {
            expired.Clear();
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime); // same smoothing as RemoteElf
            foreach (var kv in proxies)
            {
                var p = kv.Value;
                if (!p.t || Time.unscaledTime > p.until) { expired.Add(kv.Key); continue; }
                p.t.SetPositionAndRotation(Vector3.Lerp(p.t.position, p.pos, k), Quaternion.Slerp(p.t.rotation, p.rot, k));
            }
            foreach (var key in expired) { if (proxies[key].t) Destroy(proxies[key].t.gameObject); proxies.Remove(key); }
        }
    }
}
