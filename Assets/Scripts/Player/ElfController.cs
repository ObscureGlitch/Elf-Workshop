using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // First-person elf: WASD move, mouse look, Space jump. Click locks the pointer; Esc frees it
    // (the browser also frees it on Esc in WebGL).
    // shortcut: reads keyboard + mouse directly; split screen will give each elf its own device.
    [RequireComponent(typeof(CharacterController))]
    public class ElfController : MonoBehaviour
    {
        [SerializeField] Camera eye;
        [SerializeField] float moveSpeed = 3.5f;
        [SerializeField] float lookSensitivity = 0.12f; // degrees per pixel of mouse movement
        [SerializeField] float jumpSpeed = 4f;
        [SerializeField] float gravity = -15f;

        CharacterController body;
        float pitch, fallSpeed;

        public Camera Eye => eye;
        public bool CanMove { get; set; } = true;

        // Centre-of-screen ray, for aiming tools and picking parts.
        public Ray AimRay => eye.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        void Awake() => body = GetComponent<CharacterController>();

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                SetPointerLocked(true);
            if (kb != null && kb.escapeKey.wasPressedThisFrame) SetPointerLocked(false);

            if (CanMove && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var d = mouse.delta.ReadValue() * lookSensitivity;
                transform.Rotate(0f, d.x, 0f);
                pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
                eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 input = Vector2.zero;
            if (CanMove && kb != null)
                input = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                                    (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            var move = (transform.right * input.x + transform.forward * input.y) * moveSpeed;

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
