using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Among Us-style emergencies (vault/Design/Emergencies.md): one per round from round 2, picked from the
    // night's shared seed so every device gets the same one. Online, Net/EmergencySync shares it: whoever fixes it fixes it for all.
    //   Belt Jam: the outgoing belt stops, so the gift can't be handed in, until you fix it at the station
    //             (E opens Game art's gears or rewire mini-game; holding E 3 s is the fallback).
    //   Pile-Up:  six spare gifts tumble onto the hand-in; hold E on each to bin it.
    // The wrap timer is the hard stop: an unfixed emergency at hand-in costs x0.85, so nobody gets trapped.
    public class EventDirector : MonoBehaviour
    {
        public enum Kind { None, BeltJam, PileUp }

        [SerializeField] ConveyorBelt outBelt;
        [SerializeField] Transform fixStation;         // walk here and press E to fix a belt jam
        [SerializeField] Transform pileDrop;           // spare gifts tumble out here, onto the hand-in
        [SerializeField] SirenLight siren;
        [SerializeField] GameObject[] spareGifts;      // Gift_Spare_* prefabs
        GearsPanel gears;
        RewirePanel rewire;
        [SerializeField] float jamHoldSeconds = 3f;    // fallback if no mini-game panel is wired
        [SerializeField] float boxHoldSeconds = 0.4f;
        [SerializeField] int pileBoxes = 6;
        [SerializeField] float reach = 3f;
        [SerializeField] Transform[] consoles;         // twin consoles, left/right of the fix panel (null = grey placeholders)
        [SerializeField] GameObject[] consolePrefabs;  // Game art: Coop/Console_L, _R (pivot 0.45 m up, like the placeholder); empty = grey cubes

        // ---- Two-switch fix (vault/Design/Spec-Coop-M1.md Job 3) -----------------------------------------------
        // Two elves holding E on the two consoles together for 2 s fix the jam (0.5 s grace for a re-grab).
        // This device reports its own elf's hold; Netcode reports the other elf's with SetRemoteConsoleHeld.
        public event System.Action<int, bool> ConsoleHeld;   // (side 0/1, held) by this device's elf
        public event System.Action JamFixedByTwo;
        const float TwinSeconds = 2f, TwinGrace = 0.5f;
        readonly bool[] localHeld = new bool[2], remoteHeld = new bool[2];
        readonly float[] lastHeld = { -99f, -99f };
        float twinTime;
        string basePrompt = "";
        public void SetRemoteConsoleHeld(int side, bool held) { if (side == 0 || side == 1) remoteHeld[side] = held; }
        public Transform Console(int side) => consoles != null && side >= 0 && side < consoles.Length ? consoles[side] : null; // netcode hook: where a visiting elf must stand

        public Kind Active { get; private set; }
        public bool Blocking => Active != Kind.None;
        public bool PanelOpen { get; private set; }      // a mini-game has the mouse
        public float FixProgress { get; private set; }   // 0..1 while holding E on the thing being fixed
        public string Prompt { get; private set; } = "";
        // Where the HUD pointer and the emergency beacon go: the fix panel for a jam, the nearest box for a pile-up.
        public Transform Target => Active == Kind.BeltJam ? fixStation : Active == Kind.PileUp ? (boxes.Count > 0 && boxes[0] ? boxes[0].transform : pileDrop) : null;  // what the HUD should tell the player

        // Netcode hook (Net/EmergencySync): fired when this device starts or fixes the round's emergency.
        public static event System.Action<int, Kind> Changed;
        int round;

        readonly List<GameObject> boxes = new List<GameObject>();
        Coroutine schedule;
        bool useGears;

        // Fix it in time or the round fails (user: "if none of them fix the emergency within a set time, they fail").
        public const float FixSeconds = 30f;
        public float TimeLeft { get; private set; }
        public bool Expired { get; private set; }

        void Update()
        {
            if (Active == Kind.None || Expired) return;
            TimeLeft -= Time.deltaTime; // keeps running while a fix mini-game is open
            if (TimeLeft <= 0f) { TimeLeft = 0f; Expired = true; ClosePanels(); SessionLog.Log("emergency_failed", Active.ToString()); }
        }

        void Awake()
        {
            var h = FindAnyObjectByType<HudRefs>(FindObjectsInactive.Include); // the mini-game panels live in the UI_HUD prefab
            if (h) { gears = h.gears; rewire = h.rewire; }
            if (gears) gears.Solved += Solved;
            if (rewire) rewire.Solved += Solved;
        }

        // Big map: each elf's own station has its own belt, fix panel and siren.
        public void Configure(ConveyorBelt belt, Transform station, SirenLight alarm, Transform pile)
        {
            if (belt) outBelt = belt;
            if (station) fixStation = station;
            if (alarm) siren = alarm;
            if (pile) pileDrop = pile;
        }

        // Called at the start of each round. Rounds 2-5 get one emergency (seeded, same on every device); NightFlow
        // starts it with Arm(): 8-14 s into the Wrap stage, or at 40 s if the elf is still hunting (Spec-Rounds-M1 4).
        public void BeginRound(int round, int seed)
        {
            EndRound();
            this.round = round; // netcode hook
            if (round < 2) return;
            pendingKind = (((seed & 1) + round) & 1) == 0 ? Kind.BeltJam : Kind.PileUp;
            WrapDelay = new System.Random(seed * 31 + round).Next(0, 1000) / 1000f; // 0..1, NightFlow maps it onto 8-14 s
            useGears = ((seed >> 1) + round) % 2 == 0;
        }

        Kind pendingKind;                                 // this round's emergency, not started yet
        public float WrapDelay { get; private set; }
        public bool Pending => pendingKind != Kind.None;
        public void Arm(float delay)
        {
            if (!Pending || schedule != null) return;
            schedule = StartCoroutine(Trigger(pendingKind, delay));
        }

        // Called when the wrap phase ends (handed in or timed out): clear everything up.
        public void EndRound()
        {
            if (Active != Kind.None && !Expired) SessionLog.Log("emergency_unresolved", Active.ToString(), TimeLeft);
            Expired = false;
            pendingKind = Kind.None;
            if (schedule != null) StopCoroutine(schedule);
            schedule = null;
            ClosePanels();
            foreach (var b in boxes) if (b) Destroy(b);
            boxes.Clear();
            if (outBelt) outBelt.Running = true;
            SetActive(Kind.None);
        }

        IEnumerator Trigger(Kind kind, float delay)
        {
            yield return new WaitForSeconds(delay);
            schedule = null; pendingKind = Kind.None; // netcode hook: started, so a remote start won't start it twice
            SetActive(kind);
            if (kind == Kind.BeltJam && fixStation) FxPool.Play("FX_Sparks", fixStation.position + Vector3.up * 0.8f);
            Changed?.Invoke(round, kind); // netcode hook
            if (kind == Kind.BeltJam) { if (outBelt) outBelt.Running = false; }
            else SpawnPile();
        }

        void SetActive(Kind k)
        {
            if (k != Kind.None && Active == Kind.None) { TimeLeft = FixSeconds; Expired = false; SessionLog.Log("emergency_start", k.ToString(), FixSeconds); } // a fresh emergency: the clock starts
            Active = k;
            FixProgress = 0f;
            ReleaseConsoles();
            if (siren) siren.SetOn(k != Kind.None);
            Prompt = k switch
            {
                Kind.BeltJam => $"BELT JAM!  Run to the Fix panel (repair corner) + <b>{Controls.Key(Controls.Interact)}</b>",
                Kind.PileUp => $"GIFT PILE-UP!  Look at each box and hold <b>{Controls.Key(Controls.Interact)}</b> to bin it",
                _ => "",
            };
            basePrompt = Prompt;
            ShowConsoles(k == Kind.BeltJam);
        }

        void Solved()
        {
            if (Active != Kind.BeltJam) return;
            SessionLog.Log("emergency_fixed", "BeltJam", FixSeconds - TimeLeft);
            if (fixStation) FxPool.Play("FX_StarShine", fixStation.position + Vector3.up * 1f);
            PanelOpen = false;
            Sfx.Play("sfx_pop");
            if (outBelt) outBelt.Running = true;
            SetActive(Kind.None);
            Changed?.Invoke(round, Kind.None); // netcode hook
        }

        // Netcode hook: another elf started or fixed this round's emergency, so it's the same here.
        public void ApplyRemote(int remoteRound, Kind kind)
        {
            if (remoteRound != round) return;
            if (kind != Kind.None)
            {
                if (!Pending || Active != Kind.None) return; // already started (or fixed) here
                if (schedule != null) StopCoroutine(schedule);
                schedule = StartCoroutine(Trigger(kind, 0f));
                return;
            }
            if (schedule != null) { StopCoroutine(schedule); schedule = null; } // fixed before it reached us
            pendingKind = Kind.None;
            if (Active == Kind.None) return;
            ClosePanels();
            foreach (var b in boxes) if (b) Destroy(b);
            boxes.Clear();
            if (outBelt) outBelt.Running = true;
            Sfx.Play("sfx_pop");
            SetActive(Kind.None);
        }

        // Demo menu: start an emergency right now (no-op if one is already on).
        public void DemoTrigger(Kind k) { if (Active == Kind.None) StartCoroutine(Trigger(k, 0f)); }

        // Hot Glue (shop): fix whatever is going on right now, instantly.
        public void ForceFix() => Clear("emergency_fixed", " (hot glue/demo)");

        // Soft fail (Spec-Rounds-M1 5): the countdown ran out, so the round pays x0.5 and the emergency clears itself.
        public void AutoClear() => Clear("emergency_autocleared", "");

        void Clear(string evt, string note)
        {
            if (Active == Kind.None) return;
            SessionLog.Log(evt, Active + note, FixSeconds - TimeLeft);
            Expired = false;
            if (fixStation) FxPool.Play("FX_StarShine", fixStation.position + Vector3.up * 1f);
            ClosePanels();
            foreach (var b in boxes) if (b) Destroy(b);
            boxes.Clear();
            if (outBelt) outBelt.Running = true;
            Sfx.Play("sfx_pop");
            SetActive(Kind.None);
        }

        void ClosePanels()
        {
            if (gears && gears.gameObject.activeSelf) gears.Close();
            if (rewire && rewire.IsOpen) rewire.Close();
            PanelOpen = false;
        }

        void SpawnPile()
        {
            for (int i = 0; i < pileBoxes; i++)
            {
                var pos = pileDrop.position + Random.insideUnitSphere * 0.25f + Vector3.up * (0.3f + i * 0.15f);
                GameObject box;
                if (spareGifts != null && spareGifts.Length > 0) box = Instantiate(spareGifts[i % spareGifts.Length], pos, Random.rotation);
                else { box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.SetPositionAndRotation(pos, Random.rotation); box.transform.localScale = Vector3.one * 0.22f; }
                var rb = box.AddComponent<Rigidbody>();
                rb.mass = 0.5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                boxes.Add(box);
            }
        }

        // True while this elf is at a console (the panel's E is then the console's).
        bool TwinConsoles(Ray aim, Keyboard kb)
        {
            if (consoles == null || consoles.Length < 2 || !consoles[0]) return false;
            int at = -1;
            for (int i = 0; i < 2; i++)
            {
                var to = consoles[i].position - aim.origin;
                if (to.magnitude < 2f && Vector3.Dot(aim.direction, to.normalized) > 0.9f) at = i;
            }
            for (int i = 0; i < 2; i++)
            {
                bool held = at == i && Controls.Interact.IsPressed();
                if (held != localHeld[i]) { localHeld[i] = held; ConsoleHeld?.Invoke(i, held); }
                if (localHeld[i] || remoteHeld[i]) lastHeld[i] = Time.time;
            }
            bool both = Time.time - lastHeld[0] <= TwinGrace && Time.time - lastHeld[1] <= TwinGrace;
            twinTime = both ? twinTime + Time.deltaTime : 0f;
            if (both) FixProgress = twinTime / TwinSeconds;
            Prompt = at >= 0 ? $"Hold <b>{Controls.Key(Controls.Interact)}</b> here while a teammate holds the {(at == 0 ? "right" : "left")} console (2 s)" : basePrompt;
            if (twinTime >= TwinSeconds)
            {
                SessionLog.Log("jam_fixed_by_two", "BeltJam", FixSeconds - TimeLeft); // Solved() logs the fix itself
                JamFixedByTwo?.Invoke();
                Solved();
                return true;
            }
            return at >= 0;
        }

        void ReleaseConsoles()
        {
            for (int i = 0; i < 2; i++)
            {
                if (localHeld[i]) { localHeld[i] = false; ConsoleHeld?.Invoke(i, false); }
                remoteHeld[i] = false; lastHeld[i] = -99f;
            }
            twinTime = 0f;
        }

        // Placeholder consoles (Game art can assign real ones): 1.6 m either side of the fix panel, shown during a jam.
        void ShowConsoles(bool on)
        {
            if ((consoles == null || consoles.Length < 2) && on && fixStation)
            {
                consoles = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    bool real = consolePrefabs != null && consolePrefabs.Length > i && consolePrefabs[i];
                    var c = real ? Instantiate(consolePrefabs[i]).transform : GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    c.name = i == 0 ? "Console_L" : "Console_R";
                    if (real) c.rotation = fixStation.rotation; else c.localScale = new Vector3(0.35f, 0.9f, 0.35f);
                    c.position = fixStation.position + fixStation.right * (i == 0 ? -1.6f : 1.6f) + Vector3.up * 0.45f;
                    consoles[i] = c;
                }
            }
            if (consoles != null) foreach (var c in consoles) if (c) c.gameObject.SetActive(on);
        }

        // NightFlow calls this every frame of the wrap phase with the elf's aim ray.
        public void Tick(Ray aim)
        {
            if (Active == Kind.None || PanelOpen) return;

            var kb = Keyboard.current;
            bool holding = Controls.Interact.IsPressed();
            Physics.Raycast(aim, out var hit, reach);
            if (Active == Kind.BeltJam)
            {
                if (TwinConsoles(aim, kb)) return;
                bool atStation = hit.collider && fixStation && (hit.collider.transform.IsChildOf(fixStation)
                    || new Vector2(hit.point.x - fixStation.position.x, hit.point.z - fixStation.position.z).magnitude < 1.2f); // big map: panel collider lives elsewhere
                var panel = useGears ? (MonoBehaviour)gears : rewire;
                if (atStation && panel && Controls.Interact.WasPressedThisFrame())
                {
                    PanelOpen = true;
                    if (useGears) gears.Open(); else rewire.Open();
                    return;
                }
                if (panel) return; // the mini-game is the fix; no hold fallback needed
                FixProgress = atStation && holding ? FixProgress + Time.deltaTime / jamHoldSeconds : (atStation ? FixProgress : 0f);
                if (FixProgress >= 1f) Solved();
            }
            else
            {
                var box = hit.collider ? hit.collider.attachedRigidbody ? hit.collider.attachedRigidbody.gameObject : hit.collider.gameObject : null;
                bool onBox = box && boxes.Contains(box);
                FixProgress = onBox && holding ? FixProgress + Time.deltaTime / boxHoldSeconds : 0f;
                if (FixProgress >= 1f)
                {
                    Sfx.Play("sfx_pop", box.transform.position);
                    boxes.Remove(box); Destroy(box); FixProgress = 0f;
                    if (boxes.Count == 0) { SessionLog.Log("emergency_fixed", "PileUp", FixSeconds - TimeLeft); FxPool.Play("FX_StarShine", box.transform.position + Vector3.up * 0.3f); SetActive(Kind.None); Changed?.Invoke(round, Kind.None); } // netcode hook
                }
            }
        }
    }
}
