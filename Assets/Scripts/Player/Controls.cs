using System;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Rebindable gameplay keys (UI.md "Controls"): one Input System action map built in code, overrides saved as JSON in
    // GameSettings.bindings. Menus, text entry, mouse look and the demo menu keep their fixed keys.
    public static class Controls
    {
        public static readonly InputActionMap Map = new InputActionMap("Elf");
        public static readonly InputAction Move, Jump, Sprint, Interact, Fold, Tape, HandIn, HotGlue, Pause;
        public static readonly InputAction[] Gesture = new InputAction[4];

        static Controls()
        {
            Move = Map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Jump = Button("Jump", "<Keyboard>/space");
            Sprint = Button("Sprint", "<Keyboard>/leftShift");
            Interact = Button("Pick up / place", "<Keyboard>/e");
            Fold = Button("Fold / pull tape", "<Mouse>/leftButton");
            Tape = Button("Tape", "<Keyboard>/t");
            HandIn = Button("Hand in", "<Keyboard>/enter");
            HotGlue = Button("Hot Glue", "<Keyboard>/g");
            Pause = Button("Pause", "<Keyboard>/escape");
            for (int i = 0; i < 4; i++) Gesture[i] = Button($"Gesture {i + 1}", $"<Keyboard>/{i + 1}");
            var json = GameSettings.Current.bindings;
            if (!string.IsNullOrEmpty(json)) try { Map.LoadBindingOverridesFromJson(json); } catch (Exception) { Map.RemoveAllBindingOverrides(); } // a bad save never locks the player out
            Map.Enable();
        }

        static InputAction Button(string name, string path)
        {
            var a = Map.AddAction(name, InputActionType.Button);
            a.AddBinding(path);
            return a;
        }

        // For hints: "E", "Left Button", ... (follows the player's rebinding).
        public static string Key(InputAction a, int binding = 0) => a.GetBindingDisplayString(binding);

        // The rows the Controls tab lists: (label, action, binding index). Move has one row per direction.
        public static readonly (string label, InputAction action, int index)[] Rows =
        {
            ("Move forward", Move, 1), ("Move back", Move, 2), ("Move left", Move, 3), ("Move right", Move, 4),
            ("Jump", Jump, 0), ("Sprint", Sprint, 0), ("Pick up / place", Interact, 0), ("Fold / pull tape", Fold, 0),
            ("Tape", Tape, 0), ("Hand in", HandIn, 0), ("Hot Glue", HotGlue, 0), ("Pause", Pause, 0),
            ("Gesture 1", Gesture[0], 0), ("Gesture 2", Gesture[1], 0), ("Gesture 3", Gesture[2], 0), ("Gesture 4", Gesture[3], 0),
        };

        // Click a row, press a key. A key already used by another row is swapped onto it: done("Jump") = "Swapped with Jump".
        public static void Rebind(InputAction a, int index, Action<string> done)
        {
            string old = a.bindings[index].effectivePath;
            Map.Disable();
            a.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Mouse>/scroll")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(op =>
                {
                    op.Dispose();
                    string now = a.bindings[index].effectivePath, swapped = null;
                    foreach (var (label, other, i) in Rows)
                        if ((other != a || i != index) && other.bindings[i].effectivePath == now) { other.ApplyBindingOverride(i, old); swapped = label; break; }
                    Save(); Map.Enable(); done(swapped);
                })
                .OnCancel(op => { op.Dispose(); Map.Enable(); done(null); })
                .Start();
        }

        public static void ResetAll() { Map.RemoveAllBindingOverrides(); Save(); }

        static void Save() { GameSettings.Current.bindings = Map.SaveBindingOverridesAsJson(); GameSettings.Save(); }
    }
}
