using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Game Dev's placeholder builder for UI_Pause and UI_Settings (Particle & UI restyles the prefabs afterwards;
// re-running this overwrites them, so only run it before their restyle).
// unity command script run --file AgentScripts/GameDevScreens.cs --entry GameDevScreens.Build
public static class GameDevScreens
{
    static TMP_FontAsset font;
    static readonly Color Panel = new Color(0.95f, 0.89f, 0.78f), Ink = new Color(0.24f, 0.13f, 0.08f), Dim = new Color(0f, 0f, 0f, 0.45f), Btn = new Color(0.86f, 0.75f, 0.58f);

    public static string Build()
    {
        var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/UI/UI_HUD.prefab");
        font = hud ? hud.GetComponent<ElfWorkshop.HudRefs>().bannerText.font : TMP_Settings.defaultFontAsset;
        var pause = Save(BuildPause(), "Assets/Art/Prefabs/UI/UI_Pause.prefab");
        var settings = Save(BuildSettings(), "Assets/Art/Prefabs/UI/UI_Settings.prefab");

        const string gameplayPath = "Assets/Prefabs/Gameplay.prefab";
        var root = PrefabUtility.LoadPrefabContents(gameplayPath);
        var so = new SerializedObject(root.GetComponentInChildren<ElfWorkshop.NightFlow>(true));
        so.FindProperty("pausePrefab").objectReferenceValue = pause.GetComponent<ElfWorkshop.PauseMenu>();
        so.FindProperty("settingsPrefab").objectReferenceValue = settings.GetComponent<ElfWorkshop.SettingsScreen>();
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, gameplayPath);
        PrefabUtility.UnloadPrefabContents(root);
        return "UI_Pause + UI_Settings built and wired into Gameplay.prefab";
    }

    static GameObject Save(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject BuildPause()
    {
        var root = Screen("UI_Pause"); root.AddComponent<ElfWorkshop.PauseMenu>();
        var panel = Box("panel", root.transform, new Vector2(560, 600), Panel);
        var v = panel.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(30, 30, 30, 30); v.spacing = 14; v.childControlHeight = v.childControlWidth = true; v.childForceExpandHeight = false;
        Text("pause_title", panel.transform, "Paused", 52);
        Button("btn_resume", panel.transform, "Resume   Esc");
        Button("btn_settings", panel.transform, "Settings");
        Button("btn_invite", panel.transform, "Invite friends");
        Button("btn_leave_night", panel.transform, "Leave the night");
        Button("btn_quit_desktop", panel.transform, "Quit to desktop");
        Text("pause_online", panel.transform, "The round keeps going for the other elves!", 24);
        return root;
    }

    static GameObject BuildSettings()
    {
        var root = Screen("UI_Settings"); root.AddComponent<ElfWorkshop.SettingsScreen>();
        var panel = Box("panel", root.transform, new Vector2(1180, 820), Panel);
        var v = panel.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(30, 30, 24, 24); v.spacing = 12; v.childControlHeight = v.childControlWidth = true; v.childForceExpandHeight = false;

        var header = Row("header", panel.transform, 64);
        Text("settings_title", header.transform, "Settings", 44);
        foreach (var (n, l) in new[] { ("tab_graphics", "Graphics"), ("tab_audio", "Audio"), ("tab_controls", "Controls"), ("tab_accessibility", "Accessibility") }) Button(n, header.transform, l);
        Button("btn_back", header.transform, "Back");

        var content = new GameObject("content", typeof(RectTransform));
        content.transform.SetParent(panel.transform, false);
        var cv = content.AddComponent<VerticalLayoutGroup>(); cv.spacing = 8; cv.childControlHeight = cv.childControlWidth = true; cv.childForceExpandHeight = false;
        content.AddComponent<LayoutElement>().flexibleHeight = 1;

        var rs = Row("RowSlider", content.transform, 56); Text("Label", rs.transform, "Label", 28).alignment = TextAlignmentOptions.Left;
        var slider = DefaultControls.CreateSlider(new DefaultControls.Resources()); slider.transform.SetParent(rs.transform, false); slider.AddComponent<LayoutElement>().preferredWidth = 420;
        Text("Value", rs.transform, "0", 28);
        var rt = Row("RowToggle", content.transform, 56); Text("Label", rt.transform, "Label", 28).alignment = TextAlignmentOptions.Left;
        var toggle = DefaultControls.CreateToggle(new DefaultControls.Resources()); toggle.transform.SetParent(rt.transform, false); toggle.AddComponent<LayoutElement>().preferredWidth = 60;
        Object.DestroyImmediate(toggle.transform.Find("Label").gameObject); // the row has its own label
        var rc = Row("RowChoice", content.transform, 56); Text("Label", rc.transform, "Label", 28).alignment = TextAlignmentOptions.Left;
        Button("btn_prev", rc.transform, "<"); Text("Value", rc.transform, "Value", 28); Button("btn_next", rc.transform, ">");

        var footer = Row("footer", panel.transform, 60);
        Button("btn_reset_tab", footer.transform, "Reset tab"); Button("btn_apply", footer.transform, "Apply");
        var keep = Row("keep_settings", panel.transform, 60);
        Text("keep_text", keep.transform, "Keep these settings? 10", 28); Button("btn_keep", keep.transform, "Keep"); Button("btn_revert", keep.transform, "Revert");
        return root;
    }

    // ---- tiny uGUI helpers ----
    static GameObject Screen(string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = Dim;
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector2 size, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false); ((RectTransform)go.transform).sizeDelta = size;
        go.GetComponent<Image>().color = c;
        return go;
    }

    static GameObject Row(string name, Transform parent, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var hl = go.GetComponent<HorizontalLayoutGroup>(); hl.spacing = 12; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childAlignment = TextAnchor.MiddleLeft;
        go.GetComponent<LayoutElement>().preferredHeight = h;
        return go;
    }

    static TMP_Text Text(string name, Transform parent, string text, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>(); t.font = font; t.fontSize = size; t.color = Ink; t.text = text; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        go.AddComponent<LayoutElement>().flexibleWidth = 1;
        return t;
    }

    static Button Button(string name, Transform parent, string label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = Btn;
        var le = go.GetComponent<LayoutElement>(); le.preferredHeight = 52; le.minWidth = 64; le.preferredWidth = Mathf.Max(64, label.Length * 18 + 30);
        var t = Text("Label", go.transform, label, 26); var trt = (RectTransform)t.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
        Object.DestroyImmediate(t.GetComponent<LayoutElement>());
        return go.GetComponent<Button>();
    }
}
