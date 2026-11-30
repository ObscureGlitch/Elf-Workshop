using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ElfWorkshop
{
    // Player settings (vault/Design/UI.md "Settings"), saved as JSON in persistentDataPath/settings.json.
    // Everything except display mode/resolution applies live; those go through ApplyDisplay() with a revert timer
    // in the settings screen. Other systems read the values (ElfController: look; NightFlow: music; Sfx: effects).
    public static class GameSettings
    {
        [Serializable]
        public class Data
        {
            // Graphics
            public int displayMode = 0;        // 0 borderless fullscreen, 1 windowed, 2 exclusive fullscreen
            public int width, height;          // 0 = native
            public int quality = 1;            // 0 Low, 1 Medium, 2 High
            public int frameCap = 0;           // 0 = unlimited
            public bool vsync = true;
            public float fov = 70f;
            public float brightness = 0f;      // -1..1, post exposure in stops
            // Audio (0..1, default 0.8 per Audio.md)
            public float master = 0.8f, music = 0.8f, sfx = 0.8f, voice = 0.8f;
            public bool muteWhenUnfocused = true;
            // Controls
            public float mouseSensitivity = 1f; // multiplier on the base look speed
            public float padSensitivity = 1f;
            public bool invertY;
            // Accessibility
            public bool reduceMotion;
            public int effectsQuality = 1;     // 0 Low, 1 Medium, 2 High (VFX.md budgets)
            public float textScale = 1f;       // 1..1.5
            public float crosshairSize = 1f;
            public float screenShake = 1f;
            public bool holdToToggle, subtitles, colourblind;
            public string bindings = "";      // Controls overrides (Input System JSON), see Controls.cs
            public int guide = 1;              // guide arrow: 0 always on, 1 auto-fade, 2 off (Spec-Onboarding 4)
        }

        public static readonly string[] DisplayModes = { "Borderless window", "Windowed", "Fullscreen" };
        public static readonly string[] QualityNames = { "Low", "Medium", "High" };
        public static readonly string[] GuideModes = { "Always on", "Auto-fade", "Off" };
        public static readonly int[] FrameCaps = { 0, 30, 60, 120, 144, 240 };

        public static Data Current { get; private set; } = Load();
        public static event Action Changed;   // fired after any live apply

        static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        static Data Load()
        {
            try { if (File.Exists(FilePath)) return JsonUtility.FromJson<Data>(File.ReadAllText(FilePath)) ?? new Data(); }
            catch (Exception e) { Debug.LogWarning($"Settings: unreadable file, using defaults ({e.Message})"); }
            return new Data();
        }

        public static void Save() => File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));

        public static void ResetToDefaults() { Current = new Data(); ApplyAll(); Save(); }

        // Called once at boot (NightFlow.Start) and by the settings screen after each change.
        public static void ApplyAll() { ApplyDisplay(); ApplyLive(); }

        public static void ApplyDisplay()
        {
            var d = Current;
            var mode = d.displayMode == 1 ? FullScreenMode.Windowed : d.displayMode == 2 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
            int w = d.width > 0 ? d.width : Screen.currentResolution.width, h = d.height > 0 ? d.height : Screen.currentResolution.height;
            if (!Application.isEditor) Screen.SetResolution(w, h, mode);
        }

        public static void ApplyLive()
        {
            var d = Current;
            QualitySettings.vSyncCount = d.vsync ? 1 : 0;
            Application.targetFrameRate = d.frameCap > 0 ? d.frameCap : -1;
            ApplyQuality(d.quality);
            ApplyPost(d.quality, d.brightness);
            AudioListener.volume = (Application.isFocused || !d.muteWhenUnfocused) ? d.master : 0f;
            Juice.ReduceMotion = d.reduceMotion;
            Changed?.Invoke();
        }

        // Quality presets on the active URP asset. Swapping in a runtime copy of the asset caused URP
        // "keyword space" errors, so the values are set in place; in the Editor they're restored when Play ends.
        static bool saved; static int baseMsaa; static float baseShadow, baseScale;
        static void ApplyQuality(int q)
        {
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (!urp) return;
            if (!saved)
            {
                saved = true; baseMsaa = urp.msaaSampleCount; baseShadow = urp.shadowDistance; baseScale = urp.renderScale;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged += s =>
                {
                    if (s != UnityEditor.PlayModeStateChange.ExitingPlayMode || !saved) return;
                    urp.msaaSampleCount = baseMsaa; urp.shadowDistance = baseShadow; urp.renderScale = baseScale; saved = false;
                };
#endif
            }
            urp.msaaSampleCount = q == 0 ? 1 : q == 1 ? 2 : 4;
            urp.shadowDistance = q == 0 ? 25f : q == 1 ? 45f : 70f;
            urp.renderScale = q == 0 ? 0.85f : 1f;
        }

        // Bloom tier (Low = quarter res, no HQ filtering) and brightness on the scene volume's runtime profile copy.
        static void ApplyPost(int q, float brightness)
        {
            var volume = UnityEngine.Object.FindAnyObjectByType<Volume>();
            if (!volume) return;
            var profile = volume.profile; // runtime instance in Play, not the asset
            if (profile.TryGet<Bloom>(out var bloom))
            {
                bloom.highQualityFiltering.Override(q > 0);
                bloom.downscale.Override(q == 0 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
            }
            if (!profile.TryGet<ColorAdjustments>(out var color)) color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(brightness);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook() => Application.focusChanged += _ => ApplyLive(); // mute when the window loses focus
    }
}
