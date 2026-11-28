using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Soft "clay toy" models from the user's reference pack (output/elf-workshop-first-person-reference-pack.zip),
// built from a tiny procedural mesh kit: rounded boxes, lathes (spun profiles) and tapered tubes along curves.
// Meshes are saved as sub-assets of Assets/Art/Meshes/<Prefab>.asset; prefabs keep their old names and contracts:
//   Toy_*: Wrappable on the root, one direct child per build part WITH a collider (convex mesh), decorations without.
//   Elf_P1..P4: feet pivot, faces +Z, one CapsuleCollider on the root.   VM_*: root sits at the camera, no colliders.
//   unity command script run --file AgentScripts/Models.cs --entry Models.All     (or Models.Toys / Tools / Elves)
public static class Models
{
    const string MeshDir = "Assets/Art/Meshes", MatDir = "Assets/Art/Materials", PrefabDir = "Assets/Art/Prefabs";

    public static string All() => Toys() + "\n" + Tools() + "\n" + Elves();

    // ======================================================================================== TOYS

    public static string Toys()
    {
        var made = new List<string>();
        Build("Toy_BlockTower", BlockTower, made);
        Build("Toy_Train", Train, made);
        Build("Toy_Teddy", Teddy, made);
        Build("Toy_Rocket", Rocket, made);
        Build("Toy_Robot", Robot, made);
        return string.Join("\n", made);
    }

    static void BlockTower(Transform root)
    {
        root.gameObject.AddComponent<ElfWorkshop.Wrappable>();
        var y = Palette.ToyYellow;
        Part(root, "Big Block", () => RoundBox(new Vector3(0.5f, 0.42f, 0.46f), 0.1f), y, new Vector3(0, 0.21f, 0), Quaternion.Euler(0, 4, 0));
        Part(root, "Mid Block", () => RoundBox(new Vector3(0.44f, 0.36f, 0.4f), 0.09f), y, new Vector3(0.03f, 0.6f, 0), Quaternion.Euler(0, -9, 0));
        Part(root, "Small Block", () => RoundBox(new Vector3(0.38f, 0.32f, 0.36f), 0.08f), y, new Vector3(-0.02f, 0.94f, 0.01f), Quaternion.Euler(0, 11, 0));
    }

    static void Train(Transform root)
    {
        root.gameObject.AddComponent<ElfWorkshop.Wrappable>();
        Color red = Palette.Props, cream = Palette.Walls, green = Palette.ElfPrimary, yellow = Palette.ToyYellow, dark = Palette.Shadow;
        var along = Quaternion.Euler(90, 0, 0);   // lathe axis Y -> Z
        var side = Quaternion.Euler(0, 0, 90);    // lathe axis Y -> X

        foreach (var (name, z) in new[] { ("Wheels Back", -0.3f), ("Wheels Front", 0.28f) })
        {
            var axle = Part(root, name, null, red, new Vector3(0, 0.14f, z), Quaternion.identity);
            var box = axle.AddComponent<BoxCollider>(); box.size = new Vector3(0.66f, 0.28f, 0.28f);
            foreach (var x in new[] { -0.28f, 0.28f })
            {
                var w = Deco(axle.transform, "Wheel", Lathe(RoundCyl(0.14f, 0.09f, 0.035f), 40), green, new Vector3(x - 0.045f * Mathf.Sign(x), 0, 0), side * Quaternion.Euler(0, 0, x < 0 ? 180 : 0));
                Deco(w.transform, "Hub", Lathe(Dome(0.06f, 0.04f), 24), yellow, new Vector3(0, 0.09f, 0), Quaternion.identity);
            }
        }

        var body = Part(root, "Body", () => RoundBox(new Vector3(0.5f, 0.17f, 0.98f), 0.06f), red, new Vector3(0, 0.22f, -0.02f), Quaternion.identity,
            () => Combine((RoundBox(new Vector3(0.5f, 0.17f, 0.98f), 0.06f), Vector3.zero, Quaternion.identity),
                          (RoundBox(new Vector3(0.58f, 0.55f, 0.46f), 0.07f), new Vector3(0, 0.33f, -0.28f), Quaternion.identity)));
        var cab = Deco(body.transform, "Cab", RoundBox(new Vector3(0.5f, 0.42f, 0.38f), 0.07f), red, new Vector3(0, 0.29f, -0.28f), Quaternion.identity);
        Deco(cab.transform, "Roof", RoundBox(new Vector3(0.6f, 0.08f, 0.5f), 0.04f), red, new Vector3(0, 0.24f, 0), Quaternion.identity);
        foreach (var x in new[] { -0.252f, 0.252f })
            Deco(cab.transform, "Window", RoundBox(new Vector3(0.02f, 0.16f, 0.2f), 0.01f), dark, new Vector3(x, 0.06f, 0.01f), Quaternion.identity);
        Deco(cab.transform, "Window Front", RoundBox(new Vector3(0.34f, 0.14f, 0.02f), 0.01f), dark, new Vector3(0, 0.08f, 0.192f), Quaternion.identity);
        Deco(body.transform, "Cowcatcher", RoundBox(new Vector3(0.44f, 0.16f, 0.12f), 0.04f), red, new Vector3(0, -0.04f, 0.5f), Quaternion.Euler(35, 0, 0));

        var boiler = Part(root, "Boiler", () => Lathe(RoundCyl(0.17f, 0.5f, 0.06f), 40), cream, new Vector3(0, 0.42f, -0.06f), along);
        Deco(boiler.transform, "Cap", Lathe(RoundCyl(0.12f, 0.04f, 0.015f), 32), red, new Vector3(0, 0.5f, 0), Quaternion.identity);
        Deco(boiler.transform, "Lamp", Lathe(Dome(0.055f, 0.045f), 24), red, new Vector3(0, 0.54f, 0), Quaternion.identity);

        // Chimney: flared stack with a rolled rim, like the reference.
        Part(root, "Chimney", () => Lathe(new[] {
            new Vector2(0, 0), new Vector2(0.07f, 0), new Vector2(0.075f, 0.02f), new Vector2(0.065f, 0.12f), new Vector2(0.085f, 0.19f),
            new Vector2(0.11f, 0.22f), new Vector2(0.105f, 0.245f), new Vector2(0.08f, 0.25f), new Vector2(0, 0.25f) }, 32),
            red, new Vector3(0, 0.56f, 0.28f), Quaternion.identity);
    }

