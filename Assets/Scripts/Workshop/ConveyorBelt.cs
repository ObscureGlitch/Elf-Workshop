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
