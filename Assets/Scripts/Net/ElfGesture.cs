using UnityEngine;

namespace ElfWorkshop
{
    // Procedural arm gestures on Game art's static elf (no rig): swings the "Arm R" / "Arm L" transforms
    // (mitten and thumb are children) for ~1.5 s. 1 wave, 2 point, 3 thumbs-up, 4 facepalm.
    public class ElfGesture : MonoBehaviour
    {
        public const float Duration = 1.5f;
        const float Blend = 0.2f; // seconds to raise / lower the arm

        Transform right, left;
        Quaternion rightRest, leftRest;
        float sideSign = 1f; // which way "Arm R" sits along the elf's local x
        int gesture;
        float started = -10f, carryWeight;
        public bool Carrying { get; set; } // the player holds a toy part

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (t.name == "Arm R") right = t;
                else if (t.name == "Arm L") left = t;
            }
            if (right) { rightRest = right.localRotation; sideSign = Mathf.Sign(transform.InverseTransformPoint(right.position).x); if (sideSign == 0f) sideSign = 1f; }
            if (left) leftRest = left.localRotation;
        }

        public void Play(int id)
        {
            gesture = id;
            started = Time.time;
        }

        void LateUpdate()
        {
            if (!right) return;
            float t = Time.time - started;
            right.localRotation = rightRest;
            if (left) left.localRotation = leftRest;
            carryWeight = Mathf.MoveTowards(carryWeight, Carrying ? 1f : 0f, Time.deltaTime / Blend);
            if (gesture == 0 || t > Duration)
            {
                // Holding a part: both mittens out front.
                if (carryWeight <= 0f) return;
                var hold = Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(-60f, Vector3.right), carryWeight);
                Apply(right, hold);
                if (left) Apply(left, hold);
                return;
            }
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / Blend, (Duration - t) / Blend));

            // Angles are in the elf's own frame (+Z forward). The arm hangs down; about Z swings it out sideways,
            // about -X swings it forward.
            Quaternion pose = gesture switch
            {
                1 => Quaternion.AngleAxis(sideSign * (110f + 20f * Mathf.Sin(t * 14f)), Vector3.forward),                 // wave beside the head (110°: higher hides the mitten behind the chibi head)
                2 => Quaternion.AngleAxis(-90f, Vector3.right),                                                              // point ahead
                3 => Quaternion.AngleAxis(-70f + 8f * Mathf.Sin(t * 12f), Vector3.right),                                   // thumbs-up pump
                4 => Quaternion.AngleAxis(-sideSign * 35f, Vector3.forward) * Quaternion.AngleAxis(-150f, Vector3.right),   // hand to face
                _ => Quaternion.identity,
            };
            Apply(right, Quaternion.Slerp(Quaternion.identity, pose, w));
            if (gesture == 1 && left) Apply(left, Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(-sideSign * 20f, Vector3.forward), w)); // little counter-swing
        }

        // Rotate an arm about axes of the elf root, on top of its rest pose.
        void Apply(Transform arm, Quaternion inRoot)
        {
            var root = transform.rotation;
            arm.rotation = root * inRoot * Quaternion.Inverse(root) * arm.rotation;
        }
    }
}
