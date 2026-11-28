using UnityEngine;

namespace ElfWorkshop
{
    // A conveyor surface: a kinematic box that carries whatever rests on it along its forward (+Z) axis.
    // Classic trick: each physics step it jumps back and MovePositions forward, so friction drags
    // the riders along while the belt itself never actually moves.
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class ConveyorBelt : MonoBehaviour
    {
        [SerializeField] float speed = 0.6f; // metres per second
        [SerializeField] BeltScroll scroller;   // Game art's belt surface: its speed is the visible scroll

        public bool Running { get; set; } = true;
        public void SetScroller(BeltScroll s) => scroller = s;

        // Point on the belt's centre line nearest to p, at belt-top height, clamped inside the belt.
        public Vector3 OnBelt(Vector3 p, float inset = 0.3f)
        {
            var box = GetComponent<BoxCollider>();
            var local = transform.InverseTransformPoint(p);
            float half = box.size.z * 0.5f - inset / Mathf.Max(0.01f, transform.lossyScale.z);
            local = new Vector3(box.center.x, box.center.y + box.size.y * 0.5f, Mathf.Clamp(local.z, box.center.z - half, box.center.z + half));
            return transform.TransformPoint(local);
        }

        Rigidbody body;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None; // it never really moves
        }

        void FixedUpdate()
        {
            if (!Running) return;
            var home = body.position;
            body.position = home - transform.forward * (speed * Time.fixedDeltaTime);
            body.MovePosition(home);
        }

        void Update()
        {
            if (scroller) scroller.speed = Running ? speed : 0f; // a jammed belt visibly stops
        }
    }
}
