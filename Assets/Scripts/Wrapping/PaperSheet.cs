using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // A sheet of gift paper (or a strip of tape) as a soft 8x8 mesh.
    // Flying: it flutters. On touching the toy (or paper already on it) it folds onto the toy:
    // every vertex rolls around the toy by its distance from the contact point and lands on the surface,
    // and the wrapped shape becomes its collider so later paper and Santa's rays see the real surface.
    // Sticking onto another sheet parents to that sheet, so ripping one off takes its whole stack.
    // Tape reinforces the paper around where it lands, so taped areas survive the shake.
    // No RequireComponent: sticking removes the Rigidbody and the flat BoxCollider, and Unity refuses
    // to remove a required component.
    public class PaperSheet : MonoBehaviour
    {
        // Glue on bare toy is strongest; every paper layer under a sheet holds a bit less (neat beats spam).
        const float MinGlue = 0.6f, MaxGlue = 1.2f, LayerFalloff = 0.85f;
        const float TapeGlue = 2f, TapeBoost = 0.5f, TapeRadius = 0.2f;
        const float LooseLifetime = 3f;      // missed or ripped sheets vanish after this, keeping WebGL physics light
        const int Seg = 7, Row = Seg + 1, Half = Row * Row; // 8x8 vertices per side, 196 triangles both sides
        const float WrapSeconds = 0.2f;      // fold-on time
        const float LayerThickness = 0.004f; // each layer of paper sits this far above the one below
        const float UvPerMetre = 4f;         // stripe texture scale

        public bool Stuck { get; private set; }
        public bool Torn { get; private set; }   // ripped off by the shake test; never re-sticks
        public bool IsTape { get; private set; }
        public int Depth { get; private set; }   // 0 = on the toy, 1 = on a sheet on the toy, ...
        public float Glue { get; private set; }  // the shake test rips the sheet off when its force beats this

        Transform visual;
        Mesh mesh;
        Vector3[] flat;                          // the flat sheet (one side)
        readonly Vector3[] both = new Vector3[Half * 2]; // front + back vertices written to the mesh
        float flutterSeed;
        static readonly List<Collider> parts = new List<Collider>();

        // WrapTool calls this right after creating the sheet.
        public void Init(float width, float length, Material material, bool tape)
        {
            IsTape = tape;
            gameObject.AddComponent<BoxCollider>().size = new Vector3(width, 0.01f, length); // flat while flying
            visual = new GameObject("Visual", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            visual.SetParent(transform, false);
            mesh = BuildGrid(width, length, out flat);
            visual.GetComponent<MeshFilter>().sharedMesh = mesh;
            visual.GetComponent<MeshRenderer>().sharedMaterial = material;
            flutterSeed = Random.value * 10f;
        }

        void Start() => Invoke(nameof(ExpireIfLoose), LooseLifetime);
        void ExpireIfLoose() { if (!Stuck) Destroy(gameObject); }

        // Flutter while flying: two crossing ripples, cheap (64 vertices).
        void Update()
        {
            if (Stuck || Torn || mesh == null) return;
            float t = Time.time * 14f + flutterSeed;
            for (int i = 0; i < Half; i++)
            {
                var v = flat[i];
                v.y = Mathf.Sin(t + v.x * 16f) * 0.012f + Mathf.Sin(t * 0.73f + v.z * 12f) * 0.01f;
                both[i] = both[i + Half] = v;
            }
            Apply(false);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Stuck || Torn) return;
            var toy = c.collider.GetComponentInParent<Wrappable>(); // toy parts and paper already on it
            if (toy == null) return;
            var hitSheet = c.collider.GetComponent<PaperSheet>();
            bool ontoPaper = hitSheet != null && hitSheet.Stuck;

            var contact = c.GetContact(0); // normal points from the surface toward this sheet
            transform.rotation = Quaternion.FromToRotation(transform.up, contact.normal) * transform.rotation;
            transform.position = contact.point + contact.normal * 0.005f;

            // Becomes part of the toy's compound collider: no joint jitter, cheap on WebGL.
            Destroy(GetComponent<Rigidbody>());
            Destroy(GetComponent<BoxCollider>()); // end of frame; replaced by the wrapped shape
            transform.SetParent(ontoPaper ? hitSheet.transform : toy.transform, true);
            gameObject.layer = 0; // now aimable, so players can paper over paper
            Depth = ontoPaper ? hitSheet.Depth + 1 : 0;
            Glue = IsTape ? TapeGlue : Random.Range(MinGlue, MaxGlue) * Mathf.Pow(LayerFalloff, Depth);
            Stuck = true;

            if (IsTape) ReinforceAround(toy.transform, contact.point);
            Juice.SheetLanded(visual, c.relativeVelocity.magnitude); // crinkle + squash on the visual
            StartCoroutine(WrapOnto(toy.transform, contact.normal));
        }

        IEnumerator WrapOnto(Transform toy, Vector3 fallbackNormal)
        {
            // The toy's own parts (convex), not the paper on it: paper layers stack by Depth instead.
            toy.GetComponentsInChildren(parts);
            parts.RemoveAll(p => p.GetComponent<PaperSheet>() || (p is MeshCollider m && !m.convex));

            float lift = LayerThickness * (Depth + 1) + (IsTape ? LayerThickness * 2f : 0f);
            var target = new Vector3[Half];

            // Wrap around, like rolling paper over a ball: each vertex travels around the toy's centre by an
            // angle equal to its distance from the contact point over the toy's radius there, then a ray from
            // outside snaps it onto the real surface. Edges past the far side stop at ~160 degrees.
            var bounds = parts.Count > 0 ? parts[0].bounds : new Bounds(transform.position, Vector3.one * 0.1f);
            foreach (var p in parts) bounds.Encapsulate(p.bounds);
            var centre = bounds.center;
            var contactPoint = transform.position;
            var outward = contactPoint - centre;
            float radius = Mathf.Max(0.03f, outward.magnitude);
            outward /= radius;
            float reach = bounds.extents.magnitude + 0.5f;
            for (int i = 0; i < Half; i++)
            {
                var offset = visual.TransformPoint(flat[i]) - contactPoint;
                offset -= Vector3.Dot(offset, outward) * outward;          // keep it in the tangent plane
                float dist = offset.magnitude;
                Vector3 dir = outward;
                if (dist > 1e-4f)
                {
                    var axis = Vector3.Cross(outward, offset / dist);
                    float angle = Mathf.Min(dist / radius, 2.8f) * Mathf.Rad2Deg;
                    dir = Quaternion.AngleAxis(angle, axis) * outward;
                }
                // Ray from outside toward the centre: first toy part it meets is the surface to lie on.
                var ray = new Ray(centre + dir * reach, -dir);
                Vector3 onSurface = centre + dir * radius; float best = float.MaxValue; Vector3 normal = dir;
                foreach (var p in parts)
                    if (p.Raycast(ray, out var hit, reach * 2f) && hit.distance < best) { best = hit.distance; onSurface = hit.point; normal = hit.normal; }
                target[i] = visual.InverseTransformPoint(onSurface + normal * lift);
            }

            for (float t = 0f; t < WrapSeconds; t += Time.deltaTime)
            {
                float k = EaseOutBack(t / WrapSeconds);
                for (int i = 0; i < Half; i++) both[i] = both[i + Half] = Vector3.LerpUnclamped(flat[i], target[i], k);
                Apply(true);
                yield return null;
            }
            for (int i = 0; i < Half; i++) both[i] = both[i + Half] = target[i];
            Apply(true);

            if (Torn) yield break;
            // A static (kinematic) compound may use the exact shape; a ripped, flying stack must stay convex.
            var body = GetComponentInParent<Rigidbody>();
            if (body != null && !body.isKinematic) UseBoxCollider();
            else gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        void ReinforceAround(Transform toy, Vector3 point)
        {
            foreach (var s in toy.GetComponentsInChildren<PaperSheet>())
                if (s != this && s.Stuck && !s.IsTape && (s.transform.position - point).sqrMagnitude < TapeRadius * TapeRadius)
                    s.Glue += TapeBoost;
        }

        // Rip off the toy. Sheets glued on top of this one stay parented and fly off with it.
        public void Detach(Vector3 velocity)
        {
            if (!Stuck) return;
            Stuck = false;
            Torn = true;
            transform.SetParent(null, true);
            gameObject.layer = 2;
            var stack = GetComponentsInChildren<PaperSheet>(); // this sheet + everything glued on it
            foreach (var s in stack) s.UseBoxCollider();       // a flying body can't carry exact mesh colliders
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.02f * stack.Length;
            // Calm, smooth flight: no depenetration pops out of the toy, damped tumble.
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.maxDepenetrationVelocity = 1f;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 1f;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 4f;
            Invoke(nameof(ExpireIfLoose), LooseLifetime);
            Juice.Ripped(transform.position, stack.Length);
        }

        void UseBoxCollider()
        {
            var mc = GetComponent<MeshCollider>();
            if (mc) DestroyImmediate(mc);
            if (GetComponent<BoxCollider>()) return;
            var b = mesh.bounds;
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = Vector3.Max(b.size, new Vector3(0.01f, 0.01f, 0.01f));
        }

        void Apply(bool normals)
        {
            mesh.SetVertices(both);
            if (normals) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        // Double-sided grid in the sheet's XZ plane, facing +Y on the front.
        static Mesh BuildGrid(float width, float length, out Vector3[] flatSide)
        {
            flatSide = new Vector3[Half];
            var verts = new Vector3[Half * 2];
            var uv = new Vector2[Half * 2];
            for (int z = 0; z < Row; z++)
                for (int x = 0; x < Row; x++)
                {
                    int i = z * Row + x;
                    float u = (float)x / Seg, v = (float)z / Seg;
                    flatSide[i] = new Vector3((u - 0.5f) * width, 0f, (v - 0.5f) * length);
                    verts[i] = verts[i + Half] = flatSide[i];
                    uv[i] = uv[i + Half] = new Vector2(u * width, v * length) * UvPerMetre;
                }
            var tris = new int[Seg * Seg * 12];
            int k = 0;
            for (int z = 0; z < Seg; z++)
                for (int x = 0; x < Seg; x++)
                {
                    int a = z * Row + x, b = a + 1, c = a + Row, d = c + 1;
                    tris[k++] = a; tris[k++] = c; tris[k++] = b;   // front (clockwise seen from +Y)
                    tris[k++] = b; tris[k++] = c; tris[k++] = d;
                    tris[k++] = a + Half; tris[k++] = b + Half; tris[k++] = c + Half; // back
                    tris[k++] = b + Half; tris[k++] = d + Half; tris[k++] = c + Half;
                }
            var m = new Mesh { name = "Paper" };
            m.MarkDynamic();
            m.vertices = verts;
            m.uv = uv;
            m.triangles = tris;
            m.RecalculateNormals();
            return m;
        }
    }
}