    static void Teddy(Transform root)
    {
        root.gameObject.AddComponent<ElfWorkshop.Wrappable>();
        Color fur = Palette.ToyBrown, muzzle = Color.Lerp(Palette.ToyBrown, Palette.Walls, 0.45f), dark = Palette.ElfLeather;
        Part(root, "Body", () => Lathe(Ellipse(0.29f, 0.3f), 40), fur, new Vector3(0, 0.3f, 0), Quaternion.identity);
        var head = Part(root, "Head", () => Lathe(Ellipse(0.25f, 0.235f), 40), fur, new Vector3(0, 0.78f, 0), Quaternion.identity);
        foreach (var s in new[] { -1f, 1f })
        {
            var ear = Part(root, s < 0 ? "Ear L" : "Ear R", () => Lathe(Ellipse(0.085f, 0.085f), 24), fur, new Vector3(0.17f * s, 0.98f, -0.02f), Quaternion.identity);
            ear.transform.localScale = new Vector3(1f, 1f, 0.55f);
            Deco(ear.transform, "Inner", Lathe(Ellipse(0.05f, 0.05f), 20), muzzle, new Vector3(0, -0.005f, 0.05f), Quaternion.identity).transform.localScale = new Vector3(1, 1, 0.4f);
        }
        // Face appears when the toy is whole (decorations at the root).
        Deco(root, "Muzzle", Lathe(Ellipse(0.105f, 0.08f), 28), muzzle, new Vector3(0, 0.73f, 0.19f), Quaternion.identity).transform.localScale = new Vector3(1, 1, 0.75f);
        Deco(root, "Nose", Lathe(Ellipse(0.04f, 0.03f), 20), dark, new Vector3(0, 0.765f, 0.27f), Quaternion.identity);
        Smile(root, new Vector3(0, 0.715f, 0.262f), 0.045f, dark);
        foreach (var s in new[] { -1f, 1f }) Eye(root, new Vector3(0.085f * s, 0.84f, 0.215f), 0.032f);
    }

    static void Rocket(Transform root)
    {
        root.gameObject.AddComponent<ElfWorkshop.Wrappable>();
        Color tin = Palette.ToyMetal, red = Palette.Props, navy = Palette.Backdrop, cream = Palette.Walls;
        Part(root, "Body", () => Lathe(RoundCyl(0.19f, 0.58f, 0.07f), 40), tin, new Vector3(0, 0.06f, 0), Quaternion.identity);
        foreach (var s in new[] { -1f, 1f })
        {
            // Curved fin: a flat tapered tube that sweeps out and down from the body.
            var fin = Part(root, s < 0 ? "Fin L" : "Fin R", () => Tube(t => new Vector3(Mathf.Lerp(0f, 0.17f, t) + 0.08f * Mathf.Sin(t * Mathf.PI) * 0.4f, Mathf.Lerp(0.2f, -0.12f, t * t), 0),
                t => Mathf.Lerp(0.11f, 0.05f, t) * EndRound(t, 0.12f), 18, 24, new Vector2(1f, 0.32f), Vector3.forward),
                red, new Vector3(0.16f * s, 0.2f, 0), Quaternion.Euler(0, s < 0 ? 180 : 0, 0));
        }
        var win = Part(root, "Window", () => Lathe(RoundCyl(0.095f, 0.05f, 0.02f), 32), cream, new Vector3(0, 0.43f, 0.165f), Quaternion.Euler(90, 0, 0));
        Deco(win.transform, "Glass", Lathe(Dome(0.07f, 0.035f), 28), navy, new Vector3(0, 0.05f, 0), Quaternion.identity, glossy: true);
        Part(root, "Nose", () => Lathe(Cone(0.19f, 0.32f, 0.04f, 0.035f), 40), red, new Vector3(0, 0.62f, 0), Quaternion.identity);
    }

    static void Robot(Transform root)
    {
        root.gameObject.AddComponent<ElfWorkshop.Wrappable>();
        Color tin = Palette.ToyMetal, yellow = Palette.ToyYellow, dark = Palette.ElfLeather;
        var body = Part(root, "Body", () => RoundBox(new Vector3(0.42f, 0.4f, 0.3f), 0.09f), tin, new Vector3(0, 0.26f, 0), Quaternion.identity);
        Deco(body.transform, "Button", Lathe(Dome(0.045f, 0.03f), 24), yellow, new Vector3(0, 0.03f, 0.148f), Quaternion.Euler(90, 0, 0));
        foreach (var s in new[] { -1f, 1f })
            Deco(body.transform, "Foot", RoundBox(new Vector3(0.13f, 0.08f, 0.2f), 0.035f), tin, new Vector3(0.11f * s, -0.22f, 0.02f), Quaternion.identity);
        foreach (var s in new[] { -1f, 1f })
        {
            var arm = Part(root, s < 0 ? "Arm L" : "Arm R", () => Tube(t => new Vector3(0.1f * t, -0.12f * t, 0.02f * t), t => 0.05f * EndRound(t, 0.2f), 14, 20, Vector2.one, Vector3.forward),
                tin, new Vector3(0.22f * s, 0.34f, 0), Quaternion.Euler(0, s < 0 ? 180 : 0, 0));
            Deco(arm.transform, "Hand", Lathe(Ellipse(0.055f, 0.055f), 24), yellow, new Vector3(0.11f, -0.14f, 0.02f), Quaternion.identity);
        }
        var head = Part(root, "Head", () => RoundBox(new Vector3(0.34f, 0.27f, 0.28f), 0.08f), tin, new Vector3(0, 0.64f, 0), Quaternion.identity);
        foreach (var s in new[] { -1f, 1f })
        {
            Eye(head.transform, new Vector3(0.075f * s, 0.03f, 0.14f), 0.028f);
            Deco(head.transform, "Ear Bolt", Lathe(RoundCyl(0.035f, 0.04f, 0.012f), 20), yellow, new Vector3(0.17f * s, 0, 0), Quaternion.Euler(0, 0, -90f * s));
        }
        Smile(head.transform, new Vector3(0, -0.045f, 0.142f), 0.05f, dark);
        var ant = Part(root, "Antenna", () => Tube(t => new Vector3(0, 0.11f * t, 0), t => 0.016f, 4, 12, Vector2.one, Vector3.forward), tin, new Vector3(0, 0.77f, 0), Quaternion.identity);
        Deco(ant.transform, "Ball", Lathe(Ellipse(0.045f, 0.045f), 24), yellow, new Vector3(0, 0.13f, 0), Quaternion.identity);
    }

