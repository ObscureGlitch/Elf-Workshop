using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

// L1 hub grey-box (Level design). Builds Assets/Scenes/Env_Hub.unity from scratch: Spec-Hub M1 + Map-v2 Small, scale per
// ART_DIRECTION v2 §3 (1.3 m elf, eye 1.0 m). Blockout only: flat palette materials, simple shapes, colliders where you walk.
//   unity command script run --file AgentScripts/LevelHub.cs --entry LevelHub.Build   (writes + saves the scene)
//   unity command script run --file AgentScripts/LevelHub.cs --entry LevelHub.Walk    (stopwatch with the elf's controller)
//   unity command script run --file AgentScripts/LevelHub.cs --entry LevelHub.Shots   (Screenshots/hub_*.png, eye 1.0 m)
// Placement: south of the jam house. The hub's north door (x 0) lines up with the hall->lounge door, so the benches look
// down the axis to the tree. Until Env_Workshop gets that door (its lounge south wall is a window today), a plug closes it
// and Env_Hub plays on its own: open the scene and press Play (TEST_Rig is EditorOnly: an elf + a moon light).
public static class LevelHub
{
    public const string ScenePath = "Assets/Scenes/Env_Hub.unity";
    const string MatDir = "Assets/Art/Materials/Blockout";

    // Unity coordinates (x east, z north). Wall centre lines; walls are 0.3 m thick.
    const float XW = -12.13f, XE = 12.13f, ZS = -35.13f, ZN = -13.43f, WT = 0.3f;
    const float ROOF = 15f, GAL = 5f;                       // atrium roof, gallery floor
    static readonly Vector3 Tree = new Vector3(0, 0, -24f);  // the giant tree's trunk centre
    const float ArchW = 3.0f, ArchH = 2.8f;                  // same as the hall->lounge door it lines up with
    static readonly Vector3 Counter = new Vector3(-7f, 0, -27f);
    static readonly float[] SofaAngles = { 40, 95, 140, 215, 290, 325 };   // degrees clockwise from north; N and S axes stay open
    const float SofaR = 6.2f;

