using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // UI_Settings logic (UI.md screen 4). Particle & UI restyles the prefab; rows are cloned at runtime from three
    // template children (RowSlider: Label/Slider/Value, RowToggle: Label/Toggle, RowChoice: Label/btn_prev/Value/btn_next)
    // into "content". Tabs: tab_graphics/tab_audio/tab_controls/tab_accessibility. Buttons: btn_back, btn_reset_tab,
    // btn_apply (display mode + resolution, with a 10 s "Keep these settings?" revert in keep_settings).
    public class SettingsScreen : MonoBehaviour
    {
        public event Action Closed;

        Transform content;
        GameObject rowSlider, rowToggle, rowChoice, keepPanel;
        TMP_Text keepText;
        int tab;
        int pendingMode, pendingRes;               // display changes wait for Apply
        float keepUntil = -1f;
        GameSettings.Data beforeApply;
        readonly List<Vector2Int> resolutions = new List<Vector2Int>();

        void Awake()
        {
            content = Find("content");
            rowSlider = Find("RowSlider").gameObject; rowToggle = Find("RowToggle").gameObject; rowChoice = Find("RowChoice").gameObject;
            rowSlider.SetActive(false); rowToggle.SetActive(false); rowChoice.SetActive(false);
            var kp = Find("keep_settings"); keepPanel = kp ? kp.gameObject : null;
            if (keepPanel) { keepText = keepPanel.GetComponentInChildren<TMP_Text>(true); keepPanel.SetActive(false); }
            string[] tabs = { "tab_graphics", "tab_audio", "tab_controls", "tab_accessibility" };
            for (int i = 0; i < tabs.Length; i++) { int k = i; Btn(tabs[i])?.onClick.AddListener(() => Build(k)); }
            Btn("btn_back")?.onClick.AddListener(Close);
            Btn("btn_reset_tab")?.onClick.AddListener(ResetTab);
            Btn("btn_apply")?.onClick.AddListener(ApplyDisplay);
            Btn("btn_keep")?.onClick.AddListener(() => { keepUntil = -1f; keepPanel.SetActive(false); GameSettings.Save(); });
            Btn("btn_revert")?.onClick.AddListener(Revert);
            resolutions.Add(Vector2Int.zero); // "Native"
            foreach (var r in Screen.resolutions) { var v = new Vector2Int(r.width, r.height); if (!resolutions.Contains(v)) resolutions.Add(v); }
        }

        public void Show() { gameObject.SetActive(true); transform.SetAsLastSibling(); Build(tab); }

        public void Close()
        {
            if (keepUntil >= 0f) Revert();
            GameSettings.Save();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        void Update()
        {
            if (keepUntil < 0f) return;
            float left = keepUntil - Time.unscaledTime;
            if (keepText) keepText.text = $"Keep these settings? {Mathf.CeilToInt(left)}";
            if (left <= 0f) Revert();
        }

        void Build(int t)
        {
            tab = t;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var c = content.GetChild(i).gameObject;
                if (c != rowSlider && c != rowToggle && c != rowChoice) Destroy(c);
            }
            var d = GameSettings.Current;
            switch (t)
            {
                case 0:
                    pendingMode = d.displayMode; pendingRes = Mathf.Max(0, resolutions.IndexOf(new Vector2Int(d.width, d.height)));
                    Choice("Display mode", GameSettings.DisplayModes, () => pendingMode, v => pendingMode = v, false);
                    Choice("Resolution", resolutions.ConvertAll(r => r == Vector2Int.zero ? "Native" : $"{r.x} x {r.y}").ToArray(), () => pendingRes, v => pendingRes = v, false);
                    Choice("Quality", GameSettings.QualityNames, () => d.quality, v => d.quality = v);
                    Choice("Frame cap", Array.ConvertAll(GameSettings.FrameCaps, f => f == 0 ? "Unlimited" : f.ToString()), () => Mathf.Max(0, Array.IndexOf(GameSettings.FrameCaps, d.frameCap)), v => d.frameCap = GameSettings.FrameCaps[v]);
                    Toggle("V-sync", () => d.vsync, v => d.vsync = v);
                    Slider("Field of view", 60f, 100f, () => d.fov, v => d.fov = v, "0");
                    Slider("Brightness", -1f, 1f, () => d.brightness, v => d.brightness = v, "+0.0;-0.0;0");
                    break;
                case 1:
                    Slider("Master", 0f, 1f, () => d.master, v => d.master = v, "P0");
                    Slider("Music", 0f, 1f, () => d.music, v => d.music = v, "P0");
                    Slider("Effects", 0f, 1f, () => d.sfx, v => d.sfx = v, "P0");
                    Slider("Voice chat", 0f, 1f, () => d.voice, v => d.voice = v, "P0");
                    Toggle("Mute when the window loses focus", () => d.muteWhenUnfocused, v => d.muteWhenUnfocused = v);
                    break;
                case 2:
                    Slider("Mouse sensitivity", 0.2f, 3f, () => d.mouseSensitivity, v => d.mouseSensitivity = v, "0.00");
                    Slider("Controller sensitivity", 0.2f, 3f, () => d.padSensitivity, v => d.padSensitivity = v, "0.00");
                    Toggle("Invert Y", () => d.invertY, v => d.invertY = v);
                    foreach (var (label, action, index) in Controls.Rows) KeyRow(label, action, index);
                    break;
                case 3:
                    Toggle("Reduce motion", () => d.reduceMotion, v => d.reduceMotion = v);
                    Choice("Effects quality", GameSettings.QualityNames, () => d.effectsQuality, v => d.effectsQuality = v);
                    Slider("Text size", 1f, 1.5f, () => d.textScale, v => d.textScale = v, "P0");
                    Slider("Crosshair size", 0.5f, 2f, () => d.crosshairSize, v => d.crosshairSize = v, "0.0x");
                    Slider("Screen shake", 0f, 1f, () => d.screenShake, v => d.screenShake = v, "P0");
                    Toggle("Hold-to-toggle for \"hold E\"", () => d.holdToToggle, v => d.holdToToggle = v);
                    Toggle("Subtitles and sound captions", () => d.subtitles, v => d.subtitles = v);
                    Toggle("Colourblind-safe mode", () => d.colourblind, v => d.colourblind = v);
                    Choice("Guide arrow", GameSettings.GuideModes, () => d.guide, v => d.guide = v);
                    Toggle("Replay the tutorial (next night 1)", () => !SaveGame.Current.tutorialDone, v => { SaveGame.Current.tutorialDone = !v; SaveGame.Save(); });
                    break;
            }
        }

        void ResetTab()
        {
            var d = GameSettings.Current; var n = new GameSettings.Data();
            switch (tab)
            {
                case 0: d.displayMode = n.displayMode; d.width = n.width; d.height = n.height; d.quality = n.quality; d.frameCap = n.frameCap; d.vsync = n.vsync; d.fov = n.fov; d.brightness = n.brightness; GameSettings.ApplyDisplay(); break;
                case 1: d.master = n.master; d.music = n.music; d.sfx = n.sfx; d.voice = n.voice; d.muteWhenUnfocused = n.muteWhenUnfocused; break;
                case 2: d.mouseSensitivity = n.mouseSensitivity; d.padSensitivity = n.padSensitivity; d.invertY = n.invertY; Controls.ResetAll(); break;
                case 3: d.reduceMotion = n.reduceMotion; d.effectsQuality = n.effectsQuality; d.textScale = n.textScale; d.crosshairSize = n.crosshairSize; d.screenShake = n.screenShake; d.holdToToggle = n.holdToToggle; d.subtitles = n.subtitles; d.colourblind = n.colourblind; d.guide = n.guide; break;
            }
            GameSettings.ApplyLive(); GameSettings.Save(); Build(tab);
        }

        void ApplyDisplay()
        {
            var d = GameSettings.Current;
            beforeApply = JsonUtility.FromJson<GameSettings.Data>(JsonUtility.ToJson(d));
            d.displayMode = pendingMode; d.width = resolutions[pendingRes].x; d.height = resolutions[pendingRes].y;
            GameSettings.ApplyDisplay();
            keepUntil = Time.unscaledTime + 10f;
            if (keepPanel) keepPanel.SetActive(true);
        }

        void Revert()
        {
            keepUntil = -1f; if (keepPanel) keepPanel.SetActive(false);
            if (beforeApply == null) return;
            var d = GameSettings.Current; d.displayMode = beforeApply.displayMode; d.width = beforeApply.width; d.height = beforeApply.height;
            GameSettings.ApplyDisplay(); Build(tab);
        }

        // ---- row builders: every change applies live (display rows wait for Apply) ----
        void Slider(string label, float min, float max, Func<float> get, Action<float> set, string fmt)
        {
            var row = Row(rowSlider, label);
            var s = row.GetComponentInChildren<Slider>(true); var value = Child<TMP_Text>(row, "Value");
            s.minValue = min; s.maxValue = max; s.SetValueWithoutNotify(get());
            if (value) value.text = get().ToString(fmt);
            s.onValueChanged.AddListener(v => { set(v); if (value) value.text = v.ToString(fmt); GameSettings.ApplyLive(); });
        }

        void Toggle(string label, Func<bool> get, Action<bool> set)
        {
            var row = Row(rowToggle, label);
            var t = row.GetComponentInChildren<UnityEngine.UI.Toggle>(true);
            t.SetIsOnWithoutNotify(get());
            t.onValueChanged.AddListener(v => { set(v); GameSettings.ApplyLive(); });
        }

        void Choice(string label, string[] options, Func<int> get, Action<int> set, bool live = true)
        {
            var row = Row(rowChoice, label); var value = Child<TMP_Text>(row, "Value");
            void Show() { if (value) value.text = options[Mathf.Clamp(get(), 0, options.Length - 1)]; }
            void Step(int dir) { set((get() + dir + options.Length) % options.Length); Show(); if (live) GameSettings.ApplyLive(); }
            Child<Button>(row, "btn_prev")?.onClick.AddListener(() => Step(-1));
            Child<Button>(row, "btn_next")?.onClick.AddListener(() => Step(1));
            Show();
        }

        // Rebind row (UI.md Controls): either arrow button starts "Press a key..."; Esc cancels; a taken key is swapped.
        string swapRow, swapNote;
        void KeyRow(string label, InputAction a, int index)
        {
            var row = Row(rowChoice, label); var value = Child<TMP_Text>(row, "Value");
            if (value) value.text = Controls.Key(a, index) + (label == swapRow ? $"   <size=70%>{swapNote}</size>" : "");
            void Listen()
            {
                if (value) value.text = "Press a key...";
                Controls.Rebind(a, index, swapped => { swapRow = label; swapNote = swapped != null ? $"Swapped with {swapped}" : ""; if (this) Build(tab); });
            }
            Child<Button>(row, "btn_prev")?.onClick.AddListener(Listen);
            Child<Button>(row, "btn_next")?.onClick.AddListener(Listen);
        }

        GameObject Row(GameObject template, string label)
        {
            var row = Instantiate(template, content); row.SetActive(true); row.name = label;
            var l = Child<TMP_Text>(row, "Label"); if (l) l.text = label;
            return row;
        }

        static T Child<T>(GameObject row, string n) where T : Component
        {
            foreach (var t in row.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t.GetComponent<T>();
            return null;
        }

        Transform Find(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        Button Btn(string n) { var t = Find(n); return t ? t.GetComponent<Button>() : null; }
    }
}