    // ======================================================================================== FIRST-PERSON TOOLS

    public static string Tools()
    {
        var made = new List<string>();
        // Empty hands, low and wide: the carried part floats about 0.75 m out and 0.15 m low, right between them.
        Build("VM_Hands", vm =>
        {
            Hand(vm, -1f, new Vector3(-0.32f, -0.33f, 0.48f), Quaternion.Euler(-48, 18, -16));
            Hand(vm, 1f, new Vector3(0.32f, -0.33f, 0.48f), Quaternion.Euler(-48, -18, 16));
        }, made, viewModel: true);

        // Tape gun: pistol grip, red frame, the tape roll on top, a toothed cutter at the front, a strip hanging off it.
        Build("VM_Tape", vm =>
        {
            Hand(vm, -1f, new Vector3(-0.32f, -0.34f, 0.48f), Quaternion.Euler(-48, 18, -16));
            var gun = new GameObject("Tape Gun").transform;
            gun.SetParent(vm, false);
            gun.localPosition = new Vector3(0.2f, -0.2f, 0.52f);
            gun.localRotation = Quaternion.Euler(-6, -12, 0);
            Color red = Palette.Props, cream = Palette.Walls, tin = Palette.ToyMetal;
            Deco(gun, "Frame", RoundBox(new Vector3(0.05f, 0.14f, 0.2f), 0.02f), red, new Vector3(0, 0.01f, 0.02f), Quaternion.identity);
            Deco(gun, "Grip", RoundBox(new Vector3(0.045f, 0.13f, 0.06f), 0.02f), Palette.ElfLeather, new Vector3(0, -0.1f, -0.05f), Quaternion.Euler(-18, 0, 0));
            var roll = new GameObject("Tape Roll").transform;
            roll.SetParent(gun, false);
            roll.localPosition = new Vector3(0.035f, 0.07f, -0.01f);
            roll.localRotation = Quaternion.Euler(0, 0, 90);   // roll axis sideways, ring faces left/right
            Deco(roll, "Tape", Lathe(Ring(0.045f, 0.08f, 0.05f, 0.01f), 48), cream, new Vector3(0, -0.025f, 0), Quaternion.identity);
            Deco(roll, "Core", Lathe(Ring(0.036f, 0.046f, 0.054f, 0.005f), 36), Palette.ToyBrown, new Vector3(0, -0.027f, 0), Quaternion.identity);
            Deco(roll, "Hub", Lathe(RoundCyl(0.03f, 0.07f, 0.01f), 20), red, new Vector3(0, -0.035f, 0), Quaternion.identity);
            Deco(gun, "Cutter", RoundBox(new Vector3(0.06f, 0.018f, 0.03f), 0.006f), tin, new Vector3(0, -0.035f, 0.12f), Quaternion.Euler(30, 0, 0));
            for (int i = 0; i < 4; i++)   // little teeth on the cutter
                Deco(gun, "Tooth", Lathe(Cone(0.006f, 0.014f, 0.001f, 0.001f), 6), tin, new Vector3(-0.022f + i * 0.015f, -0.05f, 0.13f), Quaternion.Euler(180, 0, 0));
            Deco(gun, "Strip", Tube(t => new Vector3(0.035f, 0.07f - 0.13f * t, 0.09f + 0.04f * t), t => 0.024f, 10, 12, new Vector2(1f, 0.12f), Vector3.right),
                cream, Vector3.zero, Quaternion.identity);
            Hand(vm, 1f, new Vector3(0.2f, -0.33f, 0.47f), Quaternion.Euler(-30, -10, 8));
        }, made, viewModel: true);

        Build("VM_PaperSpray", vm =>
        {
            // Paper cannon from the reference: rounded red body, cream trim, gold star, striped roll in side brackets, front slot.
            var gun = new GameObject("Paper Cannon").transform;
            gun.SetParent(vm, false);
            gun.localPosition = new Vector3(0.22f, -0.21f, 0.5f);
            gun.localRotation = Quaternion.Euler(-4, -10, 0);
            Color red = Palette.Props, cream = Palette.Walls;
            Deco(gun, "Body", RoundBox(new Vector3(0.17f, 0.13f, 0.24f), 0.045f), red, Vector3.zero, Quaternion.identity);
            Deco(gun, "Trim", RoundBox(new Vector3(0.185f, 0.05f, 0.05f), 0.022f), cream, new Vector3(0, 0, 0.115f), Quaternion.identity);
            Deco(gun, "Slot", RoundBox(new Vector3(0.12f, 0.016f, 0.02f), 0.006f), Palette.ElfLeather, new Vector3(0, 0.0f, 0.141f), Quaternion.identity);
            Deco(gun, "Star", Star(0.032f, 0.014f, 0.012f), Palette.Accent, new Vector3(0.087f, 0.0f, 0.0f), Quaternion.Euler(0, 90, 0));
            foreach (var x in new[] { -0.07f, 0.07f })
            {
                Deco(gun, "Bracket", RoundBox(new Vector3(0.025f, 0.09f, 0.08f), 0.012f), red, new Vector3(x, 0.09f, -0.02f), Quaternion.identity);
                Deco(gun, "Knob", Lathe(Dome(0.022f, 0.016f), 16), Palette.ToyMetal, new Vector3(x * 1.2f, 0.11f, -0.02f), Quaternion.Euler(0, 0, x < 0 ? 90 : -90));
            }
            var roll = Deco(gun, "Paper Roll", Lathe(RoundCyl(0.045f, 0.13f, 0.012f), 40, uv: true), Color.white, new Vector3(-0.065f, 0.11f, -0.02f), Quaternion.Euler(0, 0, -90));
            var paper = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_GiftPaper.mat");
            if (paper) roll.GetComponent<Renderer>().sharedMaterial = paper;
            Deco(gun, "Handle", Tube(t => new Vector3(0, -0.06f - 0.07f * Mathf.Sin(t * Mathf.PI), -0.07f + 0.1f * t), t => 0.018f, 16, 14, Vector2.one, Vector3.right),
                Palette.ElfLeather, Vector3.zero, Quaternion.identity);
            Hand(vm, 1f, new Vector3(0.235f, -0.31f, 0.43f), Quaternion.Euler(-45, -15, 12));
            Hand(vm, -1f, new Vector3(0.1f, -0.28f, 0.58f), Quaternion.Euler(-40, 30, -20));
        }, made, viewModel: true);
        return string.Join("\n", made);
    }

