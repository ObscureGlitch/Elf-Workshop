using UnityEngine;

namespace ElfWorkshop
{
    // Put on an empty "Tools" object under the first-person camera (zero local transform), with the VM_* prefabs as children.
    //   tools.Show(ViewModelTools.Tool.Tape);   // quick dip down, swap, come back up
    //   tools.Fire();                            // sprayer: recoil kick. tape: pull-and-rip flick
    // Procedural motion on this object only (ViewModelSway on the children still adds turn sway). No allocations.
    public class ViewModelTools : MonoBehaviour
    {
        public enum Tool { Hands, Spray, Tape }

        [SerializeField] GameObject hands, spray, tape;
        [SerializeField] float swapSeconds = 0.22f;
        [SerializeField] float fireSeconds = 0.18f;

        public Tool Current { get; private set; } = Tool.Spray;
        Tool pending;
        float swapT = -1f, fireT = -1f;
        Vector3 basePos;
        Quaternion baseRot;

        void Awake()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            Apply(Current);
        }

        public void Show(Tool t)
        {
            if (t == Current && swapT < 0f) return;
            pending = t;
            swapT = 0f;
        }

        public void Fire()
        {
            fireT = 0f;
            Sfx.Play(Current == Tool.Tape ? "sfx_tape_rip" : "sfx_crinkle", null, Current == Tool.Tape ? 0.9f : 0.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 pos = basePos;
            Quaternion rot = baseRot;

            if (swapT >= 0f)
            {
                swapT += dt;
                float x = swapT / swapSeconds;
                if (x >= 0.5f && Current != pending) Apply(pending);       // swap at the bottom of the dip
                float dip = Mathf.Sin(Mathf.Clamp01(x) * Mathf.PI);       // down, then back up
                pos += new Vector3(0f, -0.18f * dip, 0f);
                rot *= Quaternion.Euler(25f * dip, 0f, 0f);
                if (x >= 1f) swapT = -1f;
            }

            if (fireT >= 0f)
            {
                fireT += dt;
                float x = Mathf.Clamp01(fireT / fireSeconds);
                float k = Mathf.Sin(x * Mathf.PI) * (1f - x * 0.5f);         // quick out, ease back
                if (Current == Tool.Tape)
                {
                    pos += new Vector3(0.05f * k, -0.03f * k, -0.04f * k);  // pull the strip out to the side...
                    rot *= Quaternion.Euler(0f, 0f, -22f * k);              // ...and flick the wrist to rip it
                }
                else
                {
                    pos += new Vector3(0f, 0.01f * k, -0.06f * k);          // sprayer recoil
                    rot *= Quaternion.Euler(-10f * k, 0f, 0f);
                }
                if (x >= 1f) fireT = -1f;
            }

            transform.localPosition = pos;
            transform.localRotation = rot;
        }

        void Apply(Tool t)
        {
            Current = t;
            if (hands) hands.SetActive(t == Tool.Hands);
            if (spray) spray.SetActive(t == Tool.Spray);
            if (tape) tape.SetActive(t == Tool.Tape);
        }
    }
}
