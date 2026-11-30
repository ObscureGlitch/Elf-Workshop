using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities; // onAnyButtonPress.Call

namespace ElfWorkshop
{
    // Keycap chip on a button (vault/Design/UI.md §3): shows the key for the device the player last used,
    // e.g. "Esc" on keyboard and "Start" on a gamepad. One shared listener for all keycaps; no per-frame work.
    public class KeyGlyph : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] string keyboard = "Esc", gamepad = "Start";

        static bool usingGamepad;
        static event Action Changed;
        static IDisposable listener;

        void OnEnable()
        {
            listener ??= InputSystem.onAnyButtonPress.Call(c =>
            {
                bool pad = c.device is Gamepad;
                if (pad == usingGamepad) return;
                usingGamepad = pad; Changed?.Invoke();
            });
            Changed += Show; Show();
        }

        void OnDisable() => Changed -= Show;

        void Show() { if (label) label.text = usingGamepad ? gamepad : keyboard; }
    }
}
