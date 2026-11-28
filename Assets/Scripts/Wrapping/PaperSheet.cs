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
        public bool Stuck { get; private set; }
        public int Depth { get; private set; } // 0 = on the toy, 1 = on a sheet on the toy, ...

        void OnCollisionEnter(Collision c)
        {
            if (Stuck) return;

            var hitSheet = c.collider.GetComponent<PaperSheet>();
            bool ontoPaper = hitSheet != null && hitSheet.Stuck;
            if (!ontoPaper && c.collider.GetComponentInParent<Wrappable>() == null) return;

            var contact = c.GetContact(0); // normal points from the surface toward this sheet
            float halfThickness = GetComponent<BoxCollider>().size.y * 0.5f;
            transform.rotation = Quaternion.FromToRotation(transform.up, contact.normal) * transform.rotation;
            transform.position = contact.point + contact.normal * halfThickness;

            // Becomes part of the toy's compound collider: no joint jitter, cheap on WebGL.
            Destroy(GetComponent<Rigidbody>());
            transform.SetParent(c.collider.transform, true);
            gameObject.layer = 0; // now aimable, so players can paper over paper
            Depth = ontoPaper ? hitSheet.Depth + 1 : 0;
            Stuck = true;
        }
    }
}
