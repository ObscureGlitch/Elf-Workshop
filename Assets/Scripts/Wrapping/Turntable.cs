using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Spins the toy so its back can be wrapped too; Santa checks coverage from every side.
    // shortcut: Q/E on the keyboard; move to per-elf input with local multiplayer.
    [RequireComponent(typeof(Rigidbody))]
    public class Turntable : MonoBehaviour
    {
        [SerializeField] GiftJudge judge;
        [SerializeField] float degreesPerSecond = 120f;

        Rigidbody body;

        void Awake() => body = GetComponent<Rigidbody>();

        public void Init(GiftJudge giftJudge) => judge = giftJudge;

        void FixedUpdate()
        {
            var kb = Keyboard.current;
            if (kb == null || (judge && judge.Judging)) return;
            float dir = (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);
            if (dir != 0f) Spin(dir * degreesPerSecond * Time.fixedDeltaTime);
        }

        public void Spin(float degrees) => body.MoveRotation(Quaternion.Euler(0f, degrees, 0f) * body.rotation);
    }
}
