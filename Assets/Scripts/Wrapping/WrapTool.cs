using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Hold the mouse button to spray paper sheets at whatever is under the cursor.
    // shortcut: single player on the mouse; move to PlayerInput per elf when local multiplayer lands.
    public class WrapTool : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] Material paperMaterial;
        [SerializeField] float sprayInterval = 0.08f;
        [SerializeField] float launchDistance = 0.3f;
        [SerializeField] float launchSpeed = 3f;
        [SerializeField] Vector2 sheetSizeRange = new Vector2(0.18f, 0.3f);
        // shortcut: hard cap keeps WebGL physics cheap; raise it after profiling a web build.
        [SerializeField] int maxSheets = 150;

        static Mesh cubeMesh;
        static Mesh CubeMesh => cubeMesh ? cubeMesh : cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        public int SheetCount { get; private set; }
        float nextSprayTime;

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed || Time.time < nextSprayTime) return;
            nextSprayTime = Time.time + sprayInterval;
            Spray(cam.ScreenPointToRay(mouse.position.ReadValue()));
        }

        public PaperSheet Spray(Ray ray)
        {
            if (SheetCount >= maxSheets) return null;

            Vector3 pos, up, velocity;
            if (Physics.Raycast(ray, out var hit, 50f))
            {
                // Launch from just off the surface straight at it.
                pos = hit.point + hit.normal * launchDistance;
                up = hit.normal;
                velocity = -hit.normal * launchSpeed;
            }
            else
            {
                // Missed: the sheet flutters off into the room.
                pos = ray.GetPoint(3f);
                up = -ray.direction;
                velocity = ray.direction * launchSpeed;
            }

            float size = Random.Range(sheetSizeRange.x, sheetSizeRange.y);
            var rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var sheet = BuildSheet(pos, rot, size);
            sheet.GetComponent<Rigidbody>().linearVelocity = velocity;
            SheetCount++;
            return sheet;
        }

        // Remove every sheet, stuck or loose, for a fresh wrap.
        public void Clear()
        {
            foreach (var s in FindObjectsByType<PaperSheet>()) Destroy(s.gameObject);
            SheetCount = 0;
        }

        PaperSheet BuildSheet(Vector3 pos, Quaternion rot, float size)
        {
            // Root stays unit scale so sheets glued onto sheets never shear.
            var root = new GameObject("Paper");
            root.layer = 2; // Ignore Raycast while flying or loose, so aim rays never hit sheets mid-air
            root.transform.SetPositionAndRotation(pos, rot);
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(size, 0.01f, size);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Mesh only, no collider: a primitive's own collider would linger a frame and catch aim rays.
            var visual = new GameObject("Visual", typeof(MeshFilter), typeof(MeshRenderer));
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = col.size;
            visual.GetComponent<MeshFilter>().sharedMesh = CubeMesh;
            visual.GetComponent<MeshRenderer>().sharedMaterial = paperMaterial;

            return root.AddComponent<PaperSheet>();
        }
    }
}