    // ------------------------------------------------------------------ entries
    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Lighting();
        var root = new GameObject("Env_Hub").transform;
        Shell(G(root, "Shell"));
        Gallery(G(root, "Gallery"));
        Stairs(G(root, "Stairs"));
        Slide(G(root, "Slide"));
        TreePlaceholder(G(root, "Tree"));
        Lounge(G(root, "Lounge"));
        Props(G(root, "Props"));
        Anchors(G(root, "Anchors"));
        TestRig();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        return "saved " + ScenePath + "\n" + Stats();
    }

    public static string Stats()
    {
        long tris = 0; int rends = 0, cols = 0;
        var mats = new HashSet<Material>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            rends++; tris += mf.sharedMesh.triangles.Length / 3; foreach (var m in r.sharedMaterials) mats.Add(m);
        }
        foreach (var c in Object.FindObjectsByType<Collider>()) cols++;
        return $"tris {tris}, renderers {rends}, materials {mats.Count}, colliders {cols}, lights {Object.FindObjectsByType<Light>().Length}";
    }

    // ------------------------------------------------------------------ shell: floor, walls, roof, windows
    static void Shell(Transform g)
    {
        Box(g, "Floor", M("BO_Floor", Palette.Floor), new Vector3(0, -0.25f, (ZS + ZN) / 2), new Vector3(XE - XW + WT, 0.5f, ZN - ZS + WT), true);
        var wall = M("BO_Wall", Palette.Walls);
        Box(g, "Wall W", wall, new Vector3(XW, ROOF / 2, (ZS + ZN) / 2), new Vector3(WT, ROOF, ZN - ZS + WT), true);
        Box(g, "Wall E", wall, new Vector3(XE, ROOF / 2, (ZS + ZN) / 2), new Vector3(WT, ROOF, ZN - ZS + WT), true);
        Box(g, "Wall S", wall, new Vector3(0, ROOF / 2, ZS), new Vector3(XE - XW + WT, ROOF, WT), true);
        // north wall, with the arch into the workshop at x 0
        float half = ArchW / 2;
        Box(g, "Wall N West", wall, new Vector3((XW - half) / 2, ROOF / 2, ZN), new Vector3(-half - XW + WT / 2, ROOF, WT), true);
        Box(g, "Wall N East", wall, new Vector3((XE + half) / 2, ROOF / 2, ZN), new Vector3(XE - half + WT / 2, ROOF, WT), true);
        Box(g, "Wall N Over Arch", wall, new Vector3(0, (ArchH + ROOF) / 2, ZN), new Vector3(ArchW, ROOF - ArchH, WT), true);
        var wood = M("BO_Structure", Palette.ElfLeather);
        Box(g, "Arch Trim", wood, new Vector3(0, ArchH + 0.1f, ZN - 0.2f), new Vector3(ArchW + 0.4f, 0.2f, 0.12f));
        // roof and tie beams (kept clear of the tree's top at z -24)
        Box(g, "Roof", M("BO_Ceiling", Palette.Floor), new Vector3(0, ROOF + 0.15f, (ZS + ZN) / 2), new Vector3(XE - XW + WT, 0.3f, ZN - ZS + WT));
        foreach (float z in new[] { -16f, -20f, -28f, -32f })
            Box(g, "Tie Beam", wood, new Vector3(0, 13.4f, z), new Vector3(XE - XW, 0.45f, 0.4f));
        // high windows: the moonlight story (opaque night-sky panels, no transparency)
        var sky = M("BO_Window", Palette.Backdrop);
        foreach (float z in new[] { -19f, -29f })
        {
            Box(g, "High Window W", sky, new Vector3(XW + 0.17f, 10.5f, z), new Vector3(0.04f, 3.2f, 2.0f));
            Box(g, "High Window E", sky, new Vector3(XE - 0.17f, 10.5f, z), new Vector3(0.04f, 3.2f, 2.0f));
        }
        Box(g, "High Window S", sky, new Vector3(0, 10.5f, ZS + 0.17f), new Vector3(3.0f, 3.2f, 0.04f));
        // the plug in the arch until Env_Workshop opens its lounge south wall (delete at integration)
        Box(g, "BLOCKOUT_WorkshopPlug", wood, new Vector3(0, ArchH / 2, ZN + 0.05f), new Vector3(ArchW, ArchH, 0.1f), true);
    }

    // ------------------------------------------------------------------ gallery at 5 m: a U (W, S, E) + the east walkway to the slide
    static void Gallery(Transform g)
    {
        var slab = M("BO_Structure", Palette.ElfLeather);
        void Slab(string n, float x0, float x1, float z0, float z1) =>
            Box(g, n, slab, new Vector3((x0 + x1) / 2, GAL - 0.15f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.3f, z1 - z0), true);
        Slab("Gallery W", XW, -8f, ZS, -23f);
        Slab("Gallery S", -8f, 8f, ZS, -31f);
        Slab("Gallery E", 8f, XE, ZS, -23f);
        Slab("Walkway E", 8f, 9.98f, -23f, -15f);
        // rails 0.9 m (elf chest height), with colliders
        Rail(g, new Vector3(-8f, GAL, -31f), new Vector3(-8f, GAL, -23f));
        Rail(g, new Vector3(-9.98f, GAL, -23f), new Vector3(-8f, GAL, -23f));
        Rail(g, new Vector3(-8f, GAL, -31f), new Vector3(8f, GAL, -31f));
        Rail(g, new Vector3(8f, GAL, -31f), new Vector3(8f, GAL, -16.6f));
        Rail(g, new Vector3(9.98f, GAL, -23f), new Vector3(9.98f, GAL, -15f));
        Rail(g, new Vector3(8f, GAL, -15f), new Vector3(9.98f, GAL, -15f));
        // the slide's mouth stays shut until Game Dev's one-way ride exists (delete then)
        Invisible(g, "BLOCKOUT_SlideGate", new Vector3(8f, GAL + 0.6f, -15.8f), new Vector3(0.1f, 1.2f, 1.6f));
        // decorative closed Santa-sized doors (x1.6) on the gallery: Santa's bedroom (W) and Santa's lounge (E), M2
        var door = M("BO_Door", Palette.ElfLeather);
        Box(g, "Door Bedroom (closed)", door, new Vector3(XW + 0.2f, GAL + 2.1f, -29f), new Vector3(0.1f, 4.2f, 3.5f));
        Box(g, "Door Santa Lounge (closed)", door, new Vector3(XE - 0.2f, GAL + 2.1f, -29f), new Vector3(0.1f, 4.2f, 3.5f));
    }

    // A see-through elf rail: a thin cream bar at 0.6 m on posts (the elf's 1.0 m eye looks over it), plus an invisible
    // 1.2 m collider so a 0.53 m jump can't clear it. Works for flat (gallery) and sloped (stair) runs: a and b are the
    // walking surface at each end.
    static void Rail(Transform g, Vector3 a, Vector3 b)
    {
        var m = M("BO_Rail", Palette.ElfSecondary);
        var dir = b - a; float len = dir.magnitude; var q = Quaternion.LookRotation(dir);
        Visual(g, "Rail Bar", m, (a + b) / 2 + Vector3.up * 0.6f, new Vector3(0.08f, 0.08f, len), q);
        int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.6f) + 1);
        for (int i = 0; i < posts; i++)
            Visual(g, "Rail Post", m, Vector3.Lerp(a, b, i / (posts - 1f)) + Vector3.up * 0.3f, new Vector3(0.07f, 0.6f, 0.07f), Quaternion.identity);
        var col = new GameObject("Rail (collider)"); col.transform.SetParent(g, false);
        col.transform.SetPositionAndRotation((a + b) / 2 + Vector3.up * 0.6f, q);
        col.AddComponent<BoxCollider>().size = new Vector3(0.1f, 1.2f, len); col.isStatic = true;
    }

    // ------------------------------------------------------------------ two grand stairs: start by the arch, rise south to the gallery
    static void Stairs(Transform g)
    {
        Stair(g, "Stair W", -10.98f);
        Stair(g, "Stair E", 10.98f);
    }

    static void Stair(Transform g, string n, float cx)
    {
        var t = G(g, n);
        var m = M("BO_Stair", Palette.ToyBrown);
        const int steps = 20; const float rise = GAL / steps, run = 0.4f, z0 = -15.0f, w = 2.0f;   // 1.4 m landing before the north wall
        for (int i = 0; i < steps; i++)   // solid steps (0.25 m, under the controller's 0.3 m step offset)
        {
            float zf = z0 - i * run, top = (i + 1) * rise;
            Box(t, "Step", m, new Vector3(cx, top / 2, zf - run / 2), new Vector3(w, top, run), true);
        }
        // an invisible ramp over the nosings (30 deg, under the 45 deg slope limit) so the climb is smooth
        var a = new Vector3(cx, 0, z0 + run); var b = new Vector3(cx, GAL, z0 - steps * run);
        var dir = (b - a).normalized; var nrm = Vector3.Cross(dir, Vector3.right).normalized; if (nrm.y < 0) nrm = -nrm;
        var ramp = new GameObject("Ramp (collider)"); ramp.transform.SetParent(t, false);
        ramp.transform.SetPositionAndRotation((a + b) / 2 - nrm * 0.05f, Quaternion.LookRotation(dir, nrm));
        ramp.AddComponent<BoxCollider>().size = new Vector3(w, 0.1f, Vector3.Distance(a, b));
        ramp.isStatic = true;
        // the rail on the open (inner) side, following the nosings
        float inner = cx + (cx < 0 ? 1f : -1f) * (w / 2);
        Rail(t, new Vector3(inner, rise, z0), new Vector3(inner, GAL, z0 - steps * run));
    }

    // ------------------------------------------------------------------ the slide: east walkway -> the floor by the arch (visual; the ride is Game Dev's)
    static void Slide(Transform g)
    {
        var m = M("BO_Slide", Palette.ToyYellow);
        var top = new Vector3(7.9f, GAL, -15.8f); var bot = new Vector3(3.0f, 0.35f, -15.8f);
        var q = Quaternion.LookRotation(bot - top);
        float len = Vector3.Distance(top, bot);
        var mid = (top + bot) / 2;
        Visual(g, "Chute", m, mid, new Vector3(1.0f, 0.08f, len), q);
        foreach (float s in new[] { -0.5f, 0.5f })
            Visual(g, "Chute Side", m, mid + q * new Vector3(s, 0.2f, 0), new Vector3(0.06f, 0.4f, len), q);
        Visual(g, "Run-out", m, new Vector3(2.3f, 0.2f, -15.8f), new Vector3(1.4f, 0.08f, 1.0f), Quaternion.identity);
    }

    // ------------------------------------------------------------------ giant tree placeholder (Game art's Env_HubTree replaces it)
    static void TreePlaceholder(Transform g)
    {
        var t = G(g, "BLOCKOUT_TreePlaceholder"); t.position = Tree;
        var pot = Prim(PrimitiveType.Cylinder, t, "Pot", M("BO_Interact", Palette.Props), true);   // its capsule collider blocks the trunk
        pot.transform.localPosition = new Vector3(0, 0.65f, 0); pot.transform.localScale = new Vector3(2.6f, 0.65f, 2.6f);
        var green = M("BO_Tree", Palette.ElfPrimary);
        LCyl(t, "Trunk", M("BO_Structure", Palette.ElfLeather), new Vector3(0, 1.55f, 0), 0.5f, 0.5f);
        for (int k = 0; k < 8; k++)   // 8 tiers, bottom at 1.75 m so elves walk under the skirt, top near 12 m
            LCyl(t, "Tier", green, new Vector3(0, 1.75f + k * 1.3f + 0.5f, 0), 4.2f * (1 - k / 8f) + 0.35f, 1.0f);
        var star = M("BO_Star", Palette.Accent, true);
        foreach (float roll in new[] { 0f, 45f })
        {
            var s = Prim(PrimitiveType.Cube, t, "Star", star, true);
            s.transform.localPosition = new Vector3(0, 12.4f, 0); s.transform.localRotation = Quaternion.Euler(0, 0, roll);
            s.transform.localScale = new Vector3(0.9f, 0.9f, 0.2f);
        }
        Visual(g, "Rug", M("BO_Rug", Palette.ElfSecondary), Tree + Vector3.up * 0.01f, new Vector3(13.6f, 0.01f, 13.6f), Quaternion.identity, PrimitiveType.Cylinder);
    }

    // ------------------------------------------------------------------ lounge ring: 6 elf-sized sofas facing the tree
    static void Lounge(Transform g)
    {
        var soft = M("BO_Sofa", Palette.ToyBrown);
        for (int i = 0; i < SofaAngles.Length; i++)
        {
            float a = SofaAngles[i] * Mathf.Deg2Rad;
            var pos = Tree + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * SofaR;
            var s = G(g, $"HUB_Sofa_{i + 1}"); s.SetPositionAndRotation(pos, Quaternion.LookRotation(Tree - pos));
            var col = s.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.4f, -0.05f); col.size = new Vector3(2.4f, 0.8f, 0.9f);
            s.gameObject.isStatic = true;
            LBox(s, "Seat", soft, new Vector3(0, 0.175f, 0.05f), new Vector3(2.4f, 0.35f, 0.8f));
            LBox(s, "Back", soft, new Vector3(0, 0.55f, -0.4f), new Vector3(2.4f, 0.5f, 0.2f));
            foreach (float x in new[] { -1.1f, 1.1f }) LBox(s, "Arm", soft, new Vector3(x, 0.3f, 0), new Vector3(0.2f, 0.6f, 0.9f));
            foreach (float x in new[] { -0.6f, 0.6f }) { var seat = G(s, "Seat Spot"); seat.localPosition = new Vector3(x, 0.35f, 0.1f); }
        }
    }

    // ------------------------------------------------------------------ counter, board + bell, fireplace, wardrobe + mirror, front door
    static void Props(Transform g)
    {
        var loud = M("BO_Interact", Palette.Props);   // everything you press E on reads in one loud colour
        var wood = M("BO_Structure", Palette.ElfLeather);
        // SHOP COUNTER (south-west, facing the tree); elf counter top 0.75 m
        var c = G(g, "HUB_ShopCounter"); c.SetPositionAndRotation(Counter, Quaternion.LookRotation(Flat(Tree - Counter)));
        var cc = c.gameObject.AddComponent<BoxCollider>(); cc.center = new Vector3(0, 0.375f, 0); cc.size = new Vector3(3.6f, 0.75f, 0.9f); c.gameObject.isStatic = true;
        LBox(c, "Counter", loud, new Vector3(0, 0.375f, 0), new Vector3(3.6f, 0.75f, 0.9f));
        LBox(c, "Counter Top", M("BO_Rail", Palette.ElfSecondary), new Vector3(0, 0.77f, 0.05f), new Vector3(3.8f, 0.05f, 1.0f));
        foreach (float x in new[] { -1.7f, 1.7f }) LBox(c, "Awning Post", wood, new Vector3(x, 1.3f, -0.35f), new Vector3(0.12f, 2.6f, 0.12f));
        LBox(c, "Awning", loud, new Vector3(0, 2.55f, 0.1f), new Vector3(4.0f, 0.12f, 1.4f), Quaternion.Euler(-15, 0, 0));
        // NIGHT BOARD over the arch, READY BELL on a post west of it
        Box(g, "HUB_NightBoard", M("BO_Board", Palette.Backdrop), new Vector3(0, 5.0f, ZN - 0.2f), new Vector3(5.6f, 2.2f, 0.1f));
        Box(g, "Board Frame", loud, new Vector3(0, 5.0f, ZN - 0.17f), new Vector3(6.0f, 2.6f, 0.06f));
        var bell = G(g, "HUB_ReadyBell"); bell.position = new Vector3(-2.4f, 0, ZN - 0.9f);
        var bc = bell.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.6f, 0); bc.size = new Vector3(0.3f, 1.2f, 0.3f); bell.gameObject.isStatic = true;
        LBox(bell, "Post", wood, new Vector3(0, 0.6f, 0), new Vector3(0.15f, 1.2f, 0.15f));
        LCyl(bell, "Bell", loud, new Vector3(0, 1.32f, 0), 0.22f, 0.3f);
        // FIREPLACE on the east wall (under the east gallery)
        var f = G(g, "HUB_Fireplace"); f.position = new Vector3(XE - WT / 2, 0, -24.5f);
        var fc = f.gameObject.AddComponent<BoxCollider>(); fc.center = new Vector3(-0.55f, 1.3f, 0); fc.size = new Vector3(1.1f, 2.6f, 3.0f); f.gameObject.isStatic = true;
        var stone = M("BO_Stone", Palette.ToyMetal);
        LBox(f, "Chimney Breast", stone, new Vector3(-0.55f, 1.3f, 0), new Vector3(1.1f, 2.6f, 3.0f));
        LBox(f, "Firebox", M("BO_Board", Palette.Backdrop), new Vector3(-1.11f, 0.8f, 0), new Vector3(0.04f, 1.0f, 1.4f));
        LBox(f, "Mantel", wood, new Vector3(-1.2f, 1.75f, 0), new Vector3(0.3f, 0.12f, 3.4f));
        LBox(f, "Hearth", stone, new Vector3(-1.6f, 0.04f, 0), new Vector3(1.0f, 0.08f, 3.4f));
        Box(g, "Chimney", stone, new Vector3(XE - 0.55f, (2.6f + ROOF) / 2, -24.5f), new Vector3(0.8f, ROOF - 2.6f, 2.0f), true);
        // WARDROBE + MIRROR (south-east corner)
        var w = G(g, "HUB_Wardrobe"); w.SetPositionAndRotation(new Vector3(XE - 0.8f, 0, -33.5f), Quaternion.LookRotation(Vector3.left));
        var wc = w.gameObject.AddComponent<BoxCollider>(); wc.center = new Vector3(0, 1.2f, 0); wc.size = new Vector3(1.8f, 2.4f, 1.0f); w.gameObject.isStatic = true;
        LBox(w, "Wardrobe", loud, new Vector3(0, 1.2f, 0), new Vector3(1.8f, 2.4f, 1.0f));
        Box(g, "HUB_Mirror", M("BO_Rail", Palette.ElfSecondary), new Vector3(8.4f, 1.3f, ZS + 0.18f), new Vector3(1.0f, 1.8f, 0.05f));
        // FRONT DOOR (Santa-sized, closed in M1)
        Box(g, "HUB_FrontDoor", M("BO_Door", Palette.ElfLeather), new Vector3(0, 2.1f, ZS + 0.2f), new Vector3(3.5f, 4.2f, 0.1f));
    }

    // ------------------------------------------------------------------ gameplay anchors (empties; Game Dev hooks behaviour onto them)
    static void Anchors(Transform g)
    {
        for (int i = 0; i < 4; i++) Anchor(g, $"HUB_Spawn_{i + 1}", new Vector3(-1.5f + i, 0, -33.6f), 0);
        var counterFront = Counter + Flat(Tree - Counter).normalized * 1.1f;
        Anchor(g, "HUB_Shop_Interact", counterFront, Yaw(Counter - counterFront));
        Anchor(g, "HUB_Bell_Interact", new Vector3(-1.7f, 0, ZN - 1.6f), Yaw(new Vector3(-0.7f, 0, 0.7f)));
        Anchor(g, "HUB_Wardrobe_Interact", new Vector3(XE - 2.2f, 0, -33.5f), 90);
        Anchor(g, "HUB_WorkshopDoor", new Vector3(0, 0, ZN - 0.5f), 0);
        Anchor(g, "HUB_Tree", Tree, 0);
        Anchor(g, "HUB_SlideTop", new Vector3(8.9f, GAL, -15.8f), -90);
        Anchor(g, "HUB_SlideBottom", new Vector3(1.6f, 0, -15.8f), -90);
        Anchor(g, "HUB_Light_Star", Tree + Vector3.up * 12.4f, 0);
        Anchor(g, "HUB_Light_Fire", new Vector3(XE - 1.4f, 0.9f, -24.5f), 0);
        Anchor(g, "HUB_Light_Counter", Counter + Vector3.up * 2.3f, 0);
        Anchor(g, "HUB_Porch", new Vector3(0, 0, ZS - 1.5f), 180);
        // 4 new near-ring part spots (Spec-Hub §3), 0.4 m up like the jam's MAT_ spots; ring tag = a child named RING_near
        var mats = new (string, Vector3)[] { ("MAT_19", new Vector3(1.8f, 0.4f, -20f)), ("MAT_20", new Vector3(9.4f, 0.4f, -27.4f)),
                                             ("MAT_21", new Vector3(-9.4f, 0.4f, -20f)), ("MAT_22", new Vector3(4.8f, 0.4f, -33.4f)) };
        foreach (var (n, p) in mats) { var t = Anchor(g, n, p, 0); G(t, "RING_near"); }
    }

    static Transform Anchor(Transform g, string n, Vector3 p, float yaw)
    {
        var t = G(g, n); t.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); return t;
    }

    // ------------------------------------------------------------------ lighting + EditorOnly test rig (an elf you can walk, a moon light)
    static void Lighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.86f, 0.82f, 0.76f);
        RenderSettings.ambientEquatorColor = new Color(0.80f, 0.68f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.38f, 0.27f, 0.21f);
        RenderSettings.skybox = null;
    }

    static void TestRig()
    {
        var rig = new GameObject("TEST_Rig") { tag = "EditorOnly" };   // stripped from builds; delete at integration
        var lg = new GameObject("Moon (test)"); lg.transform.SetParent(rig.transform, false);
        lg.transform.rotation = Quaternion.Euler(55, -35, 0);
        var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.color = Palette.KeyLight; l.intensity = 1.1f; l.shadows = LightShadows.Soft;
        var gp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay.prefab");
        if (!gp) return;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(gp);
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var elf = inst.transform.Find("Elf");
        if (elf)
        {
            elf.SetParent(rig.transform, true);
            elf.SetPositionAndRotation(new Vector3(0, 0, -33.6f), Quaternion.identity);
            foreach (var mb in elf.GetComponents<MonoBehaviour>())
                if (mb && mb.GetType().Name == "PartCarrier") Object.DestroyImmediate(mb);   // needs the night's refs; walking only here
        }
        Object.DestroyImmediate(inst);
    }

    // ------------------------------------------------------------------ the stopwatch: a CharacterController with the elf's settings walks waypoints
    public static string Walk()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        var rig = GameObject.Find("TEST_Rig"); if (rig) rig.SetActive(false);
        var routes = new (string, Vector3[])[]
        {
            ("front door -> shop counter",  new[] { V(0,-33.6f), V(-5.4f,-30.6f), V(-5.6f,-27.6f), At("HUB_Shop_Interact") }),
            ("arch -> shop counter",        new[] { V(0,-14.3f), V(-7.2f,-17f), V(-7.6f,-22.5f), At("HUB_Shop_Interact") }),
            ("arch -> ready bell",          new[] { V(0,-14.3f), At("HUB_Bell_Interact") }),
            ("arch -> MAT_19",              new[] { V(0,-14.3f), At("MAT_19") }),
            ("arch -> MAT_20",              new[] { V(0,-14.3f), V(7f,-17.5f), V(8f,-22f), V(8.3f,-26.5f), At("MAT_20") }),
            ("arch -> MAT_21",              new[] { V(0,-14.3f), V(-7.2f,-17f), At("MAT_21") }),
            ("arch -> MAT_22",              new[] { V(0,-14.3f), V(7.6f,-18f), V(8f,-26f), V(7f,-31.5f), At("MAT_22") }),
            ("arch -> W stair -> gallery -> slide top", new[] { V(0,-14.3f), V(-2.4f,-15.6f), V(-10.98f,-14.0f), V(-10.98f,-23.6f, GAL), V(-10f,-29f, GAL), V(-6f,-33f, GAL), V(6f,-33f, GAL), V(10f,-29f, GAL), V(9f,-22f, GAL), V(9f,-16.4f, GAL) }),
            ("gallery E -> E stair down -> arch", new[] { V(10.98f,-24f, GAL), V(10.98f,-14.0f), V(0,-14.3f) }),
            ("front door -> wardrobe",      new[] { V(0,-33.6f), At("HUB_Wardrobe_Interact") }),
        };
        var sb = new StringBuilder("route | walk s | reached | final y\n");
        var go = new GameObject("WalkProbe") { hideFlags = HideFlags.HideAndDontSave };
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.3f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.65f, 0); cc.stepOffset = 0.3f; cc.slopeLimit = 45f;
        try
        {
            foreach (var (name, pts) in routes)
            {
                go.transform.position = pts[0] + Vector3.up * 0.05f; Physics.SyncTransforms();
                float t = 0, vy = 0; bool ok = true; const float dt = 0.02f, speed = 3.5f;
                for (int i = 1; i < pts.Length && ok; i++)
                {
                    float stuck = 0; var last = go.transform.position;
                    while (true)
                    {
                        var p = go.transform.position; var to = pts[i] - p; to.y = 0;
                        if (to.magnitude < 0.3f) break;
                        vy = cc.isGrounded ? -2f : vy - 15f * dt;
                        cc.Move(to.normalized * speed * dt + Vector3.up * vy * dt);
                        t += dt;
                        if ((go.transform.position - last).magnitude < 0.002f) stuck += dt; else stuck = 0;
                        last = go.transform.position;
                        if (stuck > 0.6f || t > 60f) { ok = false; sb.Append($"   stuck at {go.transform.position} heading to {pts[i]}\n"); break; }
                    }
                }
                sb.Append($"{name} | {t:0.0} | {(ok ? "yes" : "NO")} | {go.transform.position.y:0.00}\n");
            }
        }
        finally { Object.DestroyImmediate(go); if (rig) rig.SetActive(true); }
        return sb.ToString();
    }

    static Vector3 V(float x, float z, float y = 0) => new Vector3(x, y, z);
    static Vector3 At(string n) { var g = GameObject.Find(n); var p = g ? g.transform.position : Vector3.zero; p.y = Mathf.Max(0, p.y - 0.4f); return p; }

    // ------------------------------------------------------------------ screenshots from eye height (1.0 m above the floor you stand on)
    public static string Shots()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        var rig = GameObject.Find("TEST_Rig");
        var elf = rig ? rig.transform.Find("Elf") : null; if (elf) elf.gameObject.SetActive(false);
        var poses = new (string, Vector3, Vector3)[]
        {
            ("frontdoor",      new Vector3(0, 1f, -33.6f),       new Vector3(-12, 0, 0)),
            ("arch",           new Vector3(0, 1f, -14.3f),       new Vector3(-10, 180, 0)),
            ("counter",        new Vector3(-3.2f, 1f, -24.6f),   new Vector3(0, 246, 0)),
            ("lounge_board",   new Vector3(-3.4f, 1f, -19.6f),   new Vector3(-22, 10, 0)),
            ("fireplace",      new Vector3(4.5f, 1f, -27.5f),    new Vector3(0, 72, 0)),
            ("stair_w",        new Vector3(-6.5f, 1f, -13.9f),   new Vector3(-12, 235, 0)),
            ("gallery_s",      new Vector3(0, GAL + 1f, -32f), new Vector3(14, 0, 0)),
            ("gallery_w",      new Vector3(-10f, GAL + 1f, -33.8f), new Vector3(2, 40, 0)),
            ("slide_top",      new Vector3(9f, GAL + 1f, -18.5f), new Vector3(14, 320, 0)),
        };
        Directory.CreateDirectory("Screenshots");
        foreach (var (n, p, e) in poses) Pose($"Screenshots/hub_{n}.png", p, Quaternion.Euler(e), false);
        // plan view (roof hidden), for the PR
        var roof = GameObject.Find("Roof"); if (roof) roof.SetActive(false);
        Pose("Screenshots/hub_plan.png", new Vector3(0, 60f, -24.3f), Quaternion.Euler(90, 0, 0), true);
        if (roof) roof.SetActive(true);
        if (elf) elf.gameObject.SetActive(true);
        return $"{poses.Length + 1} shots in Screenshots/hub_*.png";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot, bool ortho)
    {
        var go = new GameObject("HubShotCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Backdrop;
            if (ortho) { cam.orthographic = true; cam.orthographicSize = 13.5f; }
            go.transform.SetPositionAndRotation(pos, rot);
            var data = go.AddComponent<UniversalAdditionalCameraData>(); data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }

    // ------------------------------------------------------------------ helpers
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    static float Yaw(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    static Transform G(Transform p, string n) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }

    static GameObject Prim(PrimitiveType type, Transform parent, string name, Material m, bool collider)
    {
        var go = GameObject.CreatePrimitive(type);
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name; go.transform.SetParent(parent, false);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
        return go;
    }

    static void Box(Transform g, string n, Material m, Vector3 p, Vector3 s, bool collider = false)
    {
        var go = Prim(PrimitiveType.Cube, g, n, m, collider);
        go.transform.position = p; go.transform.localScale = s;
    }

    static void Visual(Transform g, string n, Material m, Vector3 p, Vector3 s, Quaternion q, PrimitiveType type = PrimitiveType.Cube)
    {
        var go = Prim(type, g, n, m, false);
        go.transform.SetPositionAndRotation(p, q); go.transform.localScale = s;
    }

    static void Invisible(Transform g, string n, Vector3 p, Vector3 s)
    {
        var go = new GameObject(n); go.transform.SetParent(g, false); go.transform.position = p;
        go.AddComponent<BoxCollider>().size = s; go.isStatic = true;
    }

    static void LBox(Transform t, string n, Material m, Vector3 lp, Vector3 s, Quaternion? lq = null)
    {
        var go = Prim(PrimitiveType.Cube, t, n, m, false);
        go.transform.localPosition = lp; go.transform.localRotation = lq ?? Quaternion.identity; go.transform.localScale = s;
    }

    static void LCyl(Transform t, string n, Material m, Vector3 lp, float r, float h)
    {
        var go = Prim(PrimitiveType.Cylinder, t, n, m, false);
        go.transform.localPosition = lp; go.transform.localScale = new Vector3(2 * r, h / 2, 2 * r);
    }

    // Blockout materials: one flat palette colour each, in their own folder so Game art can swap them wholesale.
    static readonly Dictionary<string, Material> cache = new();
    static Material M(string name, Color c, bool glow = false)
    {
        if (cache.TryGetValue(name, out var m) && m) return m;
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Blockout");
        string path = $"{MatDir}/{name}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.15f); m.SetFloat("_Metallic", 0f);
        if (glow) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * 3f); }
        EditorUtility.SetDirty(m);
        return cache[name] = m;
    }
}
