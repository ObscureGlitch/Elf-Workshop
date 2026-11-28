using UnityEngine;

namespace ElfWorkshop
{
    // Measures a wrapped toy for ScoreCalculator.
    public static class GiftMeasure
    {
        // Share of the toy's outside that paper hides. Casts rays from evenly spread directions on a
        // sphere around the toy toward its center: the first thing hit is either paper or bare toy.
        // Rays that hit something else first (the bench underneath) or nothing are not counted.
        public static float Coverage(Transform toy, int samples = 300)
        {
            if (!TryToyBounds(toy, out var bounds)) return 0f;
            float radius = bounds.extents.magnitude + 1f;
            int paper = 0, bare = 0;
            for (int i = 0; i < samples; i++)
            {
                var dir = FibonacciDirection(i, samples);
                var origin = bounds.center + dir * radius;
                if (!Physics.Raycast(origin, -dir, out var hit, radius * 2f)) continue;
                if (!hit.collider.transform.IsChildOf(toy)) continue;
                if (hit.collider.GetComponent<IWrapPiece>() != null) paper++; else bare++;
            }
            return paper + bare == 0 ? 0f : (float)paper / (paper + bare);
        }

        // Paper sheets currently glued anywhere on the toy.
        public static int StuckSheets(Transform toy)
        {
            int n = 0;
            foreach (var s in toy.GetComponentsInChildren<IWrapPiece>()) if (s.Stuck) n++;
            return n;
        }

        // Bounds of the toy's own parts, ignoring paper so a huge paper lump doesn't move the center.
        static bool TryToyBounds(Transform toy, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (var c in toy.GetComponentsInChildren<Collider>())
            {
                if (c.GetComponent<IWrapPiece>() != null) continue;
                if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
            }
            return any;
        }

        // Evenly spread unit vectors (golden-angle spiral).
        static Vector3 FibonacciDirection(int i, int n)
        {
            float y = 1f - 2f * (i + 0.5f) / n;
            float r = Mathf.Sqrt(1f - y * y);
            float phi = i * Mathf.PI * (3f - Mathf.Sqrt(5f));
            return new Vector3(Mathf.Cos(phi) * r, y, Mathf.Sin(phi) * r);
        }
    }
}
