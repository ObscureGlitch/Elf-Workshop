using UnityEngine;

namespace ElfWorkshop
{
    // Carry a toy part on a soft spring: it floats to wherever the crosshair points on a surface (up to
    // `aimReach` away, hovering just above it), or in front of the elf when aiming at nothing. Aim at the
    // glowing ghost on the bench and the part drifts over to it. It lags, swings and bumps into things.
    public class PartCarrier : MonoBehaviour
    {
        [SerializeField] ElfController elf;
        [SerializeField] float holdDistance = 0.75f;
        [SerializeField] float holdDrop = 0.15f;   // when aiming at nothing: a little below the crosshair
        [SerializeField] float aimReach = 2.2f;    // aim at a surface this close and the part hovers there
        [SerializeField] float hover = 0.1f;
        [SerializeField] float stiffness = 14f;    // how hard the spring pulls (per second)
        [SerializeField] float maxSpeed = 6f;

        public Rigidbody Held { get; private set; }
        int heldLayer;

        public void Grab(Rigidbody rb)
        {
            Drop();
            Held = rb;
            heldLayer = rb.gameObject.layer;
            rb.gameObject.layer = 2; // ignore aim rays while held, so we aim past it
            rb.useGravity = false;
            rb.linearDamping = 4f;
            rb.angularDamping = 6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            elf.Carrying = true;
            Sfx.Play("sfx_pop", rb.position, 0.6f);
        }

        public void Drop()
        {
            if (!Held) return;
            Held.gameObject.layer = heldLayer;
            Held.useGravity = true;
            Held.linearDamping = 0.1f;
            Held.angularDamping = 0.5f;
            Held = null;
            elf.Carrying = false;
        }

        // Let go without gravity changes: the part is being placed into the toy.
        public void Release()
        {
            if (Held) Held.gameObject.layer = heldLayer;
            Held = null;
            elf.Carrying = false;
        }

        // Where the part is heading right now.
        public Vector3 Target
        {
            get
            {
                var aim = elf.AimRay;
                if (Physics.Raycast(aim, out var hit, aimReach)) return hit.point + hit.normal * hover;
                var eye = elf.Eye.transform;
                return eye.position + eye.forward * holdDistance - Vector3.up * holdDrop;
            }
        }

        void FixedUpdate()
        {
            if (!Held) return;
            var v = (Target - Held.position) * stiffness;
            Held.linearVelocity = Vector3.ClampMagnitude(v, maxSpeed);
        }
    }
}