    // First-person mitten from the reference: chunky leather mitten with a thumb, fat cream cuff, green sleeve going back.
    static Transform Hand(Transform parent, float side, Vector3 pos, Quaternion rot)
    {
        var h = new GameObject(side < 0 ? "Hand L" : "Hand R").transform;
        h.SetParent(parent, false);
        h.localPosition = pos + Vector3.up * 0.015f; h.localRotation = rot;
        h.localScale = Vector3.one * 1.15f; // chunkier, closer to 04-first-person-hands
        var back = Quaternion.Euler(-90, 0, 0); // lathe axis Y -> -Z (toward the camera)
        Deco(h, "Sleeve", Lathe(new[] { new Vector2(0, 0), new Vector2(0.055f, 0), new Vector2(0.062f, 0.08f), new Vector2(0.07f, 0.2f), new Vector2(0.072f, 0.3f), new Vector2(0, 0.3f) }, 32),
            Palette.ElfPrimary, new Vector3(0, -0.005f, -0.03f), back);
        Deco(h, "Cuff", Lathe(Torus(0.058f, 0.03f), 36), Palette.ElfSecondary, new Vector3(0, 0, -0.02f), Quaternion.Euler(90, 0, 0));
        var mitt = Deco(h, "Mitten", Lathe(Ellipse(0.065f, 0.085f), 32), Palette.ElfLeather, new Vector3(0, 0.005f, 0.075f), Quaternion.Euler(90, 0, 0));
        mitt.transform.localScale = new Vector3(1f, 1f, 0.72f);   // flatter top to bottom, like a mitten
        Deco(h, "Thumb", Tube(t => new Vector3(-0.06f * side * t, 0.025f * t, 0.05f * t), t => 0.03f * EndRound(t, 0.35f), 12, 18, Vector2.one, Vector3.up),
            Palette.ElfLeather, new Vector3(-0.04f * side, 0.005f, 0.035f), Quaternion.identity);
        return h;
    }

    // ======================================================================================== ELVES

