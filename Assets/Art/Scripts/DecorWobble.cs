using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElfWorkshop
{
    // Hanging decor (baubles, wreaths, hanging lamps, the hall star, the hero lanterns) swings on a damped spring when an elf
    // walks under or past it (ART_DIRECTION v2 §9). Visual only, no physics, no scene edits: it creates itself
    // after each scene load. Idle cost: one distance check per group every 0.1 s; only swinging groups move.
    // Pieces that hang together (lamp cord, cap, drum, base) swing as one around the highest point.
    // Statically batched pieces can't move, so a group with any batched piece is skipped (see SkippedBatched).
    // Off under Reduce motion. Switch: DecorWobble.Enabled.
    public class DecorWobble : MonoBehaviour
    {
        public static bool Enabled = true;
        public static int GroupCount, SkippedBatched;   // what it found, for checks

        static readonly Regex Hanging = new Regex("^(Bauble|Big Bauble|Wreath|Lamp (Drum|Cap|Base|Cord)|Star (Cord|Point))$");
        // Game art's hero lanterns: one root per lantern (glass, body and its warm light as children). The whole
        // root swings, so the light pool swings with it.
        static readonly Regex LanternRoot = new Regex(@"^Lantern \d+$");
        const float ClusterXZ = 0.5f;     // pieces this close (horizontally) hang from one point
        const float Reach = 0.7f;         // an elf this close (horizontally) sets it swinging
        const float KickDegrees = 9f;
        const float Hz = 1.4f, Damping = 0.12f;
        const float CheckEvery = 0.1f, FindElvesEvery = 2f;

        class Group
        {
            public readonly List<Transform> parts = new List<Transform>();
            public Vector3[] pos; public Quaternion[] rot;   // rest pose
            public Vector3 pivot; public Vector2 xz;
            public float angle, vel; public Vector3 axis;
            public bool swinging, near;
        }

        readonly List<Group> groups = new List<Group>();
        readonly List<Transform> elves = new List<Transform>();
        float checkClock, findClock;
        bool rescan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Spawn(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            SceneManager.sceneLoaded -= Spawn;
            SceneManager.sceneLoaded += Spawn;
        }

        static void Spawn(Scene scene, LoadSceneMode mode)
        {
            var live = FindAnyObjectByType<DecorWobble>();
            if (mode == LoadSceneMode.Additive && live) { live.rescan = true; return; }   // e.g. Env_Hub arriving after us
            new GameObject("Decor Wobble").AddComponent<DecorWobble>();
        }

        void Start() => Scan();

        // (Re)collects the hanging groups; runs again a frame after any additive scene load.
        void Scan()
        {
            foreach (var g in groups) if (g.swinging) { g.angle = 0f; Pose(g); }   // leave everything at rest first
            groups.Clear();
            var pieces = new List<Renderer>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                if (Hanging.IsMatch(r.name)) pieces.Add(r);
            var batched = new List<Group>();
            foreach (var r in pieces)
            {
                var xz = new Vector2(r.bounds.center.x, r.bounds.center.z);
                Group g = null;
                foreach (var h in groups) if ((h.xz - xz).sqrMagnitude < ClusterXZ * ClusterXZ) { g = h; break; }
                if (g == null) { g = new Group { xz = xz, pivot = r.bounds.center }; groups.Add(g); }
                g.parts.Add(r.transform);
                g.pivot.y = Mathf.Max(g.pivot.y, r.bounds.max.y);   // hangs from its highest point
                if (r.isPartOfStaticBatch && !batched.Contains(g)) batched.Add(g);
            }
            foreach (var g in batched) groups.Remove(g);
            SkippedBatched = batched.Count;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (!LanternRoot.IsMatch(t.name) || t.gameObject.isStatic) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var g = new Group { xz = new Vector2(b.center.x, b.center.z), pivot = new Vector3(b.center.x, b.max.y, b.center.z) };
                g.parts.Add(t);
                groups.Add(g);
            }
            foreach (var g in groups)
            {
                g.pos = new Vector3[g.parts.Count]; g.rot = new Quaternion[g.parts.Count];
                for (int i = 0; i < g.parts.Count; i++) { g.pos[i] = g.parts[i].position; g.rot[i] = g.parts[i].rotation; }
            }
            GroupCount = groups.Count;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (rescan) { rescan = false; Scan(); findClock = 0f; }
            if ((findClock -= dt) <= 0f) { findClock = FindElvesEvery; FindElves(); }
            if ((checkClock -= dt) <= 0f) { checkClock = CheckEvery; CheckElves(); }
            float w = 2f * Mathf.PI * Hz;
            foreach (var g in groups)
            {
                if (!g.swinging) continue;
                g.vel += (-w * w * g.angle - 2f * Damping * w * g.vel) * dt;
                g.angle += g.vel * dt;
                bool rest = Mathf.Abs(g.angle) < 0.05f && Mathf.Abs(g.vel) < 0.5f;
                if (rest) g.angle = 0f;
                Pose(g);
                g.swinging = !rest;
            }
        }

        // shortcut: finds elves by type every 2 s (a small allocation); swap for a registry if elf counts grow.
        void FindElves()
        {
            elves.Clear();
            foreach (var e in FindObjectsByType<ElfController>(FindObjectsInactive.Exclude)) elves.Add(e.transform);
            foreach (var e in FindObjectsByType<RemoteElf>(FindObjectsInactive.Exclude)) elves.Add(e.transform);
        }

        void CheckElves()
        {
            if (!Enabled || Juice.ReduceMotion) return;
            foreach (var g in groups)
            {
                bool near = false;
                Vector2 from = default;
                foreach (var e in elves)
                {
                    if (!e) continue;
                    var p = new Vector2(e.position.x, e.position.z);
                    if ((p - g.xz).sqrMagnitude < Reach * Reach) { near = true; from = p; break; }
                }
                if (near && !g.near) Kick(g, from);   // only on arriving, not while standing under it
                g.near = near;
            }
        }

        // Swings away from the elf: rotate about the horizontal axis across the elf -> decor line.
        void Kick(Group g, Vector2 elfXZ)
        {
            var away = g.xz - elfXZ;
            var dir = away.sqrMagnitude > 1e-4f ? new Vector3(away.x, 0f, away.y).normalized : Vector3.forward;
            g.axis = Vector3.Cross(Vector3.up, dir);
            float k = KickDegrees * 2f * Mathf.PI * Hz;   // initial speed for a peak swing of about KickDegrees
            g.vel = Mathf.Clamp(g.vel + k, -2f * k, 2f * k);   // several elves never fling it
            g.swinging = true;
        }

        static void Pose(Group g)
        {
            var q = Quaternion.AngleAxis(g.angle, g.axis);
            for (int i = 0; i < g.parts.Count; i++)
            {
                var t = g.parts[i];
                if (t) t.SetPositionAndRotation(g.pivot + q * (g.pos[i] - g.pivot), q * g.rot[i]);
            }
        }

        // Test hook (script eval): swing the group nearest a point as if an elf walked past.
        public void KickNearest(Vector3 at)
        {
            Group best = null; float bd = float.MaxValue; var xz = new Vector2(at.x, at.z);
            foreach (var g in groups) { float d = (g.xz - xz).sqrMagnitude; if (d < bd) { bd = d; best = g; } }
            if (best != null) Kick(best, xz + Vector2.right * 0.3f);
        }
    }
}
