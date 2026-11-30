using System.Collections;
using UnityEngine;

namespace ElfWorkshop
{
    // One flap of the wrapping sheet (vault/Design/Wrapping.md). It starts lying flat on the bench beside
    // the toy, hinged at the toy's edge. Click it and it folds up the side and over the top, hugging the
    // real shape (each vertex ray-snaps onto the toy). Click again to unfold. Tape around it raises its
    // glue, so taped flaps survive Santa's shake; untaped ones often pop open.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class PaperFlap : MonoBehaviour, IWrapPiece
    {
        const int Across = 8, Along = 10;          // grid resolution
        const float FoldSeconds = 0.3f;
        const float MinGlue = 0.35f, MaxGlue = 0.75f; // untaped: about half survive the shake

        public bool Stuck => folded && !popped;
        public float Glue { get; private set; }
        public bool Folded => folded;
        public bool Busy => anim != null;
        public int Id { get; private set; }
        // Springy flap (Spec-Coop-M1 Job 2): only stays down if it was held (or clamped) while tape crossed it.
        public bool Springy { get; set; }
        public bool Pinned { get; set; }               // springy + taped while held: stays down
        public GameObject Clamp { get; set; }          // the solo Clamp sitting on it (counts as held)            // 0..3, its index in WrapStation.Flaps (co-op flap id)
        public Vector3 Centre => transform.TransformPoint(wrapped[wrapped.Length / 2]); // marker point for FlapProxy

        Mesh mesh;
        MeshCollider col;
        Vector3[] flat, wrapped, work;
        bool folded, popped;
        Coroutine anim;

        // hinge: centre of the toy-side edge (world). outward: horizontal direction away from the toy.
        // width: along the hinge. length: away from the hinge. height: toy height (side part of the fold).
        public void Build(Transform toy, Vector3 hinge, Vector3 outward, float width, float length, float height, int layer, Material material)
        {
            Id = layer;
            transform.SetParent(toy, false);
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // vertices are kept in world space via InverseTransformPoint
            transform.position = Vector3.zero; transform.rotation = Quaternion.identity;

            var side = Vector3.Cross(Vector3.up, outward).normalized;
            int n = Across * Along;
            flat = new Vector3[n]; wrapped = new Vector3[n]; work = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            var parts = toy.GetComponentsInChildren<Collider>();
            float lift = 0.003f * (layer + 1);
            for (int a = 0; a < Along; a++)
                for (int c = 0; c < Across; c++)
                {
                    int i = a * Across + c;
                    float d = length * a / (Along - 1);                   // distance from the hinge
                    float s = (c / (float)(Across - 1) - 0.5f) * width;   // across the hinge
                    var flatW = hinge + outward * d + side * s;
                    flat[i] = transform.InverseTransformPoint(flatW);
                    // Fold path: up the side, then inward over the top...
                    Vector3 boxW, rayDir;
                    if (d <= height) { boxW = hinge + Vector3.up * d + side * s; rayDir = -outward; }
                    else { boxW = hinge + Vector3.up * height - outward * (d - height) + side * s; rayDir = Vector3.down; }
                    // ...then snap onto the real toy if it's there, so the paper hugs the shape.
                    var ray = new Ray(boxW - rayDir * 0.4f, rayDir);
                    Vector3 onToy = boxW; float best = 0.9f; Vector3 normal = -rayDir;
                    foreach (var p in parts)
                        if (p.GetComponent<IWrapPiece>() == null && p.Raycast(ray, out var hit, best)) { best = hit.distance; onToy = hit.point; normal = hit.normal; }
                    wrapped[i] = transform.InverseTransformPoint(onToy + normal * lift);
                    uv[i] = uv[i + n] = new Vector2(s, d) * 4f;
                }
            var tris = new int[(Across - 1) * (Along - 1) * 12];
            int k = 0;
            for (int a = 0; a < Along - 1; a++)
                for (int c = 0; c < Across - 1; c++)
                {
                    int i0 = a * Across + c, i1 = i0 + 1, i2 = i0 + Across, i3 = i2 + 1;
                    tris[k++] = i0; tris[k++] = i2; tris[k++] = i1; tris[k++] = i1; tris[k++] = i2; tris[k++] = i3;
                    tris[k++] = i0 + n; tris[k++] = i1 + n; tris[k++] = i2 + n; tris[k++] = i1 + n; tris[k++] = i3 + n; tris[k++] = i2 + n;
                }
            mesh = new Mesh { name = "Flap" };
            mesh.MarkDynamic();
            Write(flat, flat, 0f);
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sharedMaterial = material;
            col = gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            Glue = Random.Range(MinGlue, MaxGlue);
        }

        public void Toggle()
        {
            if (Busy || popped) return;
            anim = StartCoroutine(Fold(!folded));
        }

        public void Reinforce(float amount) => Glue += amount;

        // Is a world point within r of the folded flap? (Mesh colliders here are non-convex, so no ClosestPoint.)
        public bool IsNear(Vector3 world, float r)
        {
            var local = transform.InverseTransformPoint(world);
            float r2 = r * r / Mathf.Max(1e-6f, transform.lossyScale.x * transform.lossyScale.x);
            foreach (var v in wrapped) if ((v - local).sqrMagnitude < r2) return true;
            return false;
        }

        IEnumerator Fold(bool up)
        {
            Sfx.Play("sfx_crinkle", transform.TransformPoint(wrapped[0]), 0.8f);
            for (float t = 0f; t < FoldSeconds; t += Time.deltaTime)
            {
                float k = t / FoldSeconds;
                k = up ? k : 1f - k;
                Write(flat, wrapped, k * k * (3f - 2f * k));
                yield return null;
            }
            Write(flat, wrapped, up ? 1f : 0f);
            folded = up;
            col.sharedMesh = null; col.sharedMesh = mesh; // re-cook the collider in the new shape
            anim = null;
        }

        // A springy flap that was not held when taped: it springs open again.
        public void SpringOpen(bool instant = false)
        {
            if (!folded && anim == null) return;
            if (anim != null) { StopCoroutine(anim); anim = null; }
            if (instant) { Write(flat, wrapped, 0f); folded = false; col.sharedMesh = null; col.sharedMesh = mesh; return; } // judged right away
            anim = StartCoroutine(Fold(false));
            Sfx.Play("sfx_bonk", Centre, 0.6f);
        }

        // Ripped by the shake: the flap springs open again (looks like a gift falling apart, scores as lost).
        public void Detach(Vector3 velocity)
        {
            if (!Stuck) return;
            popped = true;
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(PopOpen());
            Juice.Ripped(transform.TransformPoint(wrapped[wrapped.Length / 2]), 1);
        }

        IEnumerator PopOpen()
        {
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = 1f - t / 0.35f;
                Write(flat, wrapped, k * k * 0.9f + 0.1f * Mathf.Sin(t * 30f) * k);
                yield return null;
            }
            Write(flat, wrapped, 0.15f);
            folded = false;
            col.sharedMesh = null; col.sharedMesh = mesh;
            anim = null;
        }

        void Write(Vector3[] a, Vector3[] b, float k)
        {
            int n = a.Length;
            for (int i = 0; i < n; i++) work[i] = work[i + n] = Vector3.LerpUnclamped(a[i], b[i], k);
            mesh.SetVertices(work);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
