using UnityEngine;

namespace ElfWorkshop
{
    // Life on a decorative belt: a few small boxes/toys ride along the surface and loop. Put on InBelt (next to
    // BeltScroll); it reads BeltScroll.speed so riders and texture move together. Visual only, no physics.
    public class BeltRiders : MonoBehaviour
    {
        [SerializeField] GameObject[] riderPrefabs;   // Gift_Spare_* (built by Imports.cs)
        [SerializeField] int count = 3;
        [SerializeField] float scale = 0.45f;

        Transform[] riders;
        float[] pos;
        float length;
        BeltScroll scroll;

        void Start()
        {
            scroll = GetComponent<BeltScroll>();
            var mf = GetComponent<MeshFilter>();
            length = mf ? mf.sharedMesh.bounds.size.z : 3f;
            if (riderPrefabs == null || riderPrefabs.Length == 0) { enabled = false; return; }
            riders = new Transform[count];
            pos = new float[count];
            for (int i = 0; i < count; i++)
            {
                var go = Instantiate(riderPrefabs[i % riderPrefabs.Length], transform);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                go.transform.localScale = Vector3.one * scale;
                go.transform.localRotation = Quaternion.Euler(0, Random.Range(-30f, 30f), 0);
                riders[i] = go.transform;
                pos[i] = i / (float)count * length;
            }
        }

        void Update()
        {
            float v = scroll ? scroll.speed : 0.6f;
            for (int i = 0; i < riders.Length; i++)
            {
                pos[i] += v * Time.deltaTime;
                if (pos[i] > length) pos[i] -= length;   // pops back to the hatch end
                riders[i].localPosition = new Vector3(0f, 0.005f, pos[i] - length * 0.5f);
            }
        }
    }
}
