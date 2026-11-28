using UnityEngine;

namespace ElfWorkshop
{
    // A flying sheet of gift paper. On first touch with the toy (or paper already stuck to it)
    // it slaps flat onto the surface and becomes part of the toy. Sticking onto another sheet
    // parents to that sheet, so ripping one off later takes everything glued on top with it.
    // No RequireComponent(Rigidbody): sticking removes it, and Unity refuses to remove a required component.
    [RequireComponent(typeof(BoxCollider))]
    public class PaperSheet : MonoBehaviour
    {
        // Glue on bare toy is strongest; every layer of paper-on-paper holds a bit less.
        // Tuned with GiftJudge's forces: paper on bare toy always holds; piles from ~2-3 deep start to
        // rip, taking their stack with them, so neat beats spam (Critique G1).
        const float MinGlue = 0.6f, MaxGlue = 1.2f, LayerFalloff = 0.85f;
        const float LooseLifetime = 3f; // missed or ripped sheets vanish after this, keeping WebGL physics light

        public bool Stuck { get; private set; }
        public bool Torn { get; private set; }  // ripped off by the shake test; never re-sticks
        public int Depth { get; private set; }  // 0 = on the toy, 1 = on a sheet on the toy, ...
        public float Glue { get; private set; } // the shake test rips the sheet off when its force beats this

        void Start() => Invoke(nameof(ExpireIfLoose), LooseLifetime);
        void ExpireIfLoose() { if (!Stuck) Destroy(gameObject); }

        void OnCollisionEnter(Collision c)
        {
            if (Stuck || Torn) return;

            var hitSheet = c.collider.GetComponent<PaperSheet>();
            bool ontoPaper = hitSheet != null && hitSheet.Stuck;
            var toy = c.collider.GetComponentInParent<Wrappable>();
            if (!ontoPaper && toy == null) return;

            var contact = c.GetContact(0); // normal points from the surface toward this sheet
            float halfThickness = GetComponent<BoxCollider>().size.y * 0.5f;
            transform.rotation = Quaternion.FromToRotation(transform.up, contact.normal) * transform.rotation;
            transform.position = contact.point + contact.normal * halfThickness;

            // Becomes part of the toy's compound collider: no joint jitter, cheap on WebGL.
            Destroy(GetComponent<Rigidbody>());
            // Parent to the toy root, not the part: toy parts are scaled non-uniformly and would shear the sheet.
            transform.SetParent(ontoPaper ? hitSheet.transform : toy.transform, true);
            gameObject.layer = 0; // now aimable, so players can paper over paper
            Depth = ontoPaper ? hitSheet.Depth + 1 : 0;
            Glue = Random.Range(MinGlue, MaxGlue) * Mathf.Pow(LayerFalloff, Depth);
            Stuck = true;
            Juice.SheetLanded(transform.GetChild(0), c.relativeVelocity.magnitude); // crinkle + squash on the visual
        }

        // Rip off the toy. Sheets glued on top of this one stay parented and fly off with it.
        public void Detach(Vector3 velocity)
        {
            if (!Stuck) return;
            Stuck = false;
            Torn = true;
            transform.SetParent(null, true);
            gameObject.layer = 2;
            int stack = GetComponentsInChildren<PaperSheet>().Length; // this sheet + everything glued on it
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.02f * stack;
            // Calm, smooth flight: no depenetration pops out of the toy, damped tumble.
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.maxDepenetrationVelocity = 1f;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 1f;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 4f;
            Invoke(nameof(ExpireIfLoose), LooseLifetime);
            Juice.Ripped(transform.position, stack);
        }
    }
}
