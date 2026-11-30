using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // The wrap phase at the bench (vault/Design/Wrapping.md), replacing the paper gun:
    //   - one sheet lies under the toy with four flaps; left click a flap to fold it up and over (again to unfold)
    //   - T / right click equips the tape roller: hold left click where the strip starts, drag across the gift,
    //     release to cut (min 0.1 m, auto-cut at 0.6 m, right click cancels a strip, 12 strips max).
    //     Tape holds the flaps it crosses, so taped flaps survive Santa's shake.
    public class WrapStation : MonoBehaviour
    {
        [SerializeField] Material paperMaterial;
        [SerializeField] Material tapeMaterial;
        [SerializeField] ViewModelTools tools;
        [SerializeField] float benchTop = 0.6f;
        [SerializeField] float reach = 3f;
        [SerializeField] GameObject clampPrefab;        // Game art: Coop/Clamp (empty = grey cube)
        [SerializeField] Material springyDecal;         // Game art: M_SpringyFlap sticker over a springy flap until it is pinned
        const float MinTape = 0.1f, TapeStep = 0.02f, TapeBoost = 0.5f;

        // Shop upgrades (Shop.cs): NightFlow sets these each round.
        public float SheetScale { get; set; } = 1f;   // Big Roll: longer flaps
        public float MaxTape { get; set; } = 0.6f;    // Tape Gun: longer strips...
        public int MaxStrips { get; set; } = 12;      // ...and more of them
        public bool ShowWeakSpots { get; set; }       // Stress Scanner: weak folded flaps glow red
        const float WeakGlue = 0.8f;                   // untaped flaps (0.35-0.75) are weak; one strip of tape fixes it
        MaterialPropertyBlock tint;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly List<PaperFlap> flaps = new List<PaperFlap>();
        readonly List<TapeStrip> strips = new List<TapeStrip>();
        Transform toy;
        Collider[] toyParts;
        bool taping;
        TapeStrip drawing;
        Vector3 startPoint, startNormal;
        readonly List<Vector3> pts = new List<Vector3>(), nrm = new List<Vector3>();

        // Co-op hooks (vault/Tech/Net-Coop-M1.md, Job 2): flap id = index in Flaps (0..3, stable for the round).
        public IReadOnlyList<PaperFlap> Flaps => flaps;
        public event Action<int, bool> FlapToggled;   // (flapId, folding up?) on the click, before the 0.3 s fold
        public event Action<int> FlapTaped;           // a cut strip crossed this folded flap
        public event Action<int> FlapPinned;          // a springy flap was taped while held: it stays down (helper bonus)

        // Springy flaps (Spec-Coop-M1 Job 2). Netcode answers IsFlapHeld(flapId, cutTime) from the host's hold times
        // (held at any moment within 0.5 s of the cut); Clock gives cutTime on its timeline (null = Time.timeAsDouble).
        public Func<int, double, bool> IsFlapHeld;
        public Func<double> Clock;
        public int ClampsLeft { get; set; }           // Clamp (shop): E on a springy flap holds it for you
        public int PinnedSpringy { get { int n = 0; foreach (var f in flaps) if (f && f.Springy && f.Pinned) n++; return n; } }
        public bool UsedInteract { get; private set; } // this frame's E went to a clamp, not to picking the gift up
        const float HeldTolerance = 0.5f, SpringPop = 2f;
        int wastedStrips;

        // NightFlow, after Begin: which flaps are springy this round (bit i = flap i).
        public void MakeSpringy(int mask)
        {
            foreach (var f in flaps) if (f) f.Springy = (mask >> f.Id & 1) != 0;
        }

        // Before the gift is judged: springy flaps that were not pinned do not hold (they spring open).
        public void ReleaseSpringy()
        {
            foreach (var f in flaps) if (f) Sticker(f, false);   // the gift leaves the bench: no stickers on it
            foreach (var f in flaps) if (f && f.Springy && !f.Pinned && f.Folded) f.SpringOpen(true);
        }

        public bool TapeEquipped => taping;
        public bool PullingTape => drawing;

        // Demo menu: fold every flap and tape it down.
        public void DemoWrapAll() { foreach (var f in flaps) if (f) { if (!f.Folded) { f.Toggle(); FlapToggled?.Invoke(f.Id, true); } f.Reinforce(1f); } }
        public int Pieces { get { int n = strips.Count; foreach (var f in flaps) if (f && f.Folded) n++; return n; } }
        public int FlapsFolded { get { int n = 0; foreach (var f in flaps) if (f && f.Folded) n++; return n; } }
        public int FlapCount => flaps.Count;
        public int TapeLeft => MaxStrips - strips.Count - wastedStrips;

        // Lay the sheet under the finished (or half-built) toy: four flaps hinged at its footprint.
        public void Begin(Transform toyRoot)
        {
            End();
            flaps.Clear(); strips.Clear(); wastedStrips = 0;
            toy = toyRoot;
            var list = new List<Collider>();
            foreach (var c in toy.GetComponentsInChildren<Collider>()) if (c.GetComponent<IWrapPiece>() == null) list.Add(c);
            toyParts = list.ToArray();
            // Nothing built? Still give a small sheet to wrap (the build penalty already applies).
            var b = toyParts.Length > 0 ? toyParts[0].bounds : new Bounds(toy.position + Vector3.up * 0.15f, Vector3.one * 0.3f);
            foreach (var c in toyParts) b.Encapsulate(c.bounds);
            const float margin = 0.03f;
            float height = b.max.y - benchTop + 0.01f;
            var centre = new Vector3(b.center.x, benchTop + 0.002f, b.center.z);
            var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            for (int i = 0; i < 4; i++)
            {
                var u = dirs[i];
                float along = Mathf.Abs(Vector3.Dot(b.extents, u)) + margin;                     // centre -> edge
                float across = Mathf.Abs(Vector3.Dot(b.extents, Vector3.Cross(Vector3.up, u))) * 2f + margin * 2f + 0.04f;
                var flap = new GameObject("Flap", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<PaperFlap>();
                flap.Build(toy, centre + u * along, u, across, (height + along + 0.03f) * SheetScale, height, i, paperMaterial);
                flaps.Add(flap);
            }
            Sfx.Play("sfx_crinkle", centre, 0.7f);
        }

        public void End()
        {
            if (drawing) Destroy(drawing.gameObject);
            drawing = null;
            SetTaping(false);
            foreach (var f in flaps) if (f) Sticker(f, false);   // carried or handed off: Tint() stops, so don't leave a frozen sticker
        }

        void SetTaping(bool on)
        {
            taping = on;
            if (tools) tools.Show(on ? ViewModelTools.Tool.Tape : ViewModelTools.Tool.Hands);
        }

        // Called every frame of the wrap phase. Returns the crosshair prompt (or null).
        public string Tick(Ray aim)
        {
            Tint();
            UsedInteract = false;
            var mouse = Mouse.current; var kb = Keyboard.current;
            bool toggle = Controls.Tape.WasPressedThisFrame() || (mouse != null && mouse.rightButton.wasPressedThisFrame && !drawing);
            if (toggle) SetTaping(!taping);
            bool down = Controls.Fold.WasPressedThisFrame() && ElfController.PointerLocked;
            bool held = Controls.Fold.IsPressed();

            if (!taping)
            {
                var flap = LookedAtFlap(aim);
                if (flap && down && !flap.Busy && !flap.Clamp) { flap.Toggle(); FlapToggled?.Invoke(flap.Id, !flap.Folded); }
                bool clampable = flap && flap.Springy && flap.Folded && !flap.Pinned && !flap.Clamp && ClampsLeft > 0;
                if (clampable && Controls.Interact.WasPressedThisFrame()) { PutClamp(flap); UsedInteract = true; }
                if (flap && flap.Springy && !flap.Pinned)
                    return flap.Clamp ? "clamped: tape across it" : !flap.Folded ? $"<b>[{Controls.Key(Controls.Fold)}]</b> fold (springy: needs holding while taped)"
                         : clampable ? $"<b>[{Controls.Key(Controls.Interact)}]</b> clamp it down   ·   springy flap" : "springy: a teammate holds it (E) while you tape";
                return flap ? (flap.Folded ? $"<b>[{Controls.Key(Controls.Fold)}]</b> unfold" : $"<b>[{Controls.Key(Controls.Fold)}]</b> fold this flap") : null;
            }

            // Tape roller.
            if (drawing)
            {
                if (mouse != null && mouse.rightButton.wasPressedThisFrame) { Destroy(drawing.gameObject); drawing = null; return "cancelled"; }
                if (Physics.Raycast(aim, out var hit, reach) && hit.collider.transform.IsChildOf(toy)) Stretch(hit.point);
                if (!held || drawing.Length >= MaxTape) Cut();
                return $"pulling tape   {drawing?.Length ?? 0f:0.00} m";
            }
            if (strips.Count >= MaxStrips) return "out of tape!";
            if (Physics.Raycast(aim, out var h, reach) && h.collider.transform.IsChildOf(toy))
            {
                if (down)
                {
                    startPoint = h.point; startNormal = h.normal;
                    drawing = new GameObject("Tape", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<TapeStrip>();
                    drawing.transform.SetParent(toy, false);
                    drawing.Init(tapeMaterial ? tapeMaterial : paperMaterial);
                    Stretch(h.point);
                    if (tools) tools.Fire();
                }
                return $"<b>[Hold {Controls.Key(Controls.Fold)}]</b> pull tape across";
            }
            return null;
        }

        // A straight pull from the start point to the crosshair, pressed onto the surface along the way.
        void Stretch(Vector3 end)
        {
            var span = end - startPoint;
            float len = Mathf.Min(span.magnitude, MaxTape);
            var dir = span.sqrMagnitude > 1e-6f ? span.normalized : Vector3.zero;
            pts.Clear(); nrm.Clear();
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / TapeStep));
            var cols = toy.GetComponentsInChildren<Collider>(); // once per stretch, not per step
            for (int i = 0; i <= steps; i++)
            {
                var p = startPoint + dir * (len * i / steps);
                var n = startNormal;
                var ray = new Ray(p + n * 0.15f, -n);
                float best = 0.4f; Vector3 q = p; Vector3 qn = n;
                foreach (var c in cols)
                    if (c.Raycast(ray, out var hit, best)) { best = hit.distance; q = hit.point; qn = hit.normal; }
                pts.Add(q + qn * 0.004f); nrm.Add(qn);
            }
            drawing.Set(pts, nrm);
        }

        void Cut()
        {
            var strip = drawing; drawing = null;
            if (strip.Length < MinTape) { Destroy(strip.gameObject); return; }
            strips.Add(strip);
            Sfx.Play("sfx_tape_rip", strip.Points[strip.Points.Count - 1]);
            Juice.TapeCut(strip.Points[strip.Points.Count - 1]);
            if (tools) tools.Fire();
            // Hold down every folded flap the strip crosses.
            double cutTime = Clock != null ? Clock() : Time.timeAsDouble;
            foreach (var f in flaps)
            {
                if (!f || !f.Folded) continue;
                foreach (var p in strip.Points)
                    if (f.IsNear(p, 0.04f))
                    {
                        f.Reinforce(TapeBoost); FlapTaped?.Invoke(f.Id);
                        if (f.Springy && !f.Pinned) StartCoroutine(SpringCheck(f, strip, cutTime));
                        break;
                    }
            }
        }

        // Pinned if clamped, or held within 0.5 s of the cut; otherwise it pops 2 s after the cut and the strip is wasted.
        System.Collections.IEnumerator SpringCheck(PaperFlap f, TapeStrip strip, double cutTime)
        {
            if (f.Clamp) { Pin(f); yield break; }
            yield return new WaitForSeconds(HeldTolerance);
            if (f && IsFlapHeld != null && IsFlapHeld(f.Id, cutTime)) { Pin(f); yield break; }
            yield return new WaitForSeconds(SpringPop - HeldTolerance);
            if (!f || f.Pinned) yield break;
            f.SpringOpen();
            if (strip && strips.Remove(strip)) { wastedStrips++; Destroy(strip.gameObject); }
        }

        void Pin(PaperFlap f)
        {
            if (f.Pinned) return;
            f.Pinned = true;
            if (f.Clamp) { Destroy(f.Clamp); f.Clamp = null; } // the clamp comes off once it is taped
            Sfx.Play("sfx_pop", f.Centre, 0.6f);
            FlapPinned?.Invoke(f.Id);
        }

        void PutClamp(PaperFlap f)
        {
            ClampsLeft--;
            var c = clampPrefab ? Instantiate(clampPrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!clampPrefab) { Destroy(c.GetComponent<Collider>()); c.transform.localScale = Vector3.one * 0.05f; }
            c.name = "Clamp"; c.transform.SetParent(f.transform.parent, true);
            c.transform.position = f.Centre;
            f.Clamp = c;
            Sfx.Play("sfx_pop", f.Centre, 0.8f);
        }

        // Weak flaps glow red (Stress Scanner); springy flaps are blue until pinned (stand-in for the spring decal).
        void Tint()
        {
            tint ??= new MaterialPropertyBlock();
            foreach (var f in flaps)
            {
                if (!f) continue;
                var r = f.GetComponent<Renderer>();
                bool weak = ShowWeakSpots && f.Folded && f.Glue < WeakGlue;
                bool springy = f.Springy && !f.Pinned;
                Sticker(f, springy);
                if (!weak && !springy) { r.SetPropertyBlock(null); continue; } // the paper material's own colour
                r.GetPropertyBlock(tint);
                tint.SetColor(BaseColorId, weak ? new Color(1f, 0.55f, 0.55f) : new Color(0.6f, 0.8f, 1f));
                r.SetPropertyBlock(tint);
            }
        }

        // The springy-flap sticker: a small card hovering over the flap, turned to face the camera.
        void Sticker(PaperFlap f, bool on)
        {
            var d = f.transform.Find("Springy");
            if (!d && on && springyDecal)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "Springy"; q.GetComponent<Renderer>().sharedMaterial = springyDecal;
                d = q.transform; d.SetParent(f.transform, false); d.localScale = Vector3.one * 0.16f;
            }
            if (!d) return;
            d.gameObject.SetActive(on);
            if (!on) return;
            d.position = f.Centre + Vector3.up * 0.04f;
            var cam = ViewCamera.Get();
            if (!cam) return;
            var to = cam.transform.position - d.position;
            d.position += to.normalized * 0.08f;   // a little toward the viewer, so a clamp or the toy doesn't hide it
            d.rotation = Quaternion.LookRotation(-to);
        }

        PaperFlap LookedAtFlap(Ray aim)
        {
            if (!Physics.Raycast(aim, out var hit, reach)) return null;
            var f = hit.collider.GetComponent<PaperFlap>();
            return f && flaps.Contains(f) ? f : null;
        }
    }
}
