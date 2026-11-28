using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // The elf's wrapping gun, aimed at the crosshair (screen centre):
    //   hold left click            -> paper sheets that flutter over and fold onto the toy
    //   right click or T             -> tape strips that wrap across the paper and reinforce it
    // shortcut: mouse/keyboard only; a gamepad would call Spray() with its own ray.
    public class WrapTool : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] Material paperMaterial;
        [SerializeField] Material tapeMaterial;
        [SerializeField] ViewModelTools tools;              // Game art's view-models: swap + recoil, plays the shot sound
        [SerializeField] float sprayInterval = 0.16f;
        [SerializeField] float tapeInterval = 0.3f;
        [SerializeField] float launchDistance = 0.35f;
        [SerializeField] float launchSpeed = 2.2f;          // slow enough to see the flutter
        [SerializeField] Vector2 paperSize = new Vector2(0.22f, 0.34f);
        [SerializeField] Vector2 tapeSize = new Vector2(0.05f, 0.32f); // width, length
        // shortcut: one hard cap per wrap keeps WebGL physics cheap; raise it after profiling a web build.
        [SerializeField] int maxSheets = 150;

        readonly List<PaperSheet> sheets = new List<PaperSheet>();
        public int SheetCount { get; private set; } // pieces used this wrap (the cap counts these)
        float nextPaper, nextTape;

        public void SetCamera(Camera c) => cam = c;

        void Update()
        {
            if (cam == null) return;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var aim = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (mouse != null && mouse.leftButton.isPressed && Time.time >= nextPaper)
            {
                nextPaper = Time.time + sprayInterval;
                Spray(aim, false);
            }
            bool tapeHeld = (kb != null && kb.tKey.isPressed) || (mouse != null && mouse.rightButton.isPressed);
            if (tapeHeld && Time.time >= nextTape)
            {
                nextTape = Time.time + tapeInterval;
                Spray(aim, true);
            }
        }

        public PaperSheet Spray(Ray ray, bool tape = false)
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
                // Missed: the sheet flutters off into the room (and expires).
                pos = ray.GetPoint(1.5f);
                up = -ray.direction;
                velocity = ray.direction * launchSpeed;
            }

            float w = tape ? tapeSize.x : Random.Range(paperSize.x, paperSize.y);
            float l = tape ? tapeSize.y : Random.Range(paperSize.x, paperSize.y);
            var rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            // Root stays unit scale so sheets glued onto sheets never shear.
            var root = new GameObject(tape ? "Tape" : "Paper");
            root.layer = 2; // Ignore Raycast while flying or loose, so aim rays never hit sheets mid-air
            root.transform.SetPositionAndRotation(pos, rot);
            var sheet = root.AddComponent<PaperSheet>();
            sheet.Init(w, l, tape && tapeMaterial ? tapeMaterial : paperMaterial, tape);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; // cheaper than ContinuousDynamic on WebGL
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = velocity;

            if (tools) { tools.Show(tape ? ViewModelTools.Tool.Tape : ViewModelTools.Tool.Spray); tools.Fire(); }
            sheets.Add(sheet);
            SheetCount++;
            return sheet;
        }

        // Remove this tool's sheets, stuck or loose, for a fresh wrap.
        public void Clear()
        {
            foreach (var s in sheets) if (s) Destroy(s.gameObject);
            sheets.Clear();
            SheetCount = 0;
        }
    }
}
