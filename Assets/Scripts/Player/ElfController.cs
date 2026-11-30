using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // First-person elf: WASD move, mouse look, Space jump. Click locks the pointer; Esc opens pause (NightFlow)
    // which frees it.
    // shortcut: reads keyboard + mouse directly; split screen will give each elf its own device.
    [RequireComponent(typeof(CharacterController))]
    public class ElfController : MonoBehaviour
    {
        [SerializeField] Camera eye;
        [SerializeField] float moveSpeed = 3.5f;
        [SerializeField] float sprintMultiplier = 1.6f; // hold Shift, no stamina
        [SerializeField] float lookSensitivity = 0.12f; // degrees per pixel of mouse movement
        [SerializeField] float jumpSpeed = 4f;
        [SerializeField] float gravity = -15f;
        [SerializeField] float arrowLookSpeed = 120f;   // degrees per second, arrow-key fallback look

        CharacterController body;
        float pitch, fallSpeed;

        public Camera Eye => eye;
        public bool CanMove { get; set; } = true;
        public static bool PointerLocked => Cursor.lockState == CursorLockMode.Locked;
        public bool NoSprint { get; set; }            // e.g. while pulling a tape strip
        public float SpeedScale { get; set; } = 1f;  // e.g. 0.6 while pushing the Handcart (Spec-Coop-M1 4)
        public bool Carrying { get; set; }            // holding a toy part (PartCarrier sets it; Netcode syncs it)

        // Centre-of-screen ray, for aiming tools and picking parts.
        public Ray AimRay => eye.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        void Awake() => body = GetComponent<CharacterController>();

        void OnEnable() { GameSettings.Changed += ApplySettings; ApplySettings(); }
        void OnDisable() => GameSettings.Changed -= ApplySettings;
        void ApplySettings() { if (eye) eye.fieldOfView = GameSettings.Current.fov; }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (CanMove && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) // not while a mini-game has the mouse
                SetPointerLocked(true);

            // Look: mouse when the pointer is locked. If the browser refuses the lock (itch iframes can),
            // hold middle mouse to drag-look; arrow keys always work (right click is attach / tape).
            Vector2 look = Vector2.zero;
            if (CanMove && mouse != null && (PointerLocked || mouse.middleButton.isPressed))
                look = mouse.delta.ReadValue() * (lookSensitivity * GameSettings.Current.mouseSensitivity);
            if (CanMove && kb != null)
                look += new Vector2((kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0),
                                    (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0)) * (arrowLookSpeed * Time.deltaTime);
            if (GameSettings.Current.invertY) look.y = -look.y;
            if (look != Vector2.zero)
            {
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 input = Vector2.zero;
            if (CanMove && kb != null)
                input = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                                    (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            bool sprint = !NoSprint && kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
            var move = (transform.right * input.x + transform.forward * input.y) * (moveSpeed * SpeedScale * (sprint ? sprintMultiplier : 1f));

            if (body.isGrounded)
            {
                fallSpeed = -1f;
                if (CanMove && kb != null && kb.spaceKey.wasPressedThisFrame) fallSpeed = jumpSpeed;
            }
            fallSpeed += gravity * Time.deltaTime;
            body.Move((move + Vector3.up * fallSpeed) * Time.deltaTime);
        }

        public static void SetPointerLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // Spawn hook: NightFlow puts the elf here at the start of each turn (split screen: one call per elf).
        public void Teleport(Vector3 position, float yaw, float lookDown = 20f)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            pitch = lookDown;
            eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            fallSpeed = 0f;
        }
    }
}
