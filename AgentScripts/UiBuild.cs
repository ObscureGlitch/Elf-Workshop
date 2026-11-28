using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the online-play UI prefabs (uGUI + TMP) into Assets/Art/Prefabs/UI. Prefabs only, no scene.
// Gift-tag style from ART_DIRECTION.md §7: cream pills with chocolate outlines, chunky text, player hats.
//   unity command script run --file AgentScripts/UiBuild.cs --entry UiBuild.All
// Game Dev wires behaviour by child name (Btn_*, Input_Code, CodeText, Slot_P1..P4, Row_P1..P4, Label).
public static class UiBuild
{
    const string Dir = "Assets/Art/Prefabs/UI";
    static Scene preview;
    static Sprite pill;
    static readonly string[] Names = { "Gold Elf", "Red Elf", "Cream Elf", "Blue Elf" }; // UI Text.md, reference-sheet colors

    public static string All()
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Prefabs", "UI");
        pill = SpriteAt("T_UI_Pill.png", new Vector4(28, 28, 28, 28));
        var hats = new Sprite[4];
        for (int i = 0; i < 4; i++) hats[i] = SpriteAt($"T_Hat_P{i + 1}.png", Vector4.zero);
        string[] moods = { "Tidy", "Weird", "Rush", "Fragile" };

        preview = EditorSceneManager.NewPreviewScene();
        var made = new List<string>();
        try
        {
            made.Add(Save(TitleMenu()));
            made.Add(Save(Lobby(hats)));
            made.Add(Save(MiniScoreboard(hats)));
            made.Add(Save(Waiting()));
            for (int i = 0; i < 4; i++) made.Add(Save(MoodChip(moods[i], Palette.Moods[i], SpriteAt($"T_Mood_{moods[i]}.png", Vector4.zero))));
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // ---------- screens ----------

    // Full-screen title: logo tag, Play Solo / Host / code + Join, controls line.
    static RectTransform TitleMenu()
    {
        var root = Stretch(Rect("UI_TitleMenu", null));
        // Logo tag holds the tagline too, so it reads on any background (cream wall, navy sky, floor).
        var logo = Panel("Logo", root, new Vector2(960, 230), new Vector2(0, 300));
        Text("Title", logo, "ELF WORKSHOP", 96, Palette.ElfLeather, new Vector2(900, 130)).rectTransform.anchoredPosition = new Vector2(0, 30);
        Text("Tagline", logo, "Wrap Santa's toys before the timer runs out!", 34, Palette.Props, new Vector2(900, 50)).rectTransform.anchoredPosition = new Vector2(0, -65);

        var menu = Panel("Menu", root, new Vector2(620, 380), new Vector2(0, -70));
        Button("Btn_Solo", menu, "Solo", Palette.ElfPrimary, new Vector2(520, 90), new Vector2(0, 115));
        Button("Btn_Host", menu, "Host a night", Palette.Props, new Vector2(520, 90), new Vector2(0, 5));
        CodeInput(menu, new Vector2(200, 90), new Vector2(-160, -115));
        Button("Btn_Join", menu, "Join a night", Palette.ToyBrown, new Vector2(300, 90), new Vector2(110, -115));

        var controlsTag = Panel("ControlsTag", root, new Vector2(1560, 76), new Vector2(0, -400));
        Text("Controls", controlsTag,
            "<b>WASD</b> move   <b>Mouse</b> look   <b>E</b> pick up / place   <b>Left click</b> spray paper   <b>Right click</b> tape",
            28, Palette.ElfLeather, new Vector2(1500, 50));
        return root;
    }

    // Lobby: the join code big, then four hat slots. Empty slots: Game Dev dims them (CanvasGroup alpha 0.35) and sets Status.
    static RectTransform Lobby(Sprite[] hats)
    {
        var root = Panel("UI_Lobby", null, new Vector2(1000, 620), Vector2.zero);
        Text("CodeLabel", root, "Your code:", 34, Palette.ElfLeather, new Vector2(600, 50)).rectTransform.anchoredPosition = new Vector2(0, 240);
        var code = Text("CodeText", root, "ABCD", 120, Palette.Props, new Vector2(800, 140));
        code.rectTransform.anchoredPosition = new Vector2(0, 150);
        code.characterSpacing = 18f;
        for (int i = 0; i < 4; i++)
        {
            var slot = Rect($"Slot_P{i + 1}", root);
            slot.sizeDelta = new Vector2(200, 230);
            slot.anchoredPosition = new Vector2(-330 + i * 220, -40);
            slot.gameObject.AddComponent<CanvasGroup>();
            Img("Hat", slot, hats[i], new Vector2(150, 150), new Vector2(0, 40));
            var name = Text("Name", slot, Names[i], 34, Palette.ElfLeather, new Vector2(200, 50));
            name.rectTransform.anchoredPosition = new Vector2(0, -60);
            var status = Text("Status", slot, "waiting…", 26, Palette.Shadow, new Vector2(200, 40));
            status.rectTransform.anchoredPosition = new Vector2(0, -100);
        }
        Button("Btn_Start", root, "Start the night", Palette.ElfPrimary, new Vector2(420, 84), new Vector2(0, -240));
        return root;
    }

    // Top-right corner: four rows of hat + name + score. Game Dev hides rows for empty seats.
    static RectTransform MiniScoreboard(Sprite[] hats)
    {
        var root = Panel("UI_MiniScoreboard", null, new Vector2(420, 300), Vector2.zero);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 1);
        root.anchoredPosition = new Vector2(-24, -24);
        for (int i = 0; i < 4; i++)
        {
            var row = Rect($"Row_P{i + 1}", root);
            row.sizeDelta = new Vector2(380, 60);
            row.anchoredPosition = new Vector2(0, 99 - i * 66);
            Img("Hat", row, hats[i], new Vector2(56, 56), new Vector2(-155, 0));
            var name = Text("Name", row, Names[i], 30, Palette.ElfLeather, new Vector2(180, 56));
            name.rectTransform.anchoredPosition = new Vector2(-25, 0);
            name.alignment = TextAlignmentOptions.Left;
            var score = Text("Score", row, "0", 36, Palette.ElfLeather, new Vector2(110, 56));
            score.rectTransform.anchoredPosition = new Vector2(125, 0);
            score.alignment = TextAlignmentOptions.Right;
            score.fontStyle = FontStyles.Bold;
        }
        return root;
    }

