using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // One strip from the tape roller: a thin ribbon laid along the gift's surface between where the elf
    // started pulling and where they cut it. Tape never rips; it holds the flaps under it down.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TapeStrip : MonoBehaviour, IWrapPiece
    {
        const float Width = 0.04f;

        public bool Stuck => true;
        public float Glue => 99f;
        public float Length { get; private set; }
        public readonly List<Vector3> Points = new List<Vector3>();   // world space, on the surface
        readonly List<Vector3> normals = new List<Vector3>();
        Mesh mesh;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<int> tris = new List<int>();

        public void Init(Material material)
        {
            mesh = new Mesh { name = "Tape" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Set(List<Vector3> pts, List<Vector3> nrm)
        {
            Points.Clear(); Points.AddRange(pts);
            normals.Clear(); normals.AddRange(nrm);
            Length = 0f;
            for (int i = 1; i < Points.Count; i++) Length += Vector3.Distance(Points[i - 1], Points[i]);
            Rebuild();
        }

        void Rebuild()
        {
            verts.Clear(); tris.Clear();
            for (int i = 0; i < Points.Count; i++)
            {
                var dir = Points[Mathf.Min(i + 1, Points.Count - 1)] - Points[Mathf.Max(i - 1, 0)];
                var side = Vector3.Cross(normals[i], dir).normalized * (Width * 0.5f);
                verts.Add(transform.InverseTransformPoint(Points[i] - side));
                verts.Add(transform.InverseTransformPoint(Points[i] + side));
                if (i == 0) continue;
                int a = (i - 1) * 2;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1); tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3); // front
                tris.Add(a); tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 1); tris.Add(a + 3); tris.Add(a + 2); // back
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        public void Detach(Vector3 velocity) { } // tape holds
    }
}
