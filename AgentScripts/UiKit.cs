using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Particle & UI design: the gift-tag sprite kit (vault/Design/UI.md §2, Game art's calls 2026-11-30), drawn in code
// so every piece shares one radius, outline, stitch and grain. Authored at 2x (use Image.pixelsPerUnitMultiplier = 2).
//   unity command script run --file AgentScripts/UiKit.cs --entry UiKit.Build   -> Assets/Art/UI/Kit/T_Kit_*.png
// Sizes below are in 2x texels: radius 56 (28 px), outline 12 (6 px), stitch 6 wide at inset 24 (3 px at 12 px),
// dash 20 / gap 16 (10 / 8 px), stitch ink at 60%. Grain: at most ±6% luminance, inside the outline only.
public static class UiKit
{
    public const string Dir = "Assets/Art/UI/Kit";
    const int R = 56, Outline = 12, StitchInset = 24, StitchW = 6, Dash = 20, Gap = 16, Period = Dash + Gap;

    public static string Build()
    {
        Directory.CreateDirectory(Dir);
        var made = new List<string>
        {
            // Modal panel: 9-slice, Tiled so the stitch dashes repeat instead of stretching (centre = 4 dash periods).
            Save("T_Kit_Modal", Panel(64 + 4 * Period + 64, 64 + 4 * Period + 64, Palette.Walls, stitch: true, felt: false), 64),
            Save("T_Kit_Card", Panel(64 + 4 * Period + 64, 64 + 4 * Period + 64, Palette.ElfSecondary, stitch: false, felt: false), 64),
        };
        // Pills 64 px tall (128 texels): fully round ends, centre width = 4 dash periods so the focus ring tiles.
        int pw = 128 + 4 * Period, ph = 128;
        foreach (var (name, fill, felt) in new[] { ("Cream", Palette.Walls, false), ("Green", Palette.ElfPrimary, true), ("Red", Palette.Props, true) })
        {
            made.Add(Save($"T_Kit_Pill{name}", Pill(pw, ph, fill, felt, ring: false, alpha: 1f), 64));
            made.Add(Save($"T_Kit_Pill{name}Focus", Pill(pw, ph, fill, felt, ring: true, alpha: 1f), 64));
            made.Add(Save($"T_Kit_Pill{name}Pressed", Pill(pw, ph, Color.Lerp(fill, Palette.ElfLeather, 0.15f), felt, ring: false, alpha: 1f), 64));
        }
        made.Add(Save("T_Kit_PillDisabled", Pill(pw, ph, Palette.ElfSecondary, false, ring: false, alpha: 0.5f), 64));
        // Slider: track 24 px (48), gold fill inset, round knob 40 px (80).
        made.Add(Save("T_Kit_SliderTrack", Pill(48 + 2 * Period, 48, Palette.ElfSecondary, false, ring: false, alpha: 1f, outline: 8), 24));
        made.Add(Save("T_Kit_SliderFill", Pill(48 + 2 * Period, 48, Palette.Accent, false, ring: false, alpha: 1f, outline: 8), 24));
        made.Add(Save("T_Kit_Knob", Pill(80, 80, Palette.Walls, false, ring: false, alpha: 1f), 0));
        // Toggle: 48 px box (96), radius 16 px (32); check mark in ink.
        made.Add(Save("T_Kit_ToggleBox", Box(96, 32), 40));
        made.Add(Save("T_Kit_Check", Check(96), 0));
        AssetDatabase.Refresh();
        foreach (var path in made) Import(path);
        return string.Join("\n", made);
    }

    // ---------- skin Game Dev's G1a screens in place (names untouched; SettingsScreen/PauseMenu find by name) ----------
    //   --entry UiKit.SkinMenus
    const string UiDir = "Assets/Art/Prefabs/UI";
    static readonly string[] Primary = { "btn_resume", "btn_apply", "btn_keep" };
    static readonly string[] Tabs = { "tab_graphics", "tab_audio", "tab_controls", "tab_accessibility" };

    public static string SkinMenus()
    {
        var display = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/Fredoka-Bold SDF.asset");
        var semi = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/Fredoka-SemiBold SDF.asset");
        var body = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/Nunito-ExtraBold SDF.asset");
        var log = new List<string>();
        foreach (var (file, w, h) in new[] { ("UI_Settings", 1200f, 920f), ("UI_Pause", 640f, 616f) })
        {
            string path = $"{UiDir}/{file}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // Scrim: the scene dims to ~40% (Game art: dim only, no blur).
                var scrim = root.GetComponent<UnityEngine.UI.Image>();
                scrim.sprite = null; scrim.color = new Color(Palette.Backdrop.r, Palette.Backdrop.g, Palette.Backdrop.b, 0.6f);

                var panel = Find(root.transform, "panel");
                var pi = panel.GetComponent<UnityEngine.UI.Image>();
                Kit(pi, "T_Kit_Modal"); pi.color = Color.white;
                ((RectTransform)panel).sizeDelta = new Vector2(w, h);
                Shadow(panel.gameObject);
                var v = panel.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                v.padding = new RectOffset(48, 48, 40, 40); v.spacing = 16;

                foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    t.color = Palette.ElfLeather; t.fontStyle = TMPro.FontStyles.Normal;
                    if (t.name.EndsWith("_title")) { t.font = display; t.fontSize = 64; t.fontSharedMaterial = display.material; t.alignment = TMPro.TextAlignmentOptions.Left; t.transform.localRotation = Quaternion.Euler(0, 0, -2f); }
                    else if (t.name == "Label" && t.transform.parent.GetComponent<UnityEngine.UI.Button>()) { t.font = semi; t.fontSize = 32; t.fontSharedMaterial = semi.material; }
                    else { t.font = body; t.fontSize = t.name == "pause_online" ? 24 : 28; t.fontSharedMaterial = body.material; }
                }
                var online = Find(root.transform, "pause_online");
                if (online) { var ot = online.GetComponent<TMPro.TMP_Text>(); ot.color = new Color(Palette.ElfLeather.r, Palette.ElfLeather.g, Palette.ElfLeather.b, 0.8f); ot.alignment = TMPro.TextAlignmentOptions.Center; }

                foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true)) Pill(b, Array.IndexOf(Primary, b.name) >= 0 ? "Green" : "Cream");

                if (file == "UI_Settings") SettingsLayout(root.transform, display, body);
                else
                {
                    foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true)) b.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 64;
                    // Card hugs its buttons: solo hides Invite and the online line, so no empty band.
                    var fit = panel.GetComponent<UnityEngine.UI.ContentSizeFitter>(); if (!fit) fit = panel.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
                    fit.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Add($"{path}: skinned");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return string.Join("\n", log);
    }

    // ---------- Game art's PR #10 follow-ups: keycap chips, Settings hugs its content, countdown pulse ----------
    //   --entry UiKit.PolishMenus
    public static string PolishMenus()
    {
        var body = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/Nunito-ExtraBold SDF.asset");
        var log = new List<string>();
        foreach (var file in new[] { "UI_Pause", "UI_Settings" })
        {
            string path = $"{UiDir}/{file}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (file == "UI_Pause")
                {
                    var resume = Find(root.transform, "btn_resume");
                    resume.GetComponentInChildren<TMPro.TMP_Text>(true).text = "Resume"; // UI Text.md btn_resume; the key is a chip now
                    Keycap(resume, body, "Esc", "Start");
                    // Guided round only (PauseMenu shows/hides it and arms a click-twice confirm, like Leave/Quit).
                    var skip = Find(root.transform, "btn_skip_tutorial");
                    if (!skip)
                    {
                        var src = Find(root.transform, "btn_settings");
                        skip = UnityEngine.Object.Instantiate(src.gameObject, src.parent).transform;
                        skip.name = "btn_skip_tutorial";
                    }
                    skip.SetSiblingIndex(resume.GetSiblingIndex() + 1);
                    skip.GetComponentInChildren<TMPro.TMP_Text>(true).text = "Skip the tutorial";
                }
                else
                {
                    var back = Find(root.transform, "btn_back");
                    Keycap(back, body, "Esc", "B");
                    // Hug the content: the panel grows down from a fixed top edge, so short tabs leave no empty half
                    // and switching tabs doesn't make the card jump around the centre.
                    var panel = (RectTransform)Find(root.transform, "panel");
                    panel.pivot = new Vector2(0.5f, 1f); panel.anchoredPosition = new Vector2(0, 480);
                    var oldFit = panel.GetComponent<UnityEngine.UI.ContentSizeFitter>(); if (oldFit) UnityEngine.Object.DestroyImmediate(oldFit);
                    var content = (RectTransform)Find(root.transform, "content");
                    content.GetComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 0;
                    var pf = panel.GetComponent<ElfWorkshop.PanelFit>(); if (!pf) pf = panel.gameObject.AddComponent<ElfWorkshop.PanelFit>();
                    var pso = new SerializedObject(pf); pso.FindProperty("content").objectReferenceValue = content; pso.FindProperty("row").floatValue = 56; pso.ApplyModifiedPropertiesWithoutUndo();
                    // 56 px rows (8 px grid) so the 10-row Accessibility tab fits 1080 with margin.
                    foreach (var rowName in new[] { "RowSlider", "RowToggle", "RowChoice" })
                    {
                        var rle = Find(root.transform, rowName).GetComponent<UnityEngine.UI.LayoutElement>(); rle.preferredHeight = 56; rle.minHeight = 56;
                    }
                    foreach (var n in new[] { "btn_prev", "btn_next" }) // 48 px round buttons: sliced at 128/48 so the pill ends stay round
                    {
                        var b = Find(root.transform, n);
                        var le = b.GetComponent<UnityEngine.UI.LayoutElement>(); le.preferredWidth = le.minWidth = le.preferredHeight = 48;
                        ((RectTransform)b).sizeDelta = new Vector2(48, 48);
                        var img = b.GetComponent<UnityEngine.UI.Image>(); img.type = UnityEngine.UI.Image.Type.Sliced; img.pixelsPerUnitMultiplier = 128f / 48f;
                    }
                    // Countdown: Nunito's digits are tabular already; one soft pulse per tick.
                    var keep = Find(root.transform, "keep_text");
                    var pulse = keep.GetComponent<ElfWorkshop.TickPulse>(); if (!pulse) pulse = keep.gameObject.AddComponent<ElfWorkshop.TickPulse>();
                    var ps = new SerializedObject(pulse); ps.FindProperty("text").objectReferenceValue = keep.GetComponent<TMPro.TMP_Text>(); ps.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Add($"{path}: polished");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return string.Join("\n", log);
    }

    // Small key cap on the left of a pill button: ink-outlined cream box with the key name (Esc / pad button).
    // Added after the button's Label, so code that reads the first TMP_Text under a button still gets the label.
    static void Keycap(Transform button, TMPro.TMP_FontAsset body, string key, string pad)
    {
        var old = button.Find("Keycap"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var cap = (RectTransform)new GameObject("Keycap", typeof(RectTransform)).transform;
        cap.SetParent(button, false); cap.SetAsLastSibling();
        cap.anchorMin = cap.anchorMax = cap.pivot = new Vector2(0, 0.5f); cap.anchoredPosition = new Vector2(16, 0); cap.sizeDelta = new Vector2(72, 40);
        var img = cap.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.sprite = Get("T_Kit_ToggleBox"); img.type = UnityEngine.UI.Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2f; img.raycastTarget = false;
        var kt = (RectTransform)new GameObject("Key", typeof(RectTransform)).transform; kt.SetParent(cap, false);
        kt.anchorMin = Vector2.zero; kt.anchorMax = Vector2.one; kt.offsetMin = kt.offsetMax = Vector2.zero;
        var t = kt.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
        t.font = body; t.fontSharedMaterial = body.material; t.fontSize = 20; t.color = Palette.ElfLeather; t.text = key;
        t.alignment = TMPro.TextAlignmentOptions.Center; t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.raycastTarget = false;
        var g = cap.gameObject.AddComponent<ElfWorkshop.KeyGlyph>();
        var so = new SerializedObject(g);
        so.FindProperty("label").objectReferenceValue = t; so.FindProperty("keyboard").stringValue = key; so.FindProperty("gamepad").stringValue = pad;
        so.ApplyModifiedPropertiesWithoutUndo();
        // Make room on narrow buttons (Back): the label shifts right past the cap.
        var label = button.Find("Label") as RectTransform;
        if (label) label.offsetMin = new Vector2(80, label.offsetMin.y);
        var le = button.GetComponent<UnityEngine.UI.LayoutElement>();
        if (le && le.preferredWidth > 0 && le.preferredWidth < 240) le.preferredWidth += 88;
    }

    // ---------- HUD (UI_HUD): corner chips, stage strip, quota markers + tag. HudRefs keeps the same TMP components. ----------
    //   --entry UiKit.SkinHud
    public static string SkinHud()
    {
        const string path = UiDir + "/UI_HUD.prefab";
        var display = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/Fredoka-Bold SDF.asset");
        var body = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/Fonts/Nunito-ExtraBold SDF.asset");
        var bodyOutline = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Fonts/Nunito-ExtraBold SDF Outline.mat");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var h = root.GetComponent<ElfWorkshop.HudRefs>();
            var hud = root.transform;

            // Round: single-line pill, top-left. Ink Fredoka on cream.
            Chip(hud, "RoundChip", h.roundText, "T_Kit_PillCream", new Vector2(0, 1), new Vector2(32, -32), new RectOffset(28, 28, 0, 0));
            Style(h.roundText, display, display.material, 32, TMPro.TextAlignmentOptions.Left);
            // Scores: card, bottom-left. Elf names keep their hat colours; the ink outline keeps gold/red readable on cream.
            Chip(hud, "ScoresChip", h.scoresText, "T_Kit_Card", new Vector2(0, 0), new Vector2(32, 32), new RectOffset(24, 24, 16, 12));
            Style(h.scoresText, body, bodyOutline, 28, TMPro.TextAlignmentOptions.BottomLeft);

            // Stage strip top-right, the clock chip (timerText: stage clock, late and bell lines) under it.
            StageStrip(hud, body);
            Chip(hud, "TimerChip", h.timerText, "T_Kit_Card", new Vector2(0, 1), new Vector2(32, -192), new RectOffset(24, 24, 12, 12));
            Style(h.timerText, body, bodyOutline, 40, TMPro.TextAlignmentOptions.TopLeft);
            // Round progress lives in one corner (round, stages, clock); the quota bar takes the top centre.
            var qrt = (RectTransform)h.quotaBar.transform; qrt.anchoredPosition = new Vector2(0, qrt.anchoredPosition.y);

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // UI_QuotaBar is nested in UI_HUD: edit its own prefab (no instance overrides, and children can't be re-parented there).
        const string qpath = UiDir + "/UI_QuotaBar.prefab";
        var q = PrefabUtility.LoadPrefabContents(qpath);
        try { QuotaMarkers(q.GetComponent<ElfWorkshop.QuotaBar>(), body); PrefabUtility.SaveAsPrefabAsset(q, qpath); }
        finally { PrefabUtility.UnloadPrefabContents(q); }
        return $"{path}: chips (round, scores, timer) + stage strip\n{qpath}: star markers, label tag, danger sticker";
    }

    static void Style(TMPro.TMP_Text t, TMPro.TMP_FontAsset font, Material mat, float size, TMPro.TextAlignmentOptions align)
    {
        t.font = font; t.fontSharedMaterial = mat; t.fontSize = size; t.enableAutoSizing = false;
        t.color = Palette.ElfLeather; t.alignment = align; t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        t.fontStyle = TMPro.FontStyles.Normal; t.transform.localRotation = Quaternion.identity; // never tilt what's read under pressure
    }

    // Wraps a HUD text in a gift-tag chip that sizes to the text and hides when the text is empty.
    static RectTransform Chip(Transform parent, string name, TMPro.TMP_Text text, string sprite, Vector2 corner, Vector2 pos, RectOffset pad)
    {
        var existing = Find(parent, name);
        var chip = existing ? (RectTransform)existing : (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        if (!existing) { chip.SetParent(parent, false); chip.SetSiblingIndex(text.transform.GetSiblingIndex()); }
        chip.anchorMin = chip.anchorMax = chip.pivot = corner; chip.anchoredPosition = pos;
        // The backing sits on an ignored child: an Image on the chip itself reports the sprite's texel height as a
        // preferred size and wins against the layout group (pills came out 128 px tall).
        var bgT = chip.Find("Bg");
        var bg = bgT ? (RectTransform)bgT : (RectTransform)new GameObject("Bg", typeof(RectTransform)).transform;
        if (!bgT) { bg.SetParent(chip, false); bg.SetAsFirstSibling(); }
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
        var ble = bg.GetComponent<UnityEngine.UI.LayoutElement>(); if (!ble) ble = bg.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); ble.ignoreLayout = true;
        var img = bg.GetComponent<UnityEngine.UI.Image>(); if (!img) img = bg.gameObject.AddComponent<UnityEngine.UI.Image>();
        Kit(img, sprite); img.color = Color.white; img.raycastTarget = false;
        Shadow(bg.gameObject);
        var hl = chip.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); if (!hl) hl = chip.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        hl.padding = pad; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        hl.childAlignment = corner.x > 0.5f ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
        var fit = chip.GetComponent<UnityEngine.UI.ContentSizeFitter>(); if (!fit) fit = chip.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        text.transform.SetParent(chip, false);
        var tle = text.GetComponent<UnityEngine.UI.LayoutElement>(); if (!tle) tle = text.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        tle.ignoreLayout = false; tle.flexibleWidth = -1; tle.flexibleHeight = -1;
        tle.minHeight = tle.preferredHeight = sprite.StartsWith("T_Kit_Pill") ? 64 - pad.top - pad.bottom : -1; // pill sprites are exactly 64 tall
        var tc = chip.GetComponent<ElfWorkshop.TextChip>(); if (!tc) tc = chip.gameObject.AddComponent<ElfWorkshop.TextChip>();
        var so = new SerializedObject(tc);
        so.FindProperty("text").objectReferenceValue = text;
        var b = so.FindProperty("backing"); b.arraySize = 1; b.GetArrayElementAtIndex(0).objectReferenceValue = img;
        so.ApplyModifiedPropertiesWithoutUndo();
        return chip;
    }

    static void StageStrip(Transform hud, TMPro.TMP_FontAsset body)
    {
        string[] names = { "Hunt", "Build", "Wrap", "Send" };
        var old = Find(hud, "StageStrip");
        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject); // rebuilt fresh each run
        var rt = (RectTransform)new GameObject("StageStrip", typeof(RectTransform)).transform;
        rt.SetParent(hud, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(32, -112);
        var hl = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); hl.spacing = 8;
        hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        var fit = rt.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>(); fit.horizontalFit = fit.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        var pills = new UnityEngine.UI.Image[4]; var labels = new TMPro.TMP_Text[4]; var checks = new GameObject[4]; var glasses = new GameObject[4];
        var glass = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/T_Hourglass.png");
        for (int i = 0; i < 4; i++)
        {
            var p = (RectTransform)new GameObject("Stage_" + names[i], typeof(RectTransform)).transform;
            p.SetParent(rt, false); p.sizeDelta = new Vector2(120, 64);
            var img = p.gameObject.AddComponent<UnityEngine.UI.Image>(); Kit(img, "T_Kit_PillCream"); img.raycastTarget = false;
            Shadow(p.gameObject);
            var lt = (RectTransform)new GameObject("Label", typeof(RectTransform)).transform; lt.SetParent(p, false);
            lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = new Vector2(16, 0); lt.offsetMax = new Vector2(-16, 0);
            var t = lt.gameObject.AddComponent<TMPro.TextMeshProUGUI>(); t.text = names[i]; t.raycastTarget = false;
            Style(t, body, body.material, 26, TMPro.TextAlignmentOptions.Center);
            checks[i] = Badge(p, "Done", Get("T_Kit_Check"));
            glasses[i] = Badge(p, "Late", glass);
            pills[i] = img; labels[i] = t;
        }
        var ss = rt.gameObject.AddComponent<ElfWorkshop.StageStrip>();
        var so = new SerializedObject(ss);
        void Arr(string n, UnityEngine.Object[] v) { var a = so.FindProperty(n); a.arraySize = v.Length; for (int i = 0; i < v.Length; i++) a.GetArrayElementAtIndex(i).objectReferenceValue = v[i]; }
        Arr("pills", pills); Arr("labels", labels); Arr("checks", checks); Arr("hourglasses", glasses);
        so.FindProperty("idle").objectReferenceValue = Get("T_Kit_PillCream");
        so.FindProperty("current").objectReferenceValue = Get("T_Kit_PillGreen");
        so.FindProperty("late").objectReferenceValue = Get("T_Kit_PillRed");
        so.FindProperty("inkText").colorValue = Palette.ElfLeather;
        so.FindProperty("creamText").colorValue = Palette.Walls;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Small round sticker on a pill's top-right corner (check = done, hourglass = over par). Hidden by default.
    static GameObject Badge(Transform pill, string name, Sprite sprite)
    {
        var b = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        b.SetParent(pill, false);
        b.anchorMin = b.anchorMax = new Vector2(1, 1); b.pivot = new Vector2(0.5f, 0.5f); b.anchoredPosition = new Vector2(-8, -8); b.sizeDelta = new Vector2(36, 36);
        var bg = b.gameObject.AddComponent<UnityEngine.UI.Image>(); bg.sprite = Get("T_Kit_Knob"); bg.raycastTarget = false;
        var ic = (RectTransform)new GameObject("Icon", typeof(RectTransform)).transform; ic.SetParent(b, false);
        ic.anchorMin = Vector2.zero; ic.anchorMax = Vector2.one; ic.offsetMin = new Vector2(5, 5); ic.offsetMax = new Vector2(-5, -5);
        var img = ic.gameObject.AddComponent<UnityEngine.UI.Image>(); img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
        b.gameObject.SetActive(false);
        return b.gameObject;
    }

    // Star markers at 100/125/150% of quota (the fill spans 0..150%), and the label moved onto a tag hanging under the bar.
    static void QuotaMarkers(ElfWorkshop.QuotaBar bar, TMPro.TMP_FontAsset body)
    {
        var t = bar.transform;
        var fill = (RectTransform)t.Find("Fill");
        var old = t.Find("Markers"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var markers = (RectTransform)new GameObject("Markers", typeof(RectTransform)).transform;
        markers.SetParent(t, false); markers.SetSiblingIndex(fill.GetSiblingIndex() + 1);
        markers.anchorMin = fill.anchorMin; markers.anchorMax = fill.anchorMax; markers.pivot = fill.pivot;
        markers.anchoredPosition = fill.anchoredPosition; markers.sizeDelta = fill.sizeDelta;
        var star = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/T_Star.png");
        float[] at = { 1f / ElfWorkshop.QuotaBar.Range, 1.25f / ElfWorkshop.QuotaBar.Range, 1f };
        for (int i = 0; i < at.Length; i++)
        {
            var m = (RectTransform)new GameObject($"Star{i + 1}", typeof(RectTransform)).transform; m.SetParent(markers, false);
            m.anchorMin = m.anchorMax = new Vector2(at[i], 0.5f); m.pivot = new Vector2(0.5f, 0.5f); m.sizeDelta = new Vector2(6, fill.sizeDelta.y);
            m.anchoredPosition = new Vector2(i == 2 ? -3 : 0, 0);
            var tick = m.gameObject.AddComponent<UnityEngine.UI.Image>(); tick.color = Palette.ElfLeather; tick.raycastTarget = false;
            for (int s = 0; s <= i; s++) // 1, 2, 3 small stars under the tick: a count, not a colour
            {
                var st = (RectTransform)new GameObject("Star", typeof(RectTransform)).transform; st.SetParent(m, false);
                st.anchorMin = st.anchorMax = new Vector2(0.5f, 0f); st.sizeDelta = new Vector2(24, 24);
                st.anchoredPosition = new Vector2((s - i * 0.5f) * 20f, -16f);
                var si = st.gameObject.AddComponent<UnityEngine.UI.Image>(); si.sprite = star; si.preserveAspect = true; si.raycastTarget = false;
            }
        }
        // Label tag hangs under the bar (the bar sits at the top edge, so "above" would be off screen).
        var labelT = t.Find("Label"); if (!labelT) labelT = Find(t, "Label");
        var label = labelT.GetComponent<TMPro.TMP_Text>();
        var tag = Chip(t, "LabelTag", label, "T_Kit_PillCream", new Vector2(0.5f, 0f), Vector2.zero, new RectOffset(24, 24, 0, 0));
        tag.pivot = new Vector2(0.5f, 1f); tag.anchoredPosition = new Vector2(0, -40);
        tag.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        Style(label, body, body.material, 26, TMPro.TextAlignmentOptions.Center);
        // Danger sticker (broken bauble) on the bar's right end; QuotaBar shows it at projected 0 stars.
        var dOld = t.Find("Danger"); if (dOld) UnityEngine.Object.DestroyImmediate(dOld.gameObject);
        var d = Badge(t, "Danger", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/T_BrokenBauble.png"));
        var drt = (RectTransform)d.transform; drt.anchorMin = drt.anchorMax = new Vector2(1, 0.5f); drt.anchoredPosition = new Vector2(8, 0); drt.sizeDelta = new Vector2(56, 56);
        var so = new SerializedObject(bar); so.FindProperty("danger").objectReferenceValue = d; so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SettingsLayout(Transform root, TMPro.TMP_FontAsset display, TMPro.TMP_FontAsset body)
    {
        var panel = Find(root, "panel");
        var header = Find(root, "header");
        var hl = header.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); hl.spacing = 16;
        header.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 80;
        Find(root, "settings_title").GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;

        // Tabs get their own row under the header (the header keeps the title and Back).
        var tabsRow = Find(root, "tabs");
        if (!tabsRow)
        {
            var go = new GameObject("tabs", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            go.transform.SetParent(panel, false);
            go.transform.SetSiblingIndex(header.GetSiblingIndex() + 1);
            tabsRow = go.transform;
        }
        var th = tabsRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        th.spacing = 8; th.childControlWidth = th.childControlHeight = true; th.childForceExpandWidth = false; th.childAlignment = TextAnchor.MiddleLeft;
        tabsRow.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 64;
        var tabButtons = new UnityEngine.UI.Button[Tabs.Length];
        for (int i = 0; i < Tabs.Length; i++)
        {
            var t = Find(root, Tabs[i]); t.SetParent(tabsRow, false); t.SetSiblingIndex(i);
            tabButtons[i] = t.GetComponent<UnityEngine.UI.Button>();
            var le = t.GetComponent<UnityEngine.UI.LayoutElement>(); le.preferredWidth = -1; le.flexibleWidth = 1; // four equal tabs
        }
        var group = tabsRow.GetComponent<ElfWorkshop.TabGroup>(); if (!group) group = tabsRow.gameObject.AddComponent<ElfWorkshop.TabGroup>();
        var so = new SerializedObject(group);
        var arr = so.FindProperty("tabs"); arr.arraySize = tabButtons.Length;
        for (int i = 0; i < tabButtons.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = tabButtons[i];
        so.FindProperty("idle").objectReferenceValue = Get("T_Kit_PillCream");
        so.FindProperty("active").objectReferenceValue = Get("T_Kit_PillGreen");
        SetStates(so.FindProperty("idleStates"), "Cream"); SetStates(so.FindProperty("activeStates"), "Green");
        so.FindProperty("idleText").colorValue = Palette.ElfLeather;
        so.FindProperty("activeText").colorValue = Palette.Walls;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Rows: 64 px, label left, control on the right at a fixed width so every row lines up.
        var content = Find(root, "content");
        content.GetComponent<UnityEngine.UI.VerticalLayoutGroup>().spacing = 8;
        foreach (var rowName in new[] { "RowSlider", "RowToggle", "RowChoice" })
        {
            var row = Find(root, rowName);
            var rle = row.GetComponent<UnityEngine.UI.LayoutElement>(); rle.preferredHeight = 64; rle.minHeight = 64; // every row 64, whatever its control
            var rh = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); rh.spacing = 16; rh.childForceExpandHeight = false; rh.childControlHeight = false;
            Find(row, "Label").GetComponent<TMPro.TMP_Text>().alignment = TMPro.TextAlignmentOptions.Left;
        }
        // Slider: felt-free track, gold fill, cream knob. Value right-aligned in tabular Nunito.
        var slider = Find(root, "RowSlider").GetComponentInChildren<UnityEngine.UI.Slider>(true);
        ((RectTransform)slider.transform).sizeDelta = new Vector2(480, 40);
        slider.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 480;
        var bg = Find(slider.transform, "Background").GetComponent<UnityEngine.UI.Image>();
        Kit(bg, "T_Kit_SliderTrack"); bg.color = Color.white;
        var bgrt = (RectTransform)bg.transform; bgrt.anchorMin = new Vector2(0, 0.5f); bgrt.anchorMax = new Vector2(1, 0.5f); bgrt.sizeDelta = new Vector2(0, 24);
        var fillArea = (RectTransform)Find(slider.transform, "Fill Area"); fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.sizeDelta = new Vector2(-24, 24); fillArea.anchoredPosition = new Vector2(-6, 0);
        var fill = Find(slider.transform, "Fill").GetComponent<UnityEngine.UI.Image>();
        Kit(fill, "T_Kit_SliderFill"); fill.color = Color.white; ((RectTransform)fill.transform).sizeDelta = new Vector2(12, 0);
        var handle = Find(slider.transform, "Handle").GetComponent<UnityEngine.UI.Image>();
        handle.sprite = Get("T_Kit_Knob"); handle.type = UnityEngine.UI.Image.Type.Simple; handle.color = Color.white;
        ((RectTransform)handle.transform).sizeDelta = new Vector2(40, 0); ((RectTransform)Find(slider.transform, "Handle Slide Area")).sizeDelta = new Vector2(-40, 40);
        Shadow(handle.gameObject);
        var sv = Find(root, "RowSlider").Find("Value");
        var svt = sv.GetComponent<TMPro.TMP_Text>(); svt.alignment = TMPro.TextAlignmentOptions.Right;
        var sle = sv.GetComponent<UnityEngine.UI.LayoutElement>(); sle.flexibleWidth = 0; sle.preferredWidth = 96;
        // Toggle: 48 px box with an ink check.
        var toggle = Find(root, "RowToggle").GetComponentInChildren<UnityEngine.UI.Toggle>(true);
        ((RectTransform)toggle.transform).sizeDelta = new Vector2(48, 48);
        toggle.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 48;
        var box = Find(toggle.transform, "Background").GetComponent<UnityEngine.UI.Image>();
        Kit(box, "T_Kit_ToggleBox"); box.type = UnityEngine.UI.Image.Type.Sliced; box.color = Color.white;
        var brt = (RectTransform)box.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f); brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(48, 48);
        var check = Find(toggle.transform, "Checkmark").GetComponent<UnityEngine.UI.Image>();
        check.sprite = Get("T_Kit_Check"); check.type = UnityEngine.UI.Image.Type.Simple; check.color = Color.white;
        var crt = (RectTransform)check.transform; crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f); crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(40, 40);
        // Choice: round < > buttons around a fixed-width value.
        foreach (var n in new[] { "btn_prev", "btn_next" })
        {
            var le = Find(root, n).GetComponent<UnityEngine.UI.LayoutElement>(); le.preferredWidth = 64; le.minWidth = 64; le.preferredHeight = 64;
            ((RectTransform)Find(root, n)).sizeDelta = new Vector2(64, 64);
        }
        var cv = Find(root, "RowChoice").Find("Value");
        var cle = cv.GetComponent<UnityEngine.UI.LayoutElement>(); cle.flexibleWidth = 0; cle.preferredWidth = 320;
        foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            var le = b.GetComponent<UnityEngine.UI.LayoutElement>(); le.preferredHeight = 64;
            ((RectTransform)b.transform).sizeDelta = new Vector2(((RectTransform)b.transform).sizeDelta.x, 64);
        }
        // Fixed-height rows: no force-expand, or they report flexible height and soak up the panel (pills stretch).
        foreach (var n in new[] { "header", "tabs", "footer", "keep_settings" })
        {
            var r = Find(root, n);
            var g = r.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); g.childForceExpandHeight = false; g.childControlHeight = false; g.childAlignment = n == "footer" ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            r.GetComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 0;
        }
        // Footer: Reset and Apply on the right. Keep-settings strip on a card.
        Find(root, "footer").GetComponent<UnityEngine.UI.HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
        var keep = Find(root, "keep_settings");
        var ki = keep.GetComponent<UnityEngine.UI.Image>(); if (!ki) ki = keep.gameObject.AddComponent<UnityEngine.UI.Image>();
        Kit(ki, "T_Kit_Card"); ki.color = Color.white;
        var kh = keep.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); kh.padding = new RectOffset(24, 16, 8, 8); kh.childForceExpandHeight = false; kh.childControlHeight = false;
        keep.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 80;
    }

    static void Pill(UnityEngine.UI.Button b, string colour)
    {
        var img = (UnityEngine.UI.Image)b.targetGraphic;
        Kit(img, $"T_Kit_Pill{colour}"); img.color = Color.white;
        b.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
        var st = new UnityEngine.UI.SpriteState
        {
            highlightedSprite = Get($"T_Kit_Pill{colour}Focus"), selectedSprite = Get($"T_Kit_Pill{colour}Focus"),
            pressedSprite = Get($"T_Kit_Pill{colour}Pressed"), disabledSprite = Get("T_Kit_PillDisabled"),
        };
        b.spriteState = st;
        var label = b.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (label) label.color = colour == "Cream" ? Palette.ElfLeather : Palette.Walls; // never ink on green (Game art)
        Shadow(b.gameObject);
        if (!b.GetComponent<ElfWorkshop.GiftButton>()) b.gameObject.AddComponent<ElfWorkshop.GiftButton>();
    }

    static void SetStates(SerializedProperty p, string colour)
    {
        p.FindPropertyRelative("m_HighlightedSprite").objectReferenceValue = Get($"T_Kit_Pill{colour}Focus");
        p.FindPropertyRelative("m_SelectedSprite").objectReferenceValue = Get($"T_Kit_Pill{colour}Focus");
        p.FindPropertyRelative("m_PressedSprite").objectReferenceValue = Get($"T_Kit_Pill{colour}Pressed");
        p.FindPropertyRelative("m_DisabledSprite").objectReferenceValue = Get("T_Kit_PillDisabled");
    }

    // Kit sprites are 2x: tiled so stitches repeat, multiplier 2 so 2 texels = 1 UI pixel.
    static void Kit(UnityEngine.UI.Image img, string sprite)
    {
        img.sprite = Get(sprite); img.type = UnityEngine.UI.Image.Type.Tiled; img.pixelsPerUnitMultiplier = 2f; img.fillCenter = true;
    }

    static void Shadow(GameObject go)
    {
        var sh = go.GetComponent<UnityEngine.UI.Shadow>(); if (!sh) sh = go.AddComponent<UnityEngine.UI.Shadow>();
        sh.effectColor = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.45f);
        sh.effectDistance = new Vector2(0, -8);
    }

    static Transform Find(Transform root, string n)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }

    // ---------- shapes (signed distance, 1-texel anti-aliasing) ----------

    static float RoundRect(Vector2 p, Vector2 min, Vector2 max, float r)
    {
        var c = (min + max) * 0.5f; var h = (max - min) * 0.5f - new Vector2(r, r);
        var q = new Vector2(Mathf.Abs(p.x - c.x) - h.x, Mathf.Abs(p.y - c.y) - h.y);
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
    }

    static float Cover(float d) => Mathf.Clamp01(0.5f - d); // 1 inside, 0 outside, AA edge

    // Arc length along a rounded-rect path, clockwise from the top-left end of the top edge (for dash phase).
    static float PathS(Vector2 p, Vector2 min, Vector2 max, float r)
    {
        float w = max.x - min.x - 2 * r, h = max.y - min.y - 2 * r, a = Mathf.PI * 0.5f * r;
        float l = min.x + r, rr = max.x - r, b = min.y + r, t = max.y - r; // y up: top = max.y
        if (p.x >= l && p.x <= rr && p.y > (min.y + max.y) * 0.5f) return p.x - l;                         // top
        if (p.x > rr && p.y >= t) return w + Angle(p, new Vector2(rr, t), 90f) * r;                         // top-right arc
        if (p.x > (min.x + max.x) * 0.5f && p.y >= b && p.y <= t) return w + a + (t - p.y);                // right
        if (p.x > rr && p.y < b) return w + a + h + Angle(p, new Vector2(rr, b), 0f) * r;                   // bottom-right arc
        if (p.x >= l && p.x <= rr) return w + 2 * a + h + (rr - p.x);                                        // bottom (right to left)
        if (p.x < l && p.y < b) return 2 * w + 2 * a + h + Angle(p, new Vector2(l, b), -90f) * r;           // bottom-left arc
        if (p.y >= b && p.y <= t) return 2 * w + 3 * a + h + (p.y - b);                                      // left (bottom to top)
        return 2 * w + 3 * a + 2 * h + Angle(p, new Vector2(l, t), 180f) * r;                               // top-left arc
    }

    // Clockwise angle (radians, 0..pi/2) from the arc's start direction, for the arc centred at c.
    static float Angle(Vector2 p, Vector2 c, float startDeg)
    {
        float ang = Mathf.Atan2(p.y - c.y, p.x - c.x) * Mathf.Rad2Deg; // ccw from +x
        float cw = Mathf.DeltaAngle(ang, startDeg);                     // how far clockwise from start
        return Mathf.Clamp(cw, 0f, 90f) * Mathf.Deg2Rad;
    }

    static float Grain(int x, int y, bool felt, int period)
    {
        // Periodic so tiled centres stay seamless. Felt = 3-texel blobs, paper = fine speckle. ±6% max.
        int cell = felt ? 3 : 1;
        int gx = (x / cell) % (period / cell), gy = (y / cell) % (period / cell);
        uint hsh = (uint)(gx * 73856093) ^ (uint)(gy * 19349663) ^ (felt ? 0x9E3779B9u : 0x85EBCA6Bu);
        hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
        return ((hsh & 0xFFFF) / 65535f * 2f - 1f) * (felt ? 0.06f : 0.04f);
    }

    static Color Shade(Color c, float g) => new Color(Mathf.Clamp01(c.r * (1 + g)), Mathf.Clamp01(c.g * (1 + g)), Mathf.Clamp01(c.b * (1 + g)), c.a);

    static Texture2D Panel(int w, int h, Color fill, bool stitch, bool felt) => Draw(w, h, R, fill, felt, stitch, Outline, 1f, Period * 4);

    static Texture2D Pill(int w, int h, Color fill, bool felt, bool ring, float alpha, int outline = Outline)
        => Draw(w, h, h / 2f, fill, felt, ring, outline, alpha, Period * 4);

    static Texture2D Box(int s, float r) => Draw(s, s, r, Palette.Walls, false, false, Outline, 1f, s);

    static Texture2D Draw(int w, int hgt, float radius, Color fill, bool felt, bool stitch, int outline, float alpha, int grainPeriod)
    {
        var tex = new Texture2D(w, hgt, TextureFormat.RGBA32, false);
        var px = new Color[w * hgt];
        var min = new Vector2(0.5f, 0.5f); var max = new Vector2(w - 0.5f, hgt - 0.5f);
        float sr = Mathf.Max(radius - StitchInset, 2f);
        var smin = min + Vector2.one * StitchInset; var smax = max - Vector2.one * StitchInset;
        var ink = Palette.ElfLeather;
        var thread = fill.grayscale < 0.5f ? Palette.Walls : ink; // cream thread on felt, ink thread on paper
        for (int y = 0; y < hgt; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = RoundRect(p, min, max, radius);
                float shape = Cover(d);
                if (shape <= 0f) { px[y * w + x] = Color.clear; continue; }
                float inner = Cover(d + outline);                 // inside the outline band
                var c = Color.Lerp(ink, Shade(fill, Grain(x, y, felt, grainPeriod)), inner);
                if (stitch && inner > 0f)
                {
                    float ds = Mathf.Abs(RoundRect(p, smin, smax, sr)) - StitchW * 0.5f;
                    float on = Cover(ds);
                    if (on > 0f)
                    {
                        float s = PathS(p, smin, smax, sr) % Period;
                        float dash = Mathf.Clamp01(Mathf.Min(s, Dash - s) + 0.5f); // AA at dash ends
                        c = Color.Lerp(c, thread, on * dash * (thread == ink ? 0.6f : 0.85f));
                    }
                }
                c.a = shape * alpha;
                px[y * w + x] = c;
            }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    static Texture2D Check(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        Vector2 a = new Vector2(0.22f, 0.52f) * s, b = new Vector2(0.42f, 0.30f) * s, c = new Vector2(0.80f, 0.74f) * s;
        float half = s * 0.075f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(Seg(p, a, b), Seg(p, b, c)) - half;
                var col = Palette.ElfLeather; col.a = Cover(d);
                px[y * s + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        var pa = p - a; var ba = b - a; float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
        return (pa - ba * t).magnitude;
    }

    // ---------- import ----------

    static readonly Dictionary<string, int> Borders = new Dictionary<string, int>();

    static string Save(string name, Texture2D tex, int border)
    {
        string path = $"{Dir}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        Borders[path] = border;
        return path;
    }

    static void Import(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed; // flat shapes band badly under block compression
        int b = Borders.TryGetValue(path, out var v) ? v : 0;
        ti.spriteBorder = new Vector4(b, b, b, b);
        ti.SaveAndReimport();
    }

    public static Sprite Get(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/{name}.png");
}
