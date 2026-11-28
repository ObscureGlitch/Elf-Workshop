using UnityEngine;

namespace ElfWorkshop
{
    // On the ghost copy of the toy (all renderers use M_Ghost). Visual only, no allocations.
    // The whole ghost breathes softly; the part to place next pulses brighter and bigger so it reads at a glance.
    //   ghost.SetNextPart(partTransform);   // null = no highlight
    public class GhostPulse : MonoBehaviour
    {
        [SerializeField] float breathe = 0.12f;      // alpha swing for the whole ghost
        [SerializeField] float nextScale = 0.06f;    // the next part grows and shrinks by this much
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        Renderer[] renderers;
        MaterialPropertyBlock block;
        Color baseColor, baseEmission;
        Transform next;
        Vector3 nextBaseScale;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            var m = renderers.Length > 0 ? renderers[0].sharedMaterial : null;
            baseColor = m ? m.GetColor(BaseColor) : new Color(1f, 0.9f, 0.6f, 0.35f);
            baseEmission = m && m.HasProperty(Emission) ? m.GetColor(Emission) : Color.black;
        }

        public void SetNextPart(Transform part)
        {
            if (next) next.localScale = nextBaseScale;
            next = part;
            if (next) nextBaseScale = next.localScale;
        }

        void Update()
        {
            float t = Time.time;
            float a = Mathf.Clamp01(baseColor.a + Mathf.Sin(t * 2.2f) * breathe * 0.5f);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r) continue;
                bool isNext = next && r.transform.IsChildOf(next);
                float k = isNext ? 0.5f + 0.5f * Mathf.Sin(t * 6f) : 0f;
                r.GetPropertyBlock(block);
                var c = baseColor; c.a = isNext ? Mathf.Lerp(a, 0.75f, k) : a * 0.8f;
                block.SetColor(BaseColor, c);
                block.SetColor(Emission, baseEmission * (isNext ? 1f + 2.5f * k : 0.7f));
                r.SetPropertyBlock(block);
            }
            if (next) next.localScale = nextBaseScale * (1f + nextScale * Mathf.Sin(t * 6f));
        }
    }
}