    // "Waiting for other elves…" tag, bottom centre. Game Dev toggles it while others are still wrapping.
    static RectTransform Waiting()
    {
        var root = Panel("UI_Waiting", null, new Vector2(780, 90), Vector2.zero);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0, 140);
        Text("Label", root, "Done! Waiting for other elves...", 34, Palette.ElfLeather, new Vector2(740, 70));
        return root;
    }

    // Small chip for the order banner: mood color, cream icon, cream label.
    static RectTransform MoodChip(string mood, Color color, Sprite icon)
    {
        var root = Rect($"UI_Mood_{mood}", null);
        root.sizeDelta = new Vector2(230, 64);
        var bg = root.gameObject.AddComponent<Image>();
        bg.sprite = pill; bg.type = Image.Type.Sliced; bg.color = color; bg.raycastTarget = false;
        Img("Icon", root, icon, new Vector2(48, 48), new Vector2(-75, 0));
        var label = Text("Label", root, mood, 32, Palette.Walls, new Vector2(140, 56));
        label.rectTransform.anchoredPosition = new Vector2(25, 0);
        label.fontStyle = FontStyles.Bold;
        return root;
    }

    // ---------- pieces ----------

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent) go.transform.SetParent(parent, false);
        else SceneManager.MoveGameObjectToScene(go, preview);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        return rt;
    }

    // Cream gift-tag panel (the pill sprite has the chocolate outline built in).
    static RectTransform Panel(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var rt = Rect(name, parent);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = pill; img.type = Image.Type.Sliced; img.raycastTarget = false;
        return rt;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 pos)
    {
        var rt = Rect(name, parent);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, Vector2 box)
    {
        var rt = Rect(name, parent);
        rt.sizeDelta = box;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    // Colored pill button with cream text. Hover brightens, press darkens.
    static Button Button(string name, Transform parent, string label, Color color, Vector2 size, Vector2 pos)
    {
        var rt = Rect(name, parent);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = pill; img.type = Image.Type.Sliced; img.color = color;
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        cb.selectedColor = cb.highlightedColor;
        b.colors = cb;
        var t = Text("Label", rt, label, 40, Palette.Walls, size - new Vector2(30, 10));
        t.fontStyle = FontStyles.Bold;
        return b;
    }

    // 4-letter join code (vault/Design/UI Text.md): letters and digits only.
    static TMP_InputField CodeInput(Transform parent, Vector2 size, Vector2 pos)
    {
        var rt = Rect("Input_Code", parent);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = pill; bg.type = Image.Type.Sliced; bg.color = Color.white;

        var area = Stretch(Rect("Text Area", rt));
        area.offsetMin = new Vector2(24, 8); area.offsetMax = new Vector2(-24, -8);
        area.gameObject.AddComponent<RectMask2D>();
        var placeholder = Text("Placeholder", area, "CODE", 40, new Color(Palette.ElfLeather.r, Palette.ElfLeather.g, Palette.ElfLeather.b, 0.35f), Vector2.zero);
        Stretch(placeholder.rectTransform);
        var text = Text("Text", area, "", 40, Palette.ElfLeather, Vector2.zero);
        Stretch(text.rectTransform);
        text.characterSpacing = 10f; text.fontStyle = FontStyles.Bold;

        var input = rt.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area; input.textComponent = text; input.placeholder = placeholder;
        input.characterLimit = 4;
        input.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        input.onValidateInput = null;
        input.contentType = TMP_InputField.ContentType.Alphanumeric;
        input.lineType = TMP_InputField.LineType.SingleLine;
        return input;
    }

    static Sprite SpriteAt(string file, Vector4 border)
    {
        string p = "Assets/Art/UI/" + file;
        AssetDatabase.ImportAsset(p);
        var ti = (TextureImporter)AssetImporter.GetAtPath(p);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.spriteBorder = border;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    static string Save(RectTransform root)
    {
        string path = $"{Dir}/{root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
        return path;
    }
}
