using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // The build step: a toy prefab comes apart into its collider parts, laid in a shuffled row on the
    // bench. The elf clicks them in build order (bottom first); each correct click snaps that part back
    // into the toy. Wrong clicks and parts never placed raise the build shortfall Santa penalises.
    public class ToyAssembly : MonoBehaviour
    {
        struct Part { public Transform t; public Vector3 localPos; public Quaternion localRot; }

        readonly List<Part> parts = new List<Part>();      // in build order
        readonly List<GameObject> decorations = new List<GameObject>();
        int placed;

        public int Mistakes { get; private set; }
        public int Required => parts.Count;
        public bool Complete => placed >= parts.Count;
        public string NextPartName => Complete ? "" : parts[placed].t.name;

        // 0 = perfect build, 1 = nothing right. A wrong click costs half a part.
        public float Shortfall => parts.Count == 0 ? 0f : Mathf.Clamp01((parts.Count - placed + 0.5f * Mistakes) / parts.Count);

        public void Disassemble(Vector3 rowStart, Vector3 rowStep, float benchTop)
        {
            foreach (Transform child in transform)
            {
                if (child.GetComponent<Collider>()) parts.Add(new Part { t = child, localPos = child.localPosition, localRot = child.localRotation });
                else decorations.Add(child.gameObject);
            }
            parts.Sort((a, b) => a.localPos.y.CompareTo(b.localPos.y)); // build from the bottom up
            foreach (var d in decorations) d.SetActive(false);           // eyes etc. appear when the toy is whole

            // Lay the parts out in a shuffled row, each resting on the bench.
            var order = new List<Part>(parts);
            for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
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

        public bool IsLoosePart(Transform t)
        {
            for (int i = placed; i < parts.Count; i++) if (parts[i].t == t) return true;
            return false;
        }

        // Returns true if this was the right part next.
        public bool TryPlace(Transform t)
        {
            if (Complete || !IsLoosePart(t)) return false;
            if (parts[placed].t != t) { Mistakes++; return false; }
            t.SetParent(transform, true);
            Juice.GlideTo(t, parts[placed].localPos, parts[placed].localRot); // eases in with a small bump, no teleport
            placed++;
            if (Complete) foreach (var d in decorations) d.SetActive(true);
            return true;
        }

        void OnDestroy()
        {
            // Parts still lying on the bench are not children; take them with the toy.
            for (int i = placed; i < parts.Count; i++) if (parts[i].t) Destroy(parts[i].t.gameObject);
        }
    }
}
