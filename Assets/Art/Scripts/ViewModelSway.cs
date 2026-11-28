using UnityEngine;

namespace ElfWorkshop
{
    // Put on a VM_* root that is parented to the first-person camera. Visual only, no allocations.
    // Turning makes the hands lag a little behind the look; walking adds a gentle bob. Both ride a spring.
    public class ViewModelSway : MonoBehaviour
    {
        [SerializeField] float turnSway = 0.06f;      // degrees of lag per degree/second of look speed
        [SerializeField] float maxSway = 5f;          // degrees
        [SerializeField] float bobHeight = 0.012f;    // metres at full walk speed
        [SerializeField] float bobRate = 9f;          // radians per second at full walk speed
        [SerializeField] float walkSpeed = 3f;        // m/s that counts as full walk speed
        [SerializeField] float stiffness = 12f;       // how fast it springs back

        // Juice.Kick: a tiny dip-and-push of the hands on big moments (snap, landing). Decays in ~0.15 s.
        static float kick;
        public static void Kick(float amount) => kick = Mathf.Min(1f, kick + amount);

        Vector3 basePos;
        Quaternion baseRot;
        Quaternion lastCamRot;
        Vector3 lastCamPos;
        Vector2 sway;      // pitch, yaw lag (degrees)
        float bobPhase;
        float bobAmount;

        void OnEnable()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            var cam = transform.parent;
            if (cam) { lastCamRot = cam.rotation; lastCamPos = cam.position; }
        }

        void LateUpdate()
        {
            var cam = transform.parent;
            float dt = Time.deltaTime;
            if (!cam || dt <= 0f) return;

            // Look speed in degrees/second, as yaw and pitch of the rotation since last frame.
            var delta = Quaternion.Inverse(lastCamRot) * cam.rotation;
            var e = delta.eulerAngles;
            float pitch = Mathf.DeltaAngle(0f, e.x) / dt, yaw = Mathf.DeltaAngle(0f, e.y) / dt;
            var target = new Vector2(Mathf.Clamp(-pitch * turnSway, -maxSway, maxSway), Mathf.Clamp(-yaw * turnSway, -maxSway, maxSway));
            float k = 1f - Mathf.Exp(-stiffness * dt);
            sway = Vector2.Lerp(sway, target, k);

            // Bob from horizontal camera speed.
            var v = (cam.position - lastCamPos) / dt;
            float speed01 = Mathf.Clamp01(new Vector2(v.x, v.z).magnitude / walkSpeed);
            bobAmount = Mathf.Lerp(bobAmount, speed01, k);
            bobPhase += bobRate * speed01 * dt;
            var bob = new Vector3(Mathf.Cos(bobPhase) * bobHeight * 0.5f, -Mathf.Abs(Mathf.Sin(bobPhase)) * bobHeight, 0f) * bobAmount;

            kick *= Mathf.Exp(-20f * dt);
            transform.localPosition = basePos + bob + new Vector3(0f, -0.012f, -0.018f) * kick;
            transform.localRotation = baseRot * Quaternion.Euler(sway.x + 4f * kick, sway.y, sway.y * 0.3f);
            lastCamRot = cam.rotation;
            lastCamPos = cam.position;
        }
    }
}
