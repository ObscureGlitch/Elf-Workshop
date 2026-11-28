using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // On the ghost copy of the toy (all renderers use M_Ghost). Visual only, no per-frame allocations.
    // Slot states per part:
    //   Missing (grey, faint)  - you haven't found this part yet
    //   Have    (green glow)   - it's in your pockets
    //   Next    (gold pulse)   - drop this one next; it also breathes in size
    //   ghost.SetSlot(partTransform, GhostPulse.Slot.Have);   ghost.SetNextPart(t) is shorthand for Slot.Next.
    public class GhostPulse : MonoBehaviour
    {
        public enum Slot { Missing, Have, Next }

        [SerializeField] float nextScale = 0.06f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color MissingCol = new Color(0.75f, 0.75f, 0.8f, 0.22f), HaveCol = new Color(0.45f, 1f, 0.55f, 0.45f), NextCol = new Color(1f, 0.85f, 0.45f, 0.5f);
        static readonly Color MissingEm = new Color(0.1f, 0.1f, 0.12f), HaveEm = new Color(0.25f, 0.9f, 0.35f), NextEm = new Color(1f, 0.75f, 0.3f);

        Renderer[] renderers;
        Transform[] owners;      // which part each renderer belongs to (direct child of the ghost root)
        readonly Dictionary<Transform, Slot> slots = new Dictionary<Transform, Slot>();
        MaterialPropertyBlock block;
        Transform next;
        Vector3 nextBaseScale;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            owners = new Transform[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                var t = renderers[i].transform;
                while (t.parent && t.parent != transform) t = t.parent;
                owners[i] = t;
            }
            block = new MaterialPropertyBlock();
        }

        public void SetSlot(Transform part, Slot state)
        {
            if (!part) return;
            slots[part] = state;
            if (state == Slot.Next) SetNextPart(part);
            else if (part == next) SetNextPart(null);
        }

        public void SetNextPart(Transform part)
        {
            if (next) next.localScale = nextBaseScale;
            next = part;
            if (next) { nextBaseScale = next.localScale; slots[next] = Slot.Next; }
        }

        void Update()
        {
            float t = Time.time;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                var s = owners[i] && slots.TryGetValue(owners[i], out var st) ? st : Slot.Missing;
                Color c, e;
                switch (s)
                {
                    case Slot.Have: c = HaveCol; e = HaveEm * (0.8f + 0.2f * Mathf.Sin(t * 2f)); break;
                    case Slot.Next: c = NextCol; c.a = Mathf.Lerp(0.35f, 0.75f, pulse); e = NextEm * (1f + 2f * pulse); break;
                    default: c = MissingCol; c.a += 0.05f * Mathf.Sin(t * 2.2f); e = MissingEm; break;
                }
                r.GetPropertyBlock(block);
                block.SetColor(BaseColor, c);
                block.SetColor(Emission, e);
                r.SetPropertyBlock(block);
            }
            if (next) next.localScale = nextBaseScale * (1f + nextScale * Mathf.Sin(t * 6f));
        }
    }
}
