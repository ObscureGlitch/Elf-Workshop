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
            made.Add(Save(Rewire()));
            made.Add(Save(Gears()));
            made.Add(Save(AwardCardPrefab(hats)));
            made.Add(Save(QuotaBar()));
            made.Add(Save(Cancelled()));
            made.Add(Save(Shop()));
            made.Add(Save(Inventory()));
            for (int i = 0; i < 4; i++) made.Add(Save(MoodChip(moods[i], Palette.Moods[i], SpriteAt($"T_Mood_{moods[i]}.png", Vector4.zero))));
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // ---------- screens ----------

    // Full-screen title over the live 3D workshop: garland, drawn logo, three round icon buttons with one word each,
    // a gift-tag code box, keycap/mouse pictograms instead of a controls sentence, drifting snowflakes.
    static RectTransform TitleMenu()
    {
        var root = Stretch(Rect("UI_TitleMenu", null));
        var garland = Img("Garland", root, SpriteAt("T_Garland.png", Vector4.zero), new Vector2(1920, 140), Vector2.zero);
        garland.rectTransform.anchorMin = new Vector2(0, 1); garland.rectTransform.anchorMax = new Vector2(1, 1); garland.rectTransform.pivot = new Vector2(0.5f, 1);
        garland.rectTransform.sizeDelta = new Vector2(0, 140); garland.preserveAspect = false; garland.type = Image.Type.Tiled;
        var flake = SpriteAt("T_Snowflake.png", Vector4.zero);
        var rnd = new System.Random(3);
        for (int i = 0; i < 14; i++)
        {
            var f = Img("Snowflake", root, flake, Vector2.one * (24 + rnd.Next(30)), new Vector2(rnd.Next(-930, 930), rnd.Next(-500, 500)));
            f.color = new Color(1, 1, 1, 0.55f + (float)rnd.NextDouble() * 0.35f);
            Wobble(f.gameObject, bob: 0f, wiggle: 30f, fall: 25f + rnd.Next(30), hover: 1f);
        }
        var logo = Img("Logo", root, SpriteAt("T_Logo.png", Vector4.zero), new Vector2(1100, 420), new Vector2(0, 250));
        Wobble(logo.gameObject, bob: 8f, wiggle: 1.5f, fall: 0f, hover: 1f);

        ArtButton("Btn_Solo", root, "T_Btn_Solo.png", "Solo", new Vector2(-330, -110));
        ArtButton("Btn_Host", root, "T_Btn_Host.png", "Host", new Vector2(0, -110));
        ArtButton("Btn_Join", root, "T_Btn_Join.png", "Join", new Vector2(330, -110));
        CodeInput(root, new Vector2(240, 84), new Vector2(330, -330));   // below the "Join" label
        var elves = Text("ElfCount", root, "2 elves", 34, Palette.Walls, new Vector2(240, 60));   // Game Dev fills it (hot-seat count, 1-4 keys)
        elves.rectTransform.anchoredPosition = new Vector2(-330, -330); elves.outlineWidth = 0.25f; elves.outlineColor = Palette.ElfLeather;

        // Controls as pictures: keycaps and mouse buttons with a tiny pictogram word under each group.
        var controls = Rect("Controls", root);
        controls.anchoredPosition = new Vector2(0, -455);
        void Key(string sprite, Vector2 size, float x) => Img(sprite, controls, SpriteAt(sprite + ".png", Vector4.zero), size, new Vector2(x, 0));
        void Hint(string word, float x) { var t = Text(word, controls, word, 24, Palette.Walls, new Vector2(160, 30)); t.rectTransform.anchoredPosition = new Vector2(x, -58); t.outlineWidth = 0.25f; t.outlineColor = Palette.ElfLeather; }
        Key("T_Key_W", new Vector2(64, 64), -620); Key("T_Key_A", new Vector2(64, 64), -550); Key("T_Key_S", new Vector2(64, 64), -480); Key("T_Key_D", new Vector2(64, 64), -410); Hint("move", -515);
        Key("T_Key_E", new Vector2(64, 64), -230); Hint("grab", -230);
        Key("T_Mouse_L", new Vector2(56, 78), -40); Hint("fold", -40);
        Key("T_Mouse_R", new Vector2(56, 78), 140); Hint("tape", 140);
        Key("T_Key_Space", new Vector2(150, 68), 360); Hint("start", 360);
        return root;
    }

    // Lobby: the code on four gift tiles (CodeTiles mirrors CodeText, which stays hidden), hats on plinths, a round play button.
    static RectTransform Lobby(Sprite[] hats)
    {
        var root = Panel("UI_Lobby", null, new Vector2(1060, 640), Vector2.zero);
        var code = Text("CodeText", root, "ABCD", 10, Palette.Props, new Vector2(10, 10));
        code.enabled = false;   // Game Dev writes here; the tiles show it
        var tileSprite = SpriteAt("T_GiftTile.png", Vector4.zero);
        var letters = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            var tile = Img($"Code Tile {i + 1}", root, tileSprite, new Vector2(140, 150), new Vector2(-240 + i * 160, 175));
            letters[i] = Text("Letter", tile.transform, "?", 72, Palette.ElfLeather, new Vector2(100, 90));
            letters[i].rectTransform.anchoredPosition = new Vector2(0, -12);
            letters[i].fontStyle = FontStyles.Bold;
        }
        var tiles = root.gameObject.AddComponent<ElfWorkshop.CodeTiles>();
        var so = new SerializedObject(tiles);
        so.FindProperty("source").objectReferenceValue = code;
        var arr = so.FindProperty("letters"); arr.arraySize = 4;
        for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = letters[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        var plinth = SpriteAt("T_Dot.png", Vector4.zero);
        for (int i = 0; i < 4; i++)
        {
            var slot = Rect($"Slot_P{i + 1}", root);
            slot.sizeDelta = new Vector2(210, 230);
            slot.anchoredPosition = new Vector2(-345 + i * 230, -55);
            slot.gameObject.AddComponent<CanvasGroup>();
            Img("Plinth", slot, plinth, new Vector2(170, 40), new Vector2(0, -25), new Color(Palette.ElfLeather.r, Palette.ElfLeather.g, Palette.ElfLeather.b, 0.25f)).preserveAspect = false;
            var hat = Img("Hat", slot, hats[i], new Vector2(150, 150), new Vector2(0, 40));
            Wobble(hat.gameObject, bob: 5f, wiggle: 3f, fall: 0f, hover: 1f);
            var name = Text("Name", slot, Names[i], 30, Palette.ElfLeather, new Vector2(210, 44));
            name.rectTransform.anchoredPosition = new Vector2(0, -70);
            var status = Text("Status", slot, "...", 26, Palette.Shadow, new Vector2(210, 36));
            status.rectTransform.anchoredPosition = new Vector2(0, -104);
        }
        ArtButton("Btn_Start", root, "T_Btn_Play.png", "", new Vector2(0, -255)).GetComponent<RectTransform>().sizeDelta = new Vector2(150, 150);
        return root;
    }

    // Top-right corner: four rows of hat + name + score. Game Dev hides rows for empty seats.
    static RectTransform MiniScoreboard(Sprite[] hats)
    {
        var root = Panel("UI_MiniScoreboard", null, new Vector2(330, 300), Vector2.zero);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 1);
        root.anchoredPosition = new Vector2(-24, -24);
        for (int i = 0; i < 4; i++)
        {
            var row = Rect($"Row_P{i + 1}", root);
            row.sizeDelta = new Vector2(290, 60);
            row.anchoredPosition = new Vector2(0, 99 - i * 66);
            Img("Hat", row, hats[i], new Vector2(60, 60), new Vector2(-105, 0));
            var name = Text("Name", row, Names[i], 1, Palette.ElfLeather, new Vector2(10, 10));
            name.enabled = false;   // the hat says who it is; kept so Game Dev's wiring still finds it
            var score = Text("Score", row, "0", 44, Palette.ElfLeather, new Vector2(170, 56));
            score.rectTransform.anchoredPosition = new Vector2(45, 0);
            score.alignment = TextAlignmentOptions.Right;
            score.fontStyle = FontStyles.Bold;
        }
        return root;
    }

    // Waiting: a wobbling hourglass and a short line, bottom centre.
    static RectTransform Waiting()
    {
        var root = Panel("UI_Waiting", null, new Vector2(420, 110), Vector2.zero);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0, 140);
        var glass = Img("Hourglass", root, SpriteAt("T_Hourglass.png", Vector4.zero), new Vector2(70, 88), new Vector2(-140, 0));
        Wobble(glass.gameObject, bob: 0f, wiggle: 18f, fall: 0f, hover: 1f);
        Text("Label", root, "Waiting...", 40, Palette.ElfLeather, new Vector2(280, 70)).rectTransform.anchoredPosition = new Vector2(40, 0);
        return root;
    }

    // Emergency mini-game #1. RewirePanel builds its own wires and sockets on Open(); this wires its sprites.
    static RectTransform Rewire()
    {
        var root = Rect("UI_Rewire", null);
        root.sizeDelta = new Vector2(900, 640);
        var panel = root.gameObject.AddComponent<ElfWorkshop.RewirePanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("panelSprite").objectReferenceValue = SpriteAt("T_FixPanel.png", Vector4.zero);
        so.FindProperty("socketSprite").objectReferenceValue = SpriteAt("T_Socket.png", Vector4.zero);
        so.FindProperty("plugSprite").objectReferenceValue = SpriteAt("T_Plug.png", Vector4.zero);
        var shapes = so.FindProperty("shapeSprites"); shapes.arraySize = 4;
        string[] names = { "Circle", "Star", "Square", "Triangle" };
        for (int i = 0; i < 4; i++) shapes.GetArrayElementAtIndex(i).objectReferenceValue = SpriteAt($"T_Shape_{names[i]}.png", Vector4.zero);
        so.ApplyModifiedPropertiesWithoutUndo();
        root.gameObject.SetActive(false);   // Game Dev calls Open() when the belt breaks
        return root;
    }

    // Emergency mini-game #2.
    static RectTransform Gears()
    {
        var root = Rect("UI_Gears", null);
        root.sizeDelta = new Vector2(900, 640);
        var panel = root.gameObject.AddComponent<ElfWorkshop.GearsPanel>();
        var so = new SerializedObject(panel);
        so.FindProperty("panelSprite").objectReferenceValue = SpriteAt("T_FixPanel.png", Vector4.zero);
        so.FindProperty("gearSprite").objectReferenceValue = SpriteAt("T_Gear.png", Vector4.zero);
        so.ApplyModifiedPropertiesWithoutUndo();
        root.gameObject.SetActive(false);
        return root;
    }

    // End-of-night award card: gift tag, title on the red ribbon, big icon, one funny line, winner's hat and name.
    static RectTransform AwardCardPrefab(Sprite[] hats)
    {
        var root = Rect("UI_AwardCard", null);
        root.sizeDelta = new Vector2(390, 480);
        root.pivot = new Vector2(0.5f, 1f);   // hangs from its string
        var bg = root.gameObject.AddComponent<Image>(); bg.sprite = SpriteAt("T_AwardCard.png", Vector4.zero); bg.preserveAspect = true; bg.raycastTarget = false;
        var icon = Img("Icon", root, null, new Vector2(150, 150), new Vector2(0, 125));   // between the tag hole and the ribbon
        var title = Text("Title", root, "Paper Goblin", 34, Palette.Walls, new Vector2(300, 56));
        title.rectTransform.anchoredPosition = new Vector2(0, 2); title.fontStyle = FontStyles.Bold;
        title.enableAutoSizing = true; title.fontSizeMin = 20; title.fontSizeMax = 34;
        var blurb = Text("Blurb", root, "Used paper like it was free.", 24, Palette.ElfLeather, new Vector2(300, 90));
        blurb.rectTransform.anchoredPosition = new Vector2(0, -80); blurb.textWrappingMode = TextWrappingModes.Normal;
        var hat = Img("Hat", root, hats[0], new Vector2(64, 64), new Vector2(-90, -175));
        var winner = Text("Winner", root, "Red Elf", 30, Palette.Props, new Vector2(220, 50));
        winner.rectTransform.anchoredPosition = new Vector2(30, -175); winner.fontStyle = FontStyles.Bold;
        // Children are anchored to the card's centre (anchor 0.5, 0.5), not its top pivot, so no extra offset here.
        var card = root.gameObject.AddComponent<ElfWorkshop.AwardCard>();
        var so = new SerializedObject(card);
        so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("hat").objectReferenceValue = hat;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("blurb").objectReferenceValue = blurb;
        so.FindProperty("winner").objectReferenceValue = winner;
        string[] keys = { "Butterfingers", "Fixer", "PaperGoblin", "NeatFreak", "SpeedElf", "CandyCaneHunter", "Chatterbox" };
        var ic = so.FindProperty("icons"); ic.arraySize = keys.Length;
        for (int i = 0; i < keys.Length; i++) ic.GetArrayElementAtIndex(i).objectReferenceValue = SpriteAt($"T_Award_{keys[i]}.png", Vector4.zero);
        var hp = so.FindProperty("hats"); hp.arraySize = 4;
        for (int i = 0; i < 4; i++) hp.GetArrayElementAtIndex(i).objectReferenceValue = hats[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        icon.sprite = SpriteAt("T_Award_PaperGoblin.png", Vector4.zero);
        return root;
    }

    // ---------- economy: quota bar, "Christmas is cancelled", Santa's Shop, inventory strip ----------

    // Team quota bar, top centre: candy-cane frame, gold fill (Image Filled), coin on the left, label on the bar.
    static RectTransform QuotaBar()
    {
        var root = Rect("UI_QuotaBar", null);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(760, 96); root.anchoredPosition = new Vector2(0, -20);
        var frame = Img("Frame", root, SpriteAt("T_QuotaFrame.png", new Vector4(44, 44, 44, 44)), new Vector2(760, 96), Vector2.zero);
        frame.type = Image.Type.Sliced; frame.preserveAspect = false;
        var fill = Img("Fill", root, SpriteAt("T_QuotaFill.png", Vector4.zero), new Vector2(700, 56), new Vector2(10, 0));
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0.35f; fill.preserveAspect = false;
        var coin = Img("Coin", root, SpriteAt("T_Coin.png", Vector4.zero), new Vector2(110, 110), new Vector2(-370, 0));
        var label = Text("Label", root, "Team: 0 of 100 coins", 34, Palette.Walls, new Vector2(640, 56));
        label.rectTransform.anchoredPosition = new Vector2(20, 0); label.fontStyle = FontStyles.Bold;
        label.outlineWidth = 0.3f; label.outlineColor = Palette.ElfLeather;
        var q = root.gameObject.AddComponent<ElfWorkshop.QuotaBar>();
        var so = new SerializedObject(q);
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("coin").objectReferenceValue = coin.rectTransform;
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // Soft fail: dim the screen, a flopped crying Santa hat (never Santa), a broken bauble, big title and three short lines.
    static RectTransform Cancelled()
    {
        var root = Stretch(Rect("UI_Cancelled", null));
        var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(0.08f, 0.09f, 0.16f, 0.78f);
        var flake = SpriteAt("T_Snowflake.png", Vector4.zero);
        var rnd = new System.Random(9);
        for (int i = 0; i < 10; i++)
        {
            var f = Img("Snowflake", root, flake, Vector2.one * (20 + rnd.Next(26)), new Vector2(rnd.Next(-900, 900), rnd.Next(-500, 500)));
            f.color = new Color(1, 1, 1, 0.5f);
            Wobble(f.gameObject, bob: 0f, wiggle: 30f, fall: 30f, hover: 1f);
        }
        var hat = Img("Sad Hat", root, SpriteAt("T_SadHat.png", Vector4.zero), new Vector2(420, 360), new Vector2(0, 170));
        Wobble(hat.gameObject, bob: 4f, wiggle: 3f, fall: 0f, hover: 1f);
        Img("Broken Bauble", root, SpriteAt("T_BrokenBauble.png", Vector4.zero), new Vector2(120, 120), new Vector2(300, 60)).transform.localRotation = Quaternion.Euler(0, 0, -20);
        var title = Text("Title", root, "CHRISTMAS IS CANCELLED", 84, Palette.Props, new Vector2(1500, 110));
        title.rectTransform.anchoredPosition = new Vector2(0, -60); title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.25f; title.outlineColor = Palette.Walls;
        var line = Text("Line", root, "The team fell 20 coins short.", 40, Palette.Walls, new Vector2(1200, 60));
        line.rectTransform.anchoredPosition = new Vector2(0, -150);
        var sub = Text("Sub", root, "Santa gives you one more try.", 34, Palette.Accent, new Vector2(1200, 50));
        sub.rectTransform.anchoredPosition = new Vector2(0, -210);
        var keep = Text("Keep", root, "You keep everything you bought.", 28, new Color(1, 1, 1, 0.7f), new Vector2(1200, 44));
        keep.rectTransform.anchoredPosition = new Vector2(0, -260);
        ArtButton("Btn_Retry", root, "T_Btn_Play.png", "Again!", new Vector2(0, -360)).GetComponent<RectTransform>().sizeDelta = new Vector2(150, 150);
        return root;
    }

    // Santa's Shop between nights: title tag, wallet, four catalog cards, "start night" play button.
    // Each card: Icon, Name, Blurb, Btn_Buy/Label ("Buy · 30" with a coin), Owned (stamp, hidden by default).
    static RectTransform Shop()
    {
        var root = Stretch(Rect("UI_Shop", null));
        var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(0.12f, 0.08f, 0.06f, 0.6f);
        var garland = Img("Garland", root, SpriteAt("T_Garland.png", Vector4.zero), new Vector2(1920, 140), Vector2.zero);
        garland.rectTransform.anchorMin = new Vector2(0, 1); garland.rectTransform.anchorMax = new Vector2(1, 1); garland.rectTransform.pivot = new Vector2(0.5f, 1);
        garland.rectTransform.sizeDelta = new Vector2(0, 140); garland.preserveAspect = false; garland.type = Image.Type.Tiled;
        var titleTag = Panel("Title Tag", root, new Vector2(760, 130), new Vector2(0, 380));
        var title = Text("Title", titleTag, "Santa's Shop", 76, Palette.Props, new Vector2(700, 110));
        title.fontStyle = FontStyles.Bold;
        var wallet = Panel("Wallet", root, new Vector2(330, 90), new Vector2(0, 260));
        Img("Coin", wallet, SpriteAt("T_Coin.png", Vector4.zero), new Vector2(76, 76), new Vector2(-110, 0));
        var amount = Text("Amount", wallet, "120", 52, Palette.ElfLeather, new Vector2(200, 80));
        amount.rectTransform.anchoredPosition = new Vector2(30, 0); amount.fontStyle = FontStyles.Bold;
        var overflow = Text("Overflow", root, "+20 coins left over from the quota!", 30, Palette.Accent, new Vector2(1000, 44));
        overflow.rectTransform.anchoredPosition = new Vector2(0, 195); overflow.outlineWidth = 0.25f; overflow.outlineColor = Palette.ElfLeather;
        var items = new[] { ("BigRoll", "Big Roll", "Bigger sheets. Fewer gaps.", "40"), ("TapeGun", "Tape Gun", "Longer strips, more tape.", "40"),
                            ("HotGlue", "Hot Glue", "3 instant fixes per night.", "60"), ("StressScanner", "Stress Scanner", "Weak spots glow red.", "50") };
        var card = SpriteAt("T_ShopCard.png", Vector4.zero);
        for (int i = 0; i < items.Length; i++)
        {
            var (key, name, blurb, price) = items[i];
            var c = Rect($"Card_{key}", root);
            c.sizeDelta = new Vector2(360, 480); c.anchoredPosition = new Vector2(-600 + i * 400, -70);
            var bg = c.gameObject.AddComponent<Image>(); bg.sprite = card; bg.preserveAspect = true; bg.raycastTarget = false;
            var icon = Img("Icon", c, SpriteAt($"T_Item_{key}.png", Vector4.zero), new Vector2(190, 190), new Vector2(0, 85));
            Wobble(icon.gameObject, bob: 4f, wiggle: 3f, fall: 0f, hover: 1f);
            var n = Text("Name", c, name, 38, Palette.ElfLeather, new Vector2(320, 50)); n.rectTransform.anchoredPosition = new Vector2(0, -42); n.fontStyle = FontStyles.Bold;
            n.enableAutoSizing = true; n.fontSizeMin = 24; n.fontSizeMax = 38;
            var b = Text("Blurb", c, blurb, 24, Palette.Shadow, new Vector2(300, 60)); b.rectTransform.anchoredPosition = new Vector2(0, -92); b.textWrappingMode = TextWrappingModes.Normal;
            var buy = Button("Btn_Buy", c, $"Buy · {price}", Palette.ElfPrimary, new Vector2(270, 72), new Vector2(0, -176));
            buy.transform.Find("Label").GetComponent<RectTransform>().anchoredPosition = new Vector2(-18, 0);
            Img("Coin", buy.transform, SpriteAt("T_Coin.png", Vector4.zero), new Vector2(44, 44), new Vector2(104, 0));
            var owned = Panel("Owned", c, new Vector2(230, 70), new Vector2(0, -176));
            owned.GetComponent<Image>().color = Palette.Accent;
            var ot = Text("Label", owned, "Owned", 34, Palette.ElfLeather, new Vector2(210, 60)); ot.fontStyle = FontStyles.Bold;
            owned.localRotation = Quaternion.Euler(0, 0, -8);
            owned.gameObject.SetActive(false);   // Game Dev: show this (and hide Btn_Buy) once bought
        }
        var next = ArtButton("Btn_NextNight", root, "T_Btn_Play.png", "Next night", new Vector2(0, -350));
        next.GetComponent<RectTransform>().sizeDelta = new Vector2(140, 140);
        return root;
    }

    // HUD pocket strip, bottom centre: 5 felt slots, part pictures + checks (InventoryStrip).
    static RectTransform Inventory()
    {
        var root = Rect("UI_Inventory", null);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = new Vector2(660, 140); root.anchoredPosition = new Vector2(0, 24);
        var slot = SpriteAt("T_InvSlot.png", Vector4.zero);
        var check = SpriteAt("T_Check.png", Vector4.zero);
        var icons = new Image[5]; var checks = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            var s = Img($"Slot_{i + 1}", root, slot, new Vector2(118, 118), new Vector2(-260 + i * 130, 60));
            icons[i] = Img("Icon", s.transform, null, new Vector2(88, 88), Vector2.zero);
            icons[i].enabled = false;   // empty until InventoryStrip.Show gives it a part picture
            checks[i] = Img("Check", s.transform, check, new Vector2(42, 42), new Vector2(40, 40));
            checks[i].enabled = false;
        }
        var strip = root.gameObject.AddComponent<ElfWorkshop.InventoryStrip>();
        var so = new SerializedObject(strip);
        var ip = so.FindProperty("icons"); ip.arraySize = 5;
        var cp = so.FindProperty("checks"); cp.arraySize = 5;
        for (int i = 0; i < 5; i++) { ip.GetArrayElementAtIndex(i).objectReferenceValue = icons[i]; cp.GetArrayElementAtIndex(i).objectReferenceValue = checks[i]; }
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    // Round picture button with a one-word label underneath; hover grows it (UiWobble).
    static Button ArtButton(string name, Transform parent, string sprite, string label, Vector2 pos)
    {
        var rt = Rect(name, parent);
        rt.sizeDelta = new Vector2(220, 220); rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteAt(sprite, Vector4.zero); img.preserveAspect = true;
        var b = rt.gameObject.AddComponent<Button>();
        var cb = b.colors; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.85f, 0.85f, 0.85f); cb.selectedColor = Color.white; b.colors = cb;
        Wobble(rt.gameObject, bob: 5f, wiggle: 2f, fall: 0f, hover: 1.12f);
        if (label.Length > 0)
        {
            var t = Text("Label", rt, label, 44, Palette.Walls, new Vector2(240, 60));
            t.rectTransform.anchoredPosition = new Vector2(0, -140);
            t.fontStyle = FontStyles.Bold; t.outlineWidth = 0.3f; t.outlineColor = Palette.ElfLeather;
        }
        return b;
    }

    static void Wobble(GameObject go, float bob, float wiggle, float fall, float hover)
    {
        var w = go.AddComponent<ElfWorkshop.UiWobble>();
        var so = new SerializedObject(w);
        so.FindProperty("bob").floatValue = bob;
        so.FindProperty("wiggle").floatValue = wiggle;
        so.FindProperty("fall").floatValue = fall;
        so.FindProperty("hoverScale").floatValue = hover;
        so.ApplyModifiedPropertiesWithoutUndo();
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

    static Image Img(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 pos, Color? color = null)
    {
        var rt = Rect(name, parent);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
        img.color = color ?? Color.white;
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
        var placeholder = Text("Placeholder", area, "????", 40, new Color(Palette.ElfLeather.r, Palette.ElfLeather.g, Palette.ElfLeather.b, 0.35f), Vector2.zero);
        Stretch(placeholder.rectTransform);
        var text = Text("Text", area, "", 40, Palette.ElfLeather, Vector2.zero);
        Stretch(text.rectTransform);
        text.characterSpacing = 10f; text.fontStyle = FontStyles.Bold;

        var input = rt.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area; input.textComponent = text; input.placeholder = placeholder;
        input.characterLimit = 8;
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
