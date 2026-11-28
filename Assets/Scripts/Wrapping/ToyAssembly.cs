using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // The build step: a toy prefab comes apart into its collider parts, which arrive on the belt.
    // A see-through ghost on the bench shows only the NEXT part, glowing where it goes (bottom first);
    // the elf carries that part over and it snaps in. Parts never placed raise the build shortfall.
    public class ToyAssembly : MonoBehaviour
    {
        struct Part { public Transform t; public Vector3 localPos; public Quaternion localRot; }

        readonly List<Part> parts = new List<Part>();      // in build order
        readonly List<GameObject> decorations = new List<GameObject>();
        int placed;
        Transform ghost;                                    // see-through copy of the finished toy
        readonly Dictionary<Transform, Transform> ghostOf = new Dictionary<Transform, Transform>();

        public int Mistakes { get; private set; }
        public int Required => parts.Count;
        public int Placed => placed;
        public bool Complete => placed >= parts.Count;
        public string NextPartName => Complete ? "" : parts[placed].t.name;

        // 0 = perfect build, 1 = nothing right. A wrong click costs half a part.
        public float Shortfall => parts.Count == 0 ? 0f : Mathf.Clamp01((float)(parts.Count - placed) / parts.Count);

        public int Delivered { get; private set; } // parts the incoming belt has dropped so far

        // Call right after spawning, before delivery: a ghost copy of the toy in its finished pose.
        public void MakeGhost(GameObject prefab, Material ghostMaterial)
        {
            ghost = Instantiate(prefab, transform.position, transform.rotation).transform;
            ghost.name = "Ghost";
            ghost.localScale = transform.localScale;
            foreach (var c in ghost.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var b in ghost.GetComponentsInChildren<MonoBehaviour>()) Destroy(b);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>())
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public bool IsNext(Transform t) => IsLoosePart(t); // any order (vault/Design/Building.md)
        public Vector3 SlotPosition(Transform t)
        {
            foreach (var p in parts) if (p.t == t) return transform.TransformPoint(p.localPos);
            return transform.position;
        }

        // The ghosts of every part still missing show, gently pulsing.
        void ShowNextGhost()
        {
            if (!ghost) return;
            foreach (Transform g in ghost) g.gameObject.SetActive(false);
            for (int i = placed; i < parts.Count; i++) if (ghostOf.TryGetValue(parts[i].t, out var g)) g.gameObject.SetActive(true);
        }

        void Update()
        {
            if (!ghost || Complete) return;
            ghost.localScale = transform.localScale * (1f + 0.03f * Mathf.Sin(Time.time * 6f)); // gentle "here!" pulse
        }

        void Collect()
        {
            foreach (Transform child in transform)
            {
                if (child.GetComponent<Collider>()) parts.Add(new Part { t = child, localPos = child.localPosition, localRot = child.localRotation });
                else decorations.Add(child.gameObject);
            }
            parts.Sort((a, b) => a.localPos.y.CompareTo(b.localPos.y)); // build from the bottom up
            foreach (var d in decorations) d.SetActive(false);           // eyes etc. appear when the toy is whole
            if (ghost)
                foreach (var p in parts) { var g = ghost.Find(p.t.name); if (g) ghostOf[p.t] = g; }
            ShowNextGhost();
        }

        List<Part> Shuffled()
        {
            var order = new List<Part>(parts);
            for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            return order;
        }

        // Conveyor version: parts drop one by one onto the incoming belt, which carries them to the bench.
        // Waits while the belt is stopped (a belt jam), so a jam really holds up the build.
        public IEnumerator DeliverOnBelt(Vector3 drop, float interval, System.Func<bool> beltRunning)
        {
            Collect();
            foreach (var p in new List<Part>(parts)) // in build order: the next part is always the one arriving
            {
                while (!beltRunning()) yield return null;
                var t = p.t;
                if (!t) yield break;
                t.SetParent(null, true);
                t.SetPositionAndRotation(drop, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = 0.3f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.maxDepenetrationVelocity = 1f;
                Delivered++;
                Sfx.Play("sfx_bonk", drop, 0.5f);
                yield return new WaitForSeconds(interval);
            }
        }

        // Bench version (no belt): lay the parts out in a shuffled row, each resting on the bench.
        public void Disassemble(Vector3 rowStart, Vector3 rowStep, float benchTop)
        {
            Collect();
            var order = Shuffled();
            Delivered = order.Count;
            for (int i = 0; i < order.Count; i++)
            {
                var t = order[i].t;
                t.SetParent(null, true);
                t.position = rowStart + rowStep * i;
                Physics.SyncTransforms(); // collider bounds lag the transform until physics syncs
                float bottom = t.GetComponent<Collider>().bounds.min.y;
                t.position += Vector3.up * (benchTop - bottom);
            }
        }

        // Scavenging version: parts (and decoys from other toys) lie around the map at the given spots, resting on
        // whatever is below. Elves stow them in their bag and place them at the bench.
        readonly List<Transform> decoys = new List<Transform>();
        public void Scatter(IList<Vector3> spots, IList<Transform> decoyParts)
        {
            Collect();
            var all = new List<Transform>();
            foreach (var p in parts) all.Add(p.t);
            all.AddRange(decoyParts);
            decoys.AddRange(decoyParts);
            Delivered = parts.Count;
            for (int i = 0; i < all.Count && i < spots.Count; i++)
            {
                var t = all[i];
                t.SetParent(null, true);
                t.SetPositionAndRotation(spots[i] + Vector3.up * 5f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                Physics.SyncTransforms();
                var c = t.GetComponent<Collider>();
                float bottom = c.bounds.min.y;
                float ground = Physics.Raycast(spots[i] + Vector3.up * 0.4f, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(t) ? hit.point.y : spots[i].y;
                t.position += Vector3.up * (ground - bottom + 0.01f);
            }
        }

        public bool IsPickup(Transform t) => IsLoosePart(t) || decoys.Contains(t);
        public bool IsDecoy(Transform t) => decoys.Contains(t);

        public IEnumerable<Transform> LooseParts { get { for (int i = placed; i < parts.Count; i++) yield return parts[i].t; } }

        public bool IsLoosePart(Transform t)
        {
            for (int i = placed; i < parts.Count; i++) if (parts[i].t == t) return true;
            return false;
        }

        // Returns true if this was the right part next.
        public bool TryPlace(Transform t)
        {
            if (Complete || !IsLoosePart(t)) return false;
            int i = parts.FindIndex(p => p.t == t);
            (parts[placed], parts[i]) = (parts[i], parts[placed]); // any order: the placed ones stay at the front
            var rb = t.GetComponent<Rigidbody>();
            if (rb) DestroyImmediate(rb); // it rode the belt; now it joins the toy's kinematic body
            t.SetParent(transform, true);
            Juice.GlideTo(t, parts[placed].localPos, parts[placed].localRot); // eases in with a small bump, no teleport
            placed++;
            if (Complete) { foreach (var d in decorations) d.SetActive(true); if (ghost) Destroy(ghost.gameObject); }
            else ShowNextGhost();
            return true;
        }

        void OnDestroy()
        {
            if (ghost) Destroy(ghost.gameObject);
            // Parts still lying on the bench are not children; take them with the toy.
            for (int i = placed; i < parts.Count; i++) if (parts[i].t) Destroy(parts[i].t.gameObject);
            foreach (var d in decoys) if (d) Destroy(d.gameObject);
        }
    }
}