    public static string Elves()
    {
        var made = new List<string>();
        detail = 0.5f; // elves are barely on screen in first person; half the mesh detail keeps the itch download small
        try
        {
            for (int p = 0; p < 4; p++)
            {
                int player = p;
                Build($"Elf_P{p + 1}", root =>
                {
                    Elf(root, player);
                    Accessories(root);
                    var col = root.gameObject.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0, 0.65f, 0); col.radius = 0.28f; col.height = 1.3f;
                }, made);
            }
        }
        finally { detail = 1f; }
        return string.Join("\n", made);
    }

    // Chibi elf from 01-base-elf / 02-player-variants. About 1.3 m with the hat, feet pivot, faces +Z.
    static void Elf(Transform elf, int player)
    {
        Color green = Palette.ElfPrimary, cream = Palette.ElfSecondary, leather = Palette.ElfLeather;
        Color skin = Palette.Skin[player], hair = Palette.Hair[player], band = Palette.Players[player];

        foreach (var s in new[] { -1f, 1f })
        {
            string side = s < 0 ? " L" : " R";
            // Chunky boot: rounded foot + shaft + rolled cuff.
            Deco(elf, "Boot" + side, RoundBox(new Vector3(0.15f, 0.1f, 0.22f), 0.05f), leather, new Vector3(0.095f * s, 0.05f, 0.025f), Quaternion.identity);
            Deco(elf, "Boot Shaft" + side, Lathe(RoundCyl(0.07f, 0.13f, 0.03f), 28), leather, new Vector3(0.095f * s, 0.05f, 0), Quaternion.identity);
            Deco(elf, "Boot Cuff" + side, Lathe(Torus(0.07f, 0.026f), 28), leather, new Vector3(0.095f * s, 0.18f, 0), Quaternion.identity);
            Deco(elf, "Leg" + side, Lathe(RoundCyl(0.058f, 0.16f, 0.03f), 24), green, new Vector3(0.09f * s, 0.18f, 0), Quaternion.identity);
        }

        // Tunic: a soft bell shape with a zig-zag hem, belt with a gold buckle, scalloped cream collar.
        Deco(elf, "Tunic", Lathe(new[] {
            new Vector2(0, 0.0f), new Vector2(0.25f, 0.0f), new Vector2(0.255f, 0.03f), new Vector2(0.22f, 0.14f), new Vector2(0.2f, 0.26f),
            new Vector2(0.17f, 0.34f), new Vector2(0.12f, 0.38f), new Vector2(0, 0.385f) }, 48,
            (p, a, row) => row < 0.2f ? p + Vector3.down * Zig(a, 8) * 0.05f * (1f - row / 0.2f) : p),
            green, new Vector3(0, 0.29f, 0), Quaternion.identity);
        Deco(elf, "Belt", Lathe(Ring(0.2f, 0.226f, 0.06f, 0.015f), 40), leather, new Vector3(0, 0.41f, 0), Quaternion.identity);
        var buckle = Deco(elf, "Buckle", RoundBox(new Vector3(0.09f, 0.07f, 0.025f), 0.012f), Palette.Accent, new Vector3(0, 0.44f, 0.222f), Quaternion.identity, glossy: true);
        Deco(buckle.transform, "Inset", RoundBox(new Vector3(0.05f, 0.032f, 0.01f), 0.006f), leather, new Vector3(0, 0, 0.01f), Quaternion.identity);
        Deco(elf, "Collar", Lathe(Torus(0.13f, 0.035f), 40, (p, a, row) => new Vector3(p.x, p.y, p.z) * (1f + 0.12f * Scallop(a, 9))),
            cream, new Vector3(0, 0.66f, 0), Quaternion.identity);

        foreach (var s in new[] { -1f, 1f })
        {
            string side = s < 0 ? " L" : " R";
            var arm = Deco(elf, "Arm" + side, Tube(t => new Vector3(0.12f * t, -0.17f * t, 0.03f * t), t => Mathf.Lerp(0.058f, 0.05f, t) * EndRound(t, 0.12f), 14, 22, Vector2.one, Vector3.forward),
                green, new Vector3(0.2f * s, 0.6f, 0), Quaternion.Euler(0, s < 0 ? 180 : 0, 0));
            Deco(arm.transform, "Cuff", Lathe(Torus(0.052f, 0.026f), 28), cream, new Vector3(0.11f, -0.155f, 0.027f), Quaternion.Euler(0, 0, 35));
            var mitt = Deco(arm.transform, "Mitten", Lathe(Ellipse(0.065f, 0.075f), 28), leather, new Vector3(0.135f, -0.23f, 0.03f), Quaternion.Euler(0, 0, 20));
            mitt.transform.localScale = new Vector3(0.8f, 1f, 1f);
            Deco(arm.transform, "Thumb", Lathe(Ellipse(0.028f, 0.04f), 16), leather, new Vector3(0.105f, -0.2f, 0.085f), Quaternion.Euler(-30, 0, -10));
        }

        // Head: big round head, pointy ears, rosy nose, glossy eyes with highlights, smile.
        Deco(elf, "Head", Lathe(Ellipse(0.25f, 0.24f), 48), skin, new Vector3(0, 0.9f, 0), Quaternion.identity);
        foreach (var s in new[] { -1f, 1f })
        {
            var ear = Deco(elf, s < 0 ? "Ear L" : "Ear R", Tube(t => new Vector3(0.13f * t, 0.07f * t * t, -0.03f * t), t => 0.055f * (1f - t) * EndRound(t, 0.15f) + 0.004f, 14, 20, new Vector2(1f, 0.45f), Vector3.forward),
                skin, new Vector3(0.22f * s, 0.9f, -0.01f), Quaternion.Euler(0, s < 0 ? 180 : 0, 0));
            Eye(elf, new Vector3(0.085f * s, 0.915f, 0.222f), 0.03f);
            Deco(elf, "Cheek", Lathe(Ellipse(0.035f, 0.022f), 16), Color.Lerp(skin, Palette.ElfNose, 0.55f), new Vector3(0.135f * s, 0.85f, 0.2f), Quaternion.Euler(-10, 25f * s, 0)).transform.localScale = new Vector3(1, 1, 0.4f);
        }
        Deco(elf, "Nose", Lathe(Ellipse(0.04f, 0.035f), 20), Palette.ElfNose, new Vector3(0, 0.87f, 0.25f), Quaternion.identity);
        Smile(elf, new Vector3(0, 0.82f, 0.238f), 0.05f, leather);

        // Hair: a cap of soft clumps around the back and sides, plus a fringe under the brim.
        Deco(elf, "Hair", Lathe(Ellipse(0.262f, 0.2f), 40), hair, new Vector3(0, 0.98f, -0.035f), Quaternion.identity);
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Lerp(-200f, 20f, i / 8f) * Mathf.Deg2Rad; // sweep from right side, around the back, to the left side
            var at = new Vector3(Mathf.Cos(a) * 0.215f, 0.88f + (i % 2) * 0.03f, Mathf.Sin(a) * 0.215f - 0.02f);
            if (at.z > 0.12f) continue;
            Deco(elf, "Curl", Lathe(Ellipse(0.075f, 0.07f), 20), hair, at, Quaternion.identity);
        }
        for (int i = 0; i < 4; i++)
            Deco(elf, "Fringe", Lathe(Ellipse(0.07f, 0.045f), 20), hair, new Vector3(-0.12f + i * 0.08f, 1.04f - Mathf.Abs(i - 1.5f) * 0.012f, 0.17f), Quaternion.Euler(-30, 0, (i - 1.5f) * 12f));

        // Hat: fat cream brim (band in the player's color), green felt cone that droops, gold bell(s).
        Deco(elf, "Hat Band", Lathe(Torus(0.22f, 0.06f), 48), band, new Vector3(0, 1.08f, -0.02f), Quaternion.Euler(-6, 0, 0));
        if (player == 2) Deco(elf, "Band Edge", Lathe(Torus(0.225f, 0.035f), 40), leather, new Vector3(0, 1.045f, -0.02f), Quaternion.Euler(-6, 0, 0));
        switch (player)
        {
            case 2: // upright hat with a pom-pom
                Deco(elf, "Hat", Lathe(Cone(0.22f, 0.34f, 0.04f, 0.04f), 40), green, new Vector3(0, 1.1f, -0.03f), Quaternion.Euler(-6, 0, 0));
                Deco(elf, "Pom", Lathe(Ellipse(0.075f, 0.07f), 24), cream, new Vector3(0, 1.47f, -0.06f), Quaternion.identity);
                break;
            case 3: // jester: two drooping points
                DroopHat(elf, green, -1f); DroopHat(elf, green, 1f);
                break;
            default:
                DroopHat(elf, green, 1f);
                break;
        }
    }

    // Finale toggles (ElfLook): a Golden Hat that replaces the elf's own hat, and soot smudges with a smoke puff.
    static void Accessories(Transform elf)
    {
        var own = new List<GameObject>();
        foreach (Transform c in elf)
            if (c.name.StartsWith("Hat") || c.name == "Band Edge" || c.name == "Pom") own.Add(c.gameObject);

        GameObject golden = null;
        var gh = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/GoldenHat.prefab");
        if (gh)
        {
            golden = (GameObject)PrefabUtility.InstantiatePrefab(gh, elf);
            golden.name = "Golden Hat";
            golden.transform.localPosition = new Vector3(0, 1.03f, -0.02f);
            golden.transform.localRotation = Quaternion.Euler(-6, 0, 0);
            golden.transform.localScale = Vector3.one * 0.72f;   // crown fits the elf's head like the band does
            golden.SetActive(false);
        }

        var coal = new GameObject("Coal Smudge").transform;
        coal.SetParent(elf, false);
        var soot = new Color(0.22f, 0.22f, 0.27f);
        foreach (var (pos, size) in new[] { (new Vector3(0.13f, 0.86f, 0.205f), 0.045f), (new Vector3(-0.1f, 0.97f, 0.215f), 0.035f), (new Vector3(-0.05f, 0.45f, 0.24f), 0.05f) })
            Deco(coal, "Soot", Lathe(Ellipse(size, size * 0.7f), 16), soot, pos, Quaternion.identity).transform.localScale = new Vector3(1, 1, 0.3f);
        for (int i = 0; i < 3; i++)
            Deco(coal, "Smoke", Lathe(Ellipse(0.06f - i * 0.012f, 0.055f - i * 0.01f), 16), new Color(0.75f, 0.76f, 0.8f), new Vector3(0.12f + i * 0.04f, 1.25f + i * 0.11f, -0.05f), Quaternion.identity);
        coal.gameObject.SetActive(false);

        elf.gameObject.AddComponent<ElfWorkshop.ElfLook>().Wire(golden, coal.gameObject, own.ToArray());
    }

    // Felt cone that rises, then flops over to one side and back, ending in a gold bell.
    static void DroopHat(Transform elf, Color green, float side)
    {
        Func<float, Vector3> path = t => new Vector3(side * (0.32f * t * t), 0.36f * Mathf.Sin(t * 1.9f) , -0.08f * t);
        var hat = Deco(elf, side < 0 ? "Hat L" : "Hat", Tube(path, t => Mathf.Lerp(0.2f, 0.035f, Mathf.Pow(t, 0.8f)) * EndRound(1f - t, 0.06f), 28, 32, Vector2.one, Vector3.forward),
            green, new Vector3(0, 1.1f, -0.03f), Quaternion.identity);
        var tip = path(1f);
        var bell = Deco(hat.transform, "Bell", Lathe(new[] {
            new Vector2(0, 0), new Vector2(0.03f, 0.005f), new Vector2(0.05f, 0.025f), new Vector2(0.055f, 0.05f), new Vector2(0.045f, 0.075f),
            new Vector2(0.025f, 0.09f), new Vector2(0, 0.095f) }, 24), Palette.Accent, tip + new Vector3(side * 0.01f, -0.1f, 0), Quaternion.identity, glossy: true);
        Deco(bell.transform, "Slot", RoundBox(new Vector3(0.06f, 0.008f, 0.03f), 0.004f), Palette.ElfLeather, new Vector3(0, 0.03f, 0.04f), Quaternion.identity);
    }

    // ======================================================================================== shared bits

    static void Eye(Transform parent, Vector3 at, float r)
    {
        var e = Deco(parent, "Eye", Lathe(Ellipse(r, r * 1.25f), 20), new Color(0.12f, 0.08f, 0.07f), at, Quaternion.identity, glossy: true);
        e.transform.localScale = new Vector3(1, 1, 0.6f);
        Deco(e.transform, "Shine", Lathe(Ellipse(r * 0.32f, r * 0.32f), 12), Color.white, new Vector3(r * 0.3f, r * 0.45f, r * 0.8f), Quaternion.identity);
    }

    static void Smile(Transform parent, Vector3 at, float width, Color c) =>
        Deco(parent, "Smile", Tube(t => new Vector3(Mathf.Lerp(-width, width, t), -0.35f * width * Mathf.Sin(t * Mathf.PI), 0), t => 0.008f * EndRound(t, 0.15f) + 0.002f, 14, 10, Vector2.one, Vector3.forward),
            c, at, Quaternion.identity);

    static float Zig(float a, int teeth) { float x = a / (2f * Mathf.PI) * teeth; return Mathf.Abs(x - Mathf.Floor(x) - 0.5f) * 2f; }   // 0..1 triangle wave
    static float Scallop(float a, int n) => Mathf.Abs(Mathf.Sin(a * n * 0.5f));

    // ======================================================================================== scene objects

    static string currentAsset;
    static bool firstMesh;
    static Scene preview;
    static bool vmMode;

    static void Build(string name, Action<Transform> make, List<string> made, bool viewModel = false)
    {
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Art", "Meshes");
        currentAsset = $"{MeshDir}/{name}.asset";
        AssetDatabase.DeleteAsset(currentAsset);
        firstMesh = true;
        vmMode = viewModel;
        preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);
            make(root.transform);
            if (viewModel) foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
            made.Add(name);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    // A build part: direct child of the toy root. make() runs twice: full detail for the renderer, then in
    // low-res mode for the convex MeshCollider (about 64-150 triangles; WebGL physics budget with 150 sheets).
    static GameObject Part(Transform root, string name, Func<Mesh> make, Color c, Vector3 pos, Quaternion rot, Func<Mesh> collision = null)
    {
        var go = Deco(root, name, make?.Invoke(), c, pos, rot);
        if (make == null && collision == null) return go;
        lowRes = true;
        Mesh cm;
        try { cm = (collision ?? make)(); } finally { lowRes = false; }
        cm.name = $"{root.name}_{name}_Collider";
        Store(cm);
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = cm; mc.convex = true;
        return go;
    }

    // Several low-res shapes as one collider mesh (a part whose look is made of more than one piece).
    static Mesh Combine(params (Mesh mesh, Vector3 pos, Quaternion rot)[] pieces)
    {
        var ci = new CombineInstance[pieces.Length];
        for (int i = 0; i < pieces.Length; i++) ci[i] = new CombineInstance { mesh = pieces[i].mesh, transform = Matrix4x4.TRS(pieces[i].pos, pieces[i].rot, Vector3.one) };
        var m = new Mesh(); m.CombineMeshes(ci, true, true); return m;
    }

    static bool lowRes;
    static float detail = 1f;   // < 1 thins out lathes, tubes and box bevels (used for the elves)

    // Visual only (no collider).
    static GameObject Deco(Transform parent, string name, Mesh mesh, Color c, Vector3 pos, Quaternion rot, bool glossy = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        if (mesh)
        {
            mesh.name = $"{parent.name}_{name}";
            Store(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(c, glossy);
        }
        return go;
    }

    static void Store(Mesh m)
    {
        if (firstMesh) { AssetDatabase.CreateAsset(m, currentAsset); firstMesh = false; }
        else AssetDatabase.AddObjectToAsset(m, currentAsset);
    }

    // Same material scheme as SceneSetup (M_<hex>), plus glossy variants for gold, eyes and glass.
    static readonly Dictionary<string, Material> mats = new();
    static Material Mat(Color c, bool glossy)
    {
        string key = ColorUtility.ToHtmlStringRGB(c) + (glossy ? "_Gloss" : "");
        if (mats.TryGetValue(key, out var m) && m) return m;
        string path = $"{MatDir}/M_{key}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", glossy ? 0.75f : 0.2f);
            m.SetFloat("_Metallic", glossy && c.b < 0.5f && c.r > 0.8f ? 0.5f : 0f); // gold gets a little metal
            AssetDatabase.CreateAsset(m, path);
        }
        return mats[key] = m;
    }

    // ======================================================================================== mesh kit

    // Profiles for Lathe: (radius, height) points from the bottom pole to the top pole.
    static Vector2[] RoundCyl(float r, float h, float bevel, int n = 6)
    {
        var p = new List<Vector2> { new(0, 0) };
        for (int i = 0; i <= n; i++) { float a = -90f + 90f * i / n; p.Add(new Vector2(r - bevel + bevel * Cos(a), bevel + bevel * Sin(a))); }
        for (int i = 0; i <= n; i++) { float a = 90f * i / n; p.Add(new Vector2(r - bevel + bevel * Cos(a), h - bevel + bevel * Sin(a))); }
        p.Add(new Vector2(0, h));
        return p.ToArray();
    }

    static Vector2[] Ellipse(float rx, float ry, int n = 20)
    {
        var p = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) { float a = -90f + 180f * i / n; p[i] = new Vector2(rx * Cos(a), ry * Sin(a)); }
        p[0].x = p[n].x = 0f;
        return p;
    }

    static Vector2[] Dome(float r, float h, int n = 10)
    {
        var p = new List<Vector2> { new(0, 0) };
        for (int i = 0; i <= n; i++) { float a = 90f * i / n; p.Add(new Vector2(r * Cos(a), h * Sin(a))); }
        p[p.Count - 1] = new Vector2(0, h);
        return p.ToArray();
    }

    // Cone with a rounded base edge and a rounded tip.
    static Vector2[] Cone(float r, float h, float bevel, float tip, int n = 6)
    {
        var p = new List<Vector2> { new(0, 0) };
        for (int i = 0; i <= n; i++) { float a = -90f + 90f * i / n; p.Add(new Vector2(r - bevel + bevel * Cos(a), bevel + bevel * Sin(a))); }
        for (int i = 1; i <= 8; i++) { float t = i / 9f; p.Add(new Vector2(Mathf.Lerp(r, tip, t), Mathf.Lerp(bevel, h - tip, t))); }
        for (int i = 0; i <= n; i++) { float a = 90f * i / n; p.Add(new Vector2(tip * Cos(a), h - tip + tip * Sin(a))); }
        p[p.Count - 1] = new Vector2(0, h);
        return p.ToArray();
    }

    // Closed circle profile around (R, 0): spun, it makes a torus.
    static Vector2[] Torus(float R, float r, int n = 20)
    {
        var p = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) { float a = -90f + 360f * i / n; p[i] = new Vector2(R + r * Cos(a), r * Sin(a)); }
        return p;
    }

    // Rounded-rectangle ring profile (tape roll, belt): inner radius, outer radius, height, bevel.
    static Vector2[] Ring(float ri, float ro, float h, float b, int n = 4)
    {
        var p = new List<Vector2>();
        void Arc(float cx, float cy, float a0) { for (int i = 0; i <= n; i++) { float a = a0 + 90f * i / n; p.Add(new Vector2(cx + b * Cos(a), cy + b * Sin(a))); } }
        Arc(ro - b, b, -90f);        // bottom outer
        Arc(ro - b, h - b, 0f);      // top outer
        Arc(ri + b, h - b, 90f);     // top inner
        Arc(ri + b, b, 180f);        // bottom inner
        p.Add(p[0]);
        return p.ToArray();
    }

    // Spin a profile around Y. warp(p, angle, row01) can bend vertices (zig-zag hems, scallops).
    static Mesh Lathe(Vector2[] prof, int seg, Func<Vector3, float, float, Vector3> warp = null, bool uv = false)
    {
        if (lowRes) { seg = Mathf.Min(seg, 10); prof = Decimate(prof, 8); }
        else if (detail < 1f) { seg = Mathf.Max(10, Mathf.RoundToInt(seg * detail)); prof = Decimate(prof, Mathf.Max(7, Mathf.CeilToInt(prof.Length * detail))); }
        int rows = prof.Length, cols = seg + 1;
        var v = new List<Vector3>(rows * cols); var n = new List<Vector3>(rows * cols); var uvs = new List<Vector2>(rows * cols);
        for (int i = 0; i < rows; i++)
        {
            var d = prof[Mathf.Min(i + 1, rows - 1)] - prof[Mathf.Max(i - 1, 0)];
            var n2 = new Vector2(d.y, -d.x).normalized;   // outward for a bottom-to-top profile
            for (int j = 0; j < cols; j++)
            {
                float a = 2f * Mathf.PI * j / seg, c = Mathf.Cos(a), s = Mathf.Sin(a);
                var p = new Vector3(prof[i].x * c, prof[i].y, prof[i].x * s);
                if (warp != null) p = warp(p, a, i / (float)(rows - 1));
                v.Add(p);
                n.Add(new Vector3(n2.x * c, n2.y, n2.x * s));
                uvs.Add(new Vector2(j / (float)seg * 2f, prof[i].y * 6f));
            }
        }
        var t = new List<int>();
        for (int i = 0; i < rows - 1; i++)
            for (int j = 0; j < seg; j++)
            {
                int a = i * cols + j, b = a + 1, c = a + cols, d = c + 1;
                t.Add(a); t.Add(c); t.Add(b);
                t.Add(b); t.Add(c); t.Add(d);
            }
        return Make(v, t, n, uv ? uvs : null, warp != null);
    }

    // Rounded box centred on the origin: grid on each face, pushed out from an inner box by the radius.
    static Mesh RoundBox(Vector3 size, float radius, int edgeSteps = 5, int mid = 2)
    {
        if (lowRes) { edgeSteps = 1; mid = 1; }
        else if (detail < 1f) edgeSteps = Mathf.Max(2, Mathf.RoundToInt(edgeSteps * detail));
        var h = size * 0.5f;
        radius = Mathf.Min(radius, h.x, h.y, h.z);
        var inner = h - Vector3.one * radius;
        float[] Coords(float half)
        {
            var c = new List<float>();
            for (int i = 0; i <= edgeSteps; i++) c.Add(-half + radius - radius * Cos(90f * i / edgeSteps));
            for (int i = 1; i < mid; i++) c.Add(Mathf.Lerp(-half + radius, half - radius, i / (float)mid));
            for (int i = edgeSteps; i >= 0; i--) c.Add(half - radius + radius * Cos(90f * i / edgeSteps));
            return c.ToArray();
        }
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int axis = 0; axis < 3; axis++)
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                int ua = (axis + 1) % 3, va = (axis + 2) % 3;
                var cu = Coords(h[ua]); var cv = Coords(h[va]);
                int start = v.Count;
                for (int i = 0; i < cu.Length; i++)
                    for (int j = 0; j < cv.Length; j++)
                    {
                        var q = Vector3.zero; q[axis] = h[axis] * sgn; q[ua] = cu[i]; q[va] = cv[j];
                        var ci = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
                        var dir = (q - ci).normalized;
                        v.Add(ci + dir * radius); n.Add(dir);
                    }
                for (int i = 0; i < cu.Length - 1; i++)
                    for (int j = 0; j < cv.Length - 1; j++)
                    {
                        int a = start + i * cv.Length + j, b = a + 1, c = a + cv.Length, d = c + 1;
                        Tri(t, v, n, a, c, b); Tri(t, v, n, b, c, d);
                    }
            }
        return Make(v, t, n, null, false);
    }

    // Tube along a curve with radius(t); ellipse squashes the cross-section; ends close when radius hits 0.
    static Mesh Tube(Func<float, Vector3> center, Func<float, float> radius, int rings, int seg, Vector2 ellipse, Vector3 normalHint)
    {
        if (lowRes) { rings = Mathf.Min(rings, 6); seg = Mathf.Min(seg, 6); }
        else if (detail < 1f) { rings = Mathf.Max(6, Mathf.RoundToInt(rings * detail)); seg = Mathf.Max(8, Mathf.RoundToInt(seg * detail)); }
        var v = new List<Vector3>(); var guess = new List<Vector3>(); var t = new List<int>();
        Vector3 N = Vector3.zero;
        for (int i = 0; i <= rings; i++)
        {
            float u = i / (float)rings;
            var c = center(u);
            var T = (center(Mathf.Min(1f, u + 0.01f)) - center(Mathf.Max(0f, u - 0.01f))).normalized;
            if (i == 0) N = Vector3.Cross(T, normalHint).sqrMagnitude > 1e-6f ? Vector3.Cross(T, normalHint).normalized : Vector3.Cross(T, Vector3.up).normalized;
            else N = (N - Vector3.Dot(N, T) * T).normalized;   // parallel transport: no twisting
            var B = Vector3.Cross(T, N);
            float r = radius(u);
            for (int j = 0; j < seg; j++)
            {
                float a = 2f * Mathf.PI * j / seg;
                var off = N * (Mathf.Cos(a) * ellipse.x) + B * (Mathf.Sin(a) * ellipse.y);
                v.Add(c + off * r);
                guess.Add(r > 1e-4f ? off.normalized : (i == 0 ? -T : T));
            }
        }
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < seg; j++)
            {
                int a = i * seg + j, b = i * seg + (j + 1) % seg, c = a + seg, d = b + seg;
                Tri(t, v, guess, a, c, b); Tri(t, v, guess, b, c, d);
            }
        return Make(v, t, null, null, true);
    }

    // Flat 5-point star (thin prism) for decals.
    static Mesh Star(float ro, float ri, float depth)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        var ring = new Vector2[10];
        for (int i = 0; i < 10; i++) { float a = 90f + 36f * i; float r = i % 2 == 0 ? ro : ri; ring[i] = new Vector2(r * Cos(a), r * Sin(a)); }
        foreach (var z in new[] { depth * 0.5f, -depth * 0.5f })
        {
            int c = v.Count; v.Add(new Vector3(0, 0, z)); n.Add(new Vector3(0, 0, Mathf.Sign(z)));
            for (int i = 0; i < 10; i++) { v.Add(new Vector3(ring[i].x, ring[i].y, z)); n.Add(new Vector3(0, 0, Mathf.Sign(z))); }
            for (int i = 0; i < 10; i++) Tri(t, v, n, c, c + 1 + i, c + 1 + (i + 1) % 10);
        }
        for (int i = 0; i < 10; i++)
        {
            var a = ring[i]; var b = ring[(i + 1) % 10];
            var side = new Vector3(b.y - a.y, a.x - b.x, 0).normalized;
            int s = v.Count;
            v.Add(new Vector3(a.x, a.y, depth * 0.5f)); v.Add(new Vector3(b.x, b.y, depth * 0.5f)); v.Add(new Vector3(a.x, a.y, -depth * 0.5f)); v.Add(new Vector3(b.x, b.y, -depth * 0.5f));
            for (int k = 0; k < 4; k++) n.Add(side);
            Tri(t, v, n, s, s + 2, s + 1); Tri(t, v, n, s + 1, s + 2, s + 3);
        }
        return Make(v, t, n, null, false);
    }

    // Add a triangle facing the way the normals point (Unity front face: cross(p1-p0, p2-p0) points out).
    static void Tri(List<int> t, List<Vector3> v, List<Vector3> n, int a, int b, int c)
    {
        var f = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (Vector3.Dot(f, n[a] + n[b] + n[c]) < 0f) { (b, c) = (c, b); }
        t.Add(a); t.Add(b); t.Add(c);
    }

    static Mesh Make(List<Vector3> v, List<int> t, List<Vector3> normals, List<Vector2> uv, bool recalc)
    {
        var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        if (uv != null) m.SetUVs(0, uv);
        if (!recalc && normals != null) m.SetNormals(normals); else m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // Keep the first and last profile points and evenly spaced ones between (low-res colliders).
    static Vector2[] Decimate(Vector2[] p, int max)
    {
        if (p.Length <= max) return p;
        var o = new Vector2[max];
        for (int i = 0; i < max; i++) o[i] = p[Mathf.RoundToInt(i * (p.Length - 1) / (float)(max - 1))];
        return o;
    }

    // Ends of tubes: multiply the radius by this to round them off over `edge` of the length.
    static float EndRound(float t, float edge)
    {
        float a = Mathf.Clamp01(t / edge), b = Mathf.Clamp01((1f - t) / edge);
        return Mathf.Sqrt(1f - (1f - a) * (1f - a)) * Mathf.Sqrt(1f - (1f - b) * (1f - b));
    }

    static float Cos(float deg) => Mathf.Cos(deg * Mathf.Deg2Rad);
    static float Sin(float deg) => Mathf.Sin(deg * Mathf.Deg2Rad);
}
