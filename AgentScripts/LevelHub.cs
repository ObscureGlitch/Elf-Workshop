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
//   unity command script run --file AgentScripts/LevelHub.cs --entry LevelHub.RelayGrand (LVL_Grand: lounge pieces out, arch cut, HubLoader on)
// Placement (hub re-lay, with Game art's art/lounge-to-hub): the hub takes the old lounge's place, directly south of the
// wrapping hall, behind the hall's 12 m x 4.2 m arch. Everything below is laid out in hub-local coordinates and the
// root is moved north by DZ, so world = local + (0, 0, DZ). Workshop loads it additively (HubLoader on LVL_Grand).
public static class LevelHub
{
    public const string ScenePath = "Assets/Scenes/Env_Hub.unity";
    const string MatDir = "Assets/Art/Materials/Blockout";

    // Unity coordinates (x east, z north). Wall centre lines; walls are 0.3 m thick.
    const float XW = -12.13f, XE = 12.13f, ZS = -35.13f, ZN = -13.43f, WT = 0.3f;
    const float ROOF = 15f, GAL = 5f;                       // atrium roof, gallery floor
    static readonly Vector3 Tree = new Vector3(0, 0, -24f);  // the giant tree's trunk centre
    const float ArchW = 12.0f, ArchH = 4.2f;                 // the hall's south arch (Game art's workshop.py), x -6..6
    public const float DZ = 8.13f;                           // hub-local -> world: the hub sits in the old lounge's place
    const float KitchenDoorZ = -11.8f - DZ, PostalDoorZ = -10.3f - DZ, SideDoorW = 1.8f, SideDoorH = 2.6f;   // Game art's room doors
    static readonly Vector3 Counter = new Vector3(-6.6f, 0, -21.2f);   // west of the tree, facing it; bench -> shop <= 6 s
    static readonly float[] SofaAngles = { 40, 95, 140, 215, 250, 325 };   // degrees clockwise from north; N and S axes stay open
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
        Clusters(G(root, "Clusters"));
        Anchors(G(root, "Anchors"));
        root.position = new Vector3(0, 0, DZ);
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
        SideWall(g, "Wall W", wall, XW, KitchenDoorZ);   // the kitchen door opens into the hub's west corridor
        SideWall(g, "Wall E", wall, XE, PostalDoorZ);    // the postal door opens into the east corridor
        Box(g, "Wall S", wall, new Vector3(0, ROOF / 2, ZS), new Vector3(XE - XW + WT, ROOF, WT), true);
        // north wall, with the arch into the workshop at x 0
        float half = ArchW / 2;
        // west of the arch, with the attic door (L2) at x -11, from the attic landing (7.5 m) to 9.7 m
        float d0 = AtticDoorX - 0.7f, d1 = AtticDoorX + 0.7f, wx0 = XW - WT / 2;
        Box(g, "Wall N West", wall, new Vector3((wx0 + d0) / 2, ROOF / 2, ZN), new Vector3(d0 - wx0, ROOF, WT), true);
        Box(g, "Wall N West Below Attic Door", wall, new Vector3(AtticDoorX, AtticY / 2, ZN), new Vector3(1.4f, AtticY, WT), true);
        Box(g, "Wall N West Above Attic Door", wall, new Vector3(AtticDoorX, (AtticY + 2.2f + ROOF) / 2, ZN), new Vector3(1.4f, ROOF - AtticY - 2.2f, WT), true);
        Box(g, "Wall N West 2", wall, new Vector3((d1 - half) / 2, ROOF / 2, ZN), new Vector3(-half - d1, ROOF, WT), true);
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
        // threshold strip over the seam between the hall's floor (ends at world z -5) and the hub's
        Box(g, "Arch Threshold", wood, new Vector3(0, 0.005f, ZN + 0.3f), new Vector3(ArchW, 0.03f, 0.8f));
    }

    // A side wall from the south wall to the north wall, with one 1.8 x 2.6 doorway (the room keeps its own frame).
    static void SideWall(Transform g, string n, Material m, float x, float doorZ)
    {
        float s0 = ZS - WT / 2, n0 = ZN + WT / 2, d0 = doorZ - SideDoorW / 2, d1 = doorZ + SideDoorW / 2;
        Box(g, n + " South", m, new Vector3(x, ROOF / 2, (s0 + d0) / 2), new Vector3(WT, ROOF, d0 - s0), true);
        Box(g, n + " North", m, new Vector3(x, ROOF / 2, (d1 + n0) / 2), new Vector3(WT, ROOF, n0 - d1), true);
        Box(g, n + " Over Door", m, new Vector3(x, (SideDoorH + ROOF) / 2, doorZ), new Vector3(WT, ROOF - SideDoorH, SideDoorW), true);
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
        Slab("Walkway E", 10f, XE, -23f, -15f);   // over the east corridor, beside the east stair
        // rails 0.9 m (elf chest height), with colliders
        Rail(g, new Vector3(-8f, GAL, -31f), new Vector3(-8f, GAL, -23f));
        AtticStair(g);   // L2: from the west gallery's north edge up to the attic door (replaces the rail that closed it)
        Rail(g, new Vector3(-8f, GAL, -31f), new Vector3(8f, GAL, -31f));
        Rail(g, new Vector3(8f, GAL, -31f), new Vector3(8f, GAL, -23f));
        Rail(g, new Vector3(10f, GAL, -23f), new Vector3(10f, GAL, -16.6f));
        Rail(g, new Vector3(10f, GAL, -15f), new Vector3(XE - WT / 2, GAL, -15f));
        // the slide's mouth stays shut until Game Dev's one-way ride exists (delete then)
        Invisible(g, "BLOCKOUT_SlideGate", new Vector3(10f, GAL + 0.6f, -15.8f), new Vector3(0.1f, 1.2f, 1.6f));
        // decorative closed Santa-sized doors (x1.6) on the gallery: Santa's bedroom (W) and Santa's lounge (E), M2
        var door = M("BO_Door", Palette.ElfLeather);
        Box(g, "Door Bedroom (closed)", door, new Vector3(XW + 0.2f, GAL + 2.1f, -29f), new Vector3(0.1f, 4.2f, 3.5f));
        Box(g, "Door Santa Lounge (closed)", door, new Vector3(XE - 0.2f, GAL + 2.1f, -29f), new Vector3(0.1f, 4.2f, 3.5f));
    }

    // L2 attic access: 10 open treads (0.25 m, 0.4 m) over the west corridor, from the gallery (5 m, local z -23) north to a
    // landing at 7.5 m along the north-west wall, and through the attic door in the north wall (vault/Design/Map-v3.md)
    const float AtticDoorX = -11f, AtticY = 7.5f;
    static void AtticStair(Transform g)
    {
        var t = G(g, "Attic Stair");
        var m = M("BO_Stair", Palette.ToyBrown);
        const int steps = 10; const float rise = (AtticY - GAL) / steps, run = 0.4f, z0 = -23f, cx = -11.0f, w = 1.96f;
        for (int i = 0; i < steps; i++)
        {
            float top = GAL + (i + 1) * rise;
            Box(t, "Tread", m, new Vector3(cx, top - 0.05f, z0 + i * run + run / 2), new Vector3(w, 0.1f, run + 0.02f), true);
        }
        var a = new Vector3(cx, GAL, z0 - run); var b = new Vector3(cx, AtticY, z0 + steps * run);
        var dir = (b - a).normalized; var nrm = Vector3.Cross(dir, Vector3.left).normalized; if (nrm.y < 0) nrm = -nrm;
        var ramp = new GameObject("Ramp (collider)"); ramp.transform.SetParent(t, false);
        ramp.transform.SetPositionAndRotation((a + b) / 2 - nrm * 0.05f, Quaternion.LookRotation(dir, nrm));
        ramp.AddComponent<BoxCollider>().size = new Vector3(w, 0.1f, Vector3.Distance(a, b)); ramp.isStatic = true;
        float zl = z0 + steps * run;   // the landing, reaching through the door onto the attic floor
        Box(t, "Attic Landing", M("BO_Structure", Palette.ElfLeather), new Vector3(cx, AtticY - 0.15f, (zl + ZN + 0.6f) / 2), new Vector3(w, 0.3f, ZN + 0.6f - zl), true);
        Rail(t, new Vector3(-10f, GAL + rise, z0), new Vector3(-10f, AtticY, zl));
        Rail(t, new Vector3(-10f, AtticY, zl), new Vector3(-10f, AtticY, ZN - WT / 2));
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
        // set in from the walls (x 8..10), so a 2 m corridor runs behind each one past the kitchen / postal door
        Stair(g, "Stair W", -9.0f);
        Stair(g, "Stair E", 9.0f);
    }

    static void Stair(Transform g, string n, float cx)
    {
        var t = G(g, n);
        var m = M("BO_Stair", Palette.ToyBrown);
        const int steps = 20; const float rise = GAL / steps, run = 0.4f, z0 = -15.0f, w = 2.0f;   // 1.4 m landing before the north wall
        // open treads (0.25 m rise, under the controller's 0.3 m step offset) on two stringers: from the kitchen and postal
        // doors you look under the stair to the tree, instead of at a solid wall
        for (int i = 0; i < steps; i++)
        {
            float zf = z0 - i * run, top = (i + 1) * rise;
            Box(t, "Tread", m, new Vector3(cx, top - 0.05f, zf - run / 2), new Vector3(w, 0.1f, run + 0.02f), true);
        }
        var sa = new Vector3(cx, 0.1f, z0); var sb = new Vector3(cx, GAL - 0.1f, z0 - steps * run);
        foreach (float sx in new[] { -w / 2 + 0.08f, w / 2 - 0.08f })
        {
            var off = new Vector3(sx, -0.12f, 0);
            var st = Prim(PrimitiveType.Cube, t, "Stringer", M("BO_Structure", Palette.ElfLeather), false);
            st.transform.SetPositionAndRotation((sa + sb) / 2 + off, Quaternion.LookRotation(sb - sa));
            st.transform.localScale = new Vector3(0.14f, 0.3f, Vector3.Distance(sa, sb));
        }
        // an invisible ramp over the nosings (30 deg, under the 45 deg slope limit) so the climb is smooth
        var a = new Vector3(cx, 0, z0 + run); var b = new Vector3(cx, GAL, z0 - steps * run);
        var dir = (b - a).normalized; var nrm = Vector3.Cross(dir, Vector3.right).normalized; if (nrm.y < 0) nrm = -nrm;
        var ramp = new GameObject("Ramp (collider)"); ramp.transform.SetParent(t, false);
        ramp.transform.SetPositionAndRotation((a + b) / 2 - nrm * 0.05f, Quaternion.LookRotation(dir, nrm));
        ramp.AddComponent<BoxCollider>().size = new Vector3(w, 0.1f, Vector3.Distance(a, b));
        ramp.isStatic = true;
        // rails on both sides, following the nosings (the stair is open underneath now)
        foreach (float side in new[] { -1f, 1f })
            Rail(t, new Vector3(cx + side * w / 2, rise, z0), new Vector3(cx + side * w / 2, GAL, z0 - steps * run));
    }

    // ------------------------------------------------------------------ the slide: east walkway -> the floor by the arch (visual; the ride is Game Dev's)
    static void Slide(Transform g)
    {
        var m = M("BO_Slide", Palette.ToyYellow);
        var top = new Vector3(9.9f, GAL, -15.8f); var bot = new Vector3(3.0f, 0.35f, -15.8f);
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
        var cc = c.gameObject.AddComponent<BoxCollider>(); cc.center = new Vector3(0, 0.375f, 0); cc.size = new Vector3(3.2f, 0.75f, 0.9f); c.gameObject.isStatic = true;
        LBox(c, "Counter", loud, new Vector3(0, 0.375f, 0), new Vector3(3.2f, 0.75f, 0.9f));
        LBox(c, "Counter Top", M("BO_Rail", Palette.ElfSecondary), new Vector3(0, 0.77f, 0.05f), new Vector3(3.4f, 0.05f, 1.0f));
        foreach (float x in new[] { -1.5f, 1.5f }) LBox(c, "Awning Post", wood, new Vector3(x, 1.3f, -0.35f), new Vector3(0.12f, 2.6f, 0.12f));
        LBox(c, "Awning", loud, new Vector3(0, 2.55f, 0.1f), new Vector3(3.6f, 0.12f, 1.4f), Quaternion.Euler(-15, 0, 0));
        // NIGHT BOARD over the arch, READY BELL on a post west of it
        Box(g, "HUB_NightBoard", M("BO_Board", Palette.Backdrop), new Vector3(0, 5.7f, ZN - 0.2f), new Vector3(7.0f, 2.2f, 0.1f));
        Box(g, "Board Frame", loud, new Vector3(0, 5.7f, ZN - 0.17f), new Vector3(7.4f, 2.6f, 0.06f));
        var bell = G(g, "HUB_ReadyBell"); bell.position = new Vector3(-3.4f, 0, ZN - 1.2f);   // under the board's west end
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
        Anchor(g, "HUB_Bell_Interact", new Vector3(-2.7f, 0, ZN - 1.9f), Yaw(new Vector3(-0.7f, 0, 0.7f)));
        Anchor(g, "HUB_Wardrobe_Interact", new Vector3(XE - 2.2f, 0, -33.5f), 90);
        Anchor(g, "HUB_WorkshopDoor", new Vector3(0, 0, ZN - 0.5f), 0);
        Anchor(g, "HUB_Tree", Tree, 0);
        Anchor(g, "HUB_SlideTop", new Vector3(11.0f, GAL, -15.8f), -90);
        Anchor(g, "HUB_SlideBottom", new Vector3(1.6f, 0, -15.8f), -90);
        Anchor(g, "HUB_Light_Star", Tree + Vector3.up * 12.4f, 0);
        Anchor(g, "HUB_Light_Fire", new Vector3(XE - 1.4f, 0.9f, -24.5f), 0);
        Anchor(g, "HUB_Light_Counter", Counter + Vector3.up * 2.3f, 0);
        // every light is motivated: a lamp prop goes at each anchor, and each one lights its cluster
        Anchor(g, "HUB_Light_Fireside", new Vector3(7.9f, 1.4f, -25.5f), 0);     // table lamp on the fireside table
        Anchor(g, "HUB_Light_Board", new Vector3(0, 6.4f, ZN - 0.5f), 180);       // picture lamp over the night board
        Anchor(g, "HUB_Light_DressUp", new Vector3(9.2f, 2.2f, -33.0f), 0);       // wall lamp by the mirror
        Anchor(g, "HUB_Light_Lounge_W", new Vector3(-6.5f, 4.6f, -24f), 0);       // hung from the west gallery edge, pools on the west sofas
        Anchor(g, "HUB_Light_Lounge_E", new Vector3(6.5f, 4.6f, -27f), 0);
        // end-of-night podium (Game Dev / NightFlow): forward faces the overview camera at the arch, elves line up along
        // local +X ~1.05 m apart (x -1.6..1.6), the giant tree behind them; clear of the slide run-out and the bell
        Anchor(g, "HUB_Podium", new Vector3(0, 0, -16.8f), 0);
        Anchor(g, "HUB_Porch", new Vector3(0, 0, ZS - 1.5f), 180);
        // 4 new near-ring part spots (Spec-Hub §3), 0.4 m up like the jam's MAT_ spots; ring tag = a child named RING_near
        // ring per the bench stopwatch (LevelHub.Walk, slowest of the 4 benches): near <= 6 s (the far benches are 2.6 s from the arch alone), ground <= 9 s (Spec-Hub §3, Idea's PR #4 review)
        var mats = new (string, Vector3, string)[] {
            ("MAT_19", new Vector3(1.8f, 0.4f, -20f), "near"), ("MAT_21", new Vector3(-11.0f, 0.4f, -15.6f), "near"),
            ("MAT_20", new Vector3(8.9f, 0.4f, -28.7f), "ground"), ("MAT_22", new Vector3(-9.6f, 0.4f, -24.6f), "ground"),
            // the old lounge's spots, moved here from Env_Workshop by the re-lay
            ("MAT_10", new Vector3(-11.0f, 0.4f, -22.5f), "ground"), ("MAT_11", new Vector3(11.0f, 0.4f, -21.0f), "ground"),
            ("MAT_12", new Vector3(2.2f, 0.4f, -27.2f), "ground") };
        foreach (var (n, p, ring) in mats) { var t = Anchor(g, n, p, 0); G(t, "RING_" + ring); }
    }

    // ------------------------------------------------------------------ clusters: furniture groups that tell a story, pulled off the walls
    // (Art-Study: no props pushed to the walls, no copy-paste at even spacing; odd counts, varied sizes and angles)
    static void Clusters(Transform g)
    {
        var wood = M("BO_Structure", Palette.ElfLeather);
        var soft = M("BO_Sofa", Palette.ToyBrown);
        var crate = M("BO_Stair", Palette.ToyBrown);
        var gift = M("BO_Gift", Palette.ToyYellow);
        // FIRESIDE: two armchairs angled at the hearth around a little cocoa table (the lamp lights the chairs)
        var fire = new Vector3(XE - 1.4f, 0, -24.5f);
        foreach (var p in new[] { new Vector3(8.4f, 0, -23.8f), new Vector3(8.4f, 0, -27.1f) })
        {
            var c = G(g, "Fireside Armchair"); c.SetPositionAndRotation(p, Quaternion.LookRotation(Flat(fire - p)));
            Solid(c, new Vector3(0, 0.35f, 0), new Vector3(1.0f, 0.7f, 0.9f));
            LBox(c, "Seat", soft, new Vector3(0, 0.2f, 0.05f), new Vector3(1.0f, 0.4f, 0.8f));
            LBox(c, "Back", soft, new Vector3(0, 0.55f, -0.35f), new Vector3(1.0f, 0.7f, 0.2f), Quaternion.Euler(-8, 0, 0));
        }
        var t = G(g, "Cocoa Table"); t.position = new Vector3(7.9f, 0, -25.5f); Solid(t, new Vector3(0, 0.25f, 0), new Vector3(0.6f, 0.5f, 0.6f));
        LCyl(t, "Table", wood, new Vector3(0, 0.25f, 0), 0.3f, 0.5f);
        // SHOP STOCK: an odd stack of crates and a sack beside the counter (what the shop sells comes from somewhere)
        var shop = G(g, "Shop Stock"); shop.SetPositionAndRotation(Counter, Quaternion.LookRotation(Flat(Tree - Counter)));
        var stock = new (Vector3 p, Vector3 s, float yaw)[] { (new Vector3(-2.1f, 0.25f, -0.95f), new Vector3(0.5f, 0.5f, 0.5f), 10),
            (new Vector3(-2.15f, 0.69f, -0.9f), new Vector3(0.38f, 0.38f, 0.38f), -14), (new Vector3(-1.7f, 0.2f, -1.05f), new Vector3(0.4f, 0.4f, 0.35f), 25) };
        foreach (var (p, sz, yaw) in stock) { LBox(shop, "Crate", crate, p, sz, Quaternion.Euler(0, yaw, 0)); }
        Solid(shop, new Vector3(-2.0f, 0.45f, -0.95f), new Vector3(1.0f, 0.9f, 0.6f));   // behind the counter line, off the customers' path
        // DRESS-UP CORNER: wardrobe + mirror + a hat stand and a stool, angled off the wall
        var hat = G(g, "Hat Stand"); hat.position = new Vector3(9.4f, 0, -31.4f); Solid(hat, new Vector3(0, 0.8f, 0), new Vector3(0.4f, 1.6f, 0.4f));
        LCyl(hat, "Pole", wood, new Vector3(0, 0.8f, 0), 0.04f, 1.6f);
        for (int i = 0; i < 3; i++) LCyl(hat, "Hat Peg", M("BO_Interact", Palette.Props), new Vector3(Mathf.Cos(i * 2.1f) * 0.18f, 1.45f + i * 0.05f, Mathf.Sin(i * 2.1f) * 0.18f), 0.09f, 0.12f);
        var stool = G(g, "Stool"); stool.SetPositionAndRotation(new Vector3(8.3f, 0, -33.0f), Quaternion.Euler(0, 20, 0)); Solid(stool, new Vector3(0, 0.17f, 0), new Vector3(0.5f, 0.35f, 0.5f));
        LCyl(stool, "Stool", soft, new Vector3(0, 0.17f, 0), 0.25f, 0.35f);
        // READY: a waiting bench by the bell, slightly turned toward the tree (sit, ring, wait for the others)
        var bench = G(g, "Waiting Bench"); bench.SetPositionAndRotation(new Vector3(-5.6f, 0, ZN - 1.9f), Quaternion.Euler(0, 160, 0));
        Solid(bench, new Vector3(0, 0.2f, 0), new Vector3(1.8f, 0.4f, 0.5f));
        LBox(bench, "Bench", wood, new Vector3(0, 0.2f, 0), new Vector3(1.8f, 0.4f, 0.5f));
        // TREE BASE: five presents piled on the west side of the pot (odd count, three sizes)
        var gifts = new (Vector3 p, float s, float yaw)[] { (new Vector3(-1.9f, 0, -24.6f), 0.7f, 12), (new Vector3(-2.0f, 0, -25.6f), 0.5f, -20),
            (new Vector3(-2.6f, 0, -24.9f), 0.4f, 35), (new Vector3(-1.95f, 0.7f, -24.6f), 0.4f, -5), (new Vector3(-1.5f, 0, -26.2f), 0.35f, 50) };
        foreach (var (p, sz, yaw) in gifts)
        {
            var go = Prim(PrimitiveType.Cube, g, "Present", gift, true);
            go.transform.SetPositionAndRotation(p + Vector3.up * sz / 2, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = Vector3.one * sz;
        }
        // scale checks for review shots: 1.3 m elf posts (EditorOnly, stripped from builds)
        var refs = new GameObject("TEST_ScaleRefs") { tag = "EditorOnly" }.transform; refs.SetParent(g, false);
        refs.gameObject.SetActive(false);   // only Shots turns them on (EditorOnly isn't stripped in editor Play mode)
        foreach (var p in new[] { new Vector3(-4.9f, 0, -26.0f), new Vector3(7.6f, 0, -24.5f), new Vector3(-1.2f, GAL, -32.5f), new Vector3(-1.6f, 0, -15.4f) })
        {
            var e = Prim(PrimitiveType.Capsule, refs, "Elf 1.3 m", M("BO_ElfRef", Palette.ElfPrimary), false);
            e.transform.position = p + Vector3.up * 0.65f; e.transform.localScale = new Vector3(0.56f, 0.65f, 0.56f); e.isStatic = false;
        }
    }

    static void Solid(Transform t, Vector3 center, Vector3 size)
    {
        var c = t.gameObject.AddComponent<BoxCollider>(); c.center = center; c.size = size; t.gameObject.isStatic = true;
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
        // depth in the 15 m atrium (Art-Study: warm lilac exp2 haze); Game art owns the final value
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0x6E / 255f, 0x5A / 255f, 0x7A / 255f); RenderSettings.fogDensity = 0.012f;
    }

    // ------------------------------------------------------------------ the whole house open for testing: Workshop + Env_Hub (additive)
    const string WorkshopPath = "Assets/Scenes/Workshop.unity";
    static Vector3 L(float x, float z, float y = 0) => new Vector3(x, y, z + DZ);   // hub-local -> world

    static void OpenHouse()
    {
        EditorSceneManager.OpenScene(WorkshopPath, OpenSceneMode.Single);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
    }

    // ------------------------------------------------------------------ the stopwatch: a CharacterController with the elf's settings walks waypoints
    // Hub routes start at the arch (world z -6.2). "bench ->" rows walk the same route from each of the 4 bench spawns
    // first and report the slowest bench.
    public static string Walk()
    {
        OpenHouse();
        var arch = L(0, -14.3f);
        var hub = new (string, Vector3[])[]
        {
            ("shop counter",  new[] { arch, L(-4.5f,-16.8f), At("HUB_Shop_Interact") }),
            ("ready bell",    new[] { arch, At("HUB_Bell_Interact") }),
            ("tree (rug edge)", new[] { arch, L(0f,-17.6f) }),
            ("MAT_19",        new[] { arch, At("MAT_19") }),
            ("MAT_21",        new[] { arch, L(-9.6f,-14.2f), L(-11f,-14.6f), At("MAT_21") }),
            ("MAT_20",        new[] { arch, L(6.8f,-17.8f), L(7.1f,-21f), L(7.1f,-26.2f), L(7.4f,-28.6f), At("MAT_20") }),
            ("MAT_22",        new[] { arch, L(-9.6f,-14.2f), L(-11f,-14.6f), L(-11f,-23.5f), At("MAT_22") }),
            ("MAT_10",        new[] { arch, L(-9.6f,-14.2f), L(-11f,-14.6f), At("MAT_10") }),
            ("MAT_11",        new[] { arch, L(9.6f,-14.2f), L(11f,-14.6f), At("MAT_11") }),
            ("MAT_12",        new[] { arch, L(5.2f,-21.3f), L(3.6f,-24.5f), At("MAT_12") }),
        };
        var other = new (string, Vector3[])[]
        {
            ("arch -> kitchen door -> kitchen", new[] { arch, L(-9.6f,-14.2f), L(-11f,-14.6f), L(-11f, KitchenDoorZ), new Vector3(-13.2f, 0, -11.8f) }),
            ("arch -> postal door -> postal",   new[] { arch, L(9.6f,-14.2f), L(11f,-14.6f), L(11f, PostalDoorZ), new Vector3(13.2f, 0, -10.3f) }),
            ("arch -> W stair -> gallery -> slide top", new[] { arch, L(-9f,-14.2f), L(-9f,-23.6f, GAL), L(-10f,-29f, GAL), L(-6f,-33f, GAL), L(6f,-33f, GAL), L(10f,-29f, GAL), L(11f,-22f, GAL), L(11f,-16.4f, GAL) }),
            ("gallery -> E stair down -> arch", new[] { L(9f,-23.6f, GAL), L(9f,-14.2f), arch }),
            ("front door -> shop counter",      new[] { L(0,-33.6f), L(-1.2f,-31.6f), L(-8.4f,-28.4f), L(-7.6f,-24.6f), At("HUB_Shop_Interact") }),
            ("front door -> wardrobe",          new[] { L(0,-33.6f), At("HUB_Wardrobe_Interact") }),
        };
        var benches = new List<Vector3>();
        foreach (var t in Object.FindObjectsByType<Transform>()) if (t.name == "Spawn" && t.position.z > -5f) benches.Add(t.position);
        // the player elf and anything else with a controller would block the probe
        var parked = new List<GameObject>();
        foreach (var c in Object.FindObjectsByType<CharacterController>()) { parked.Add(c.gameObject); c.gameObject.SetActive(false); }
        var sb = new StringBuilder($"{benches.Count} bench spawns\nroute | walk s | reached | final y\n");
        var go = new GameObject("WalkProbe") { hideFlags = HideFlags.HideAndDontSave };
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.3f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.65f, 0); cc.stepOffset = 0.3f; cc.slopeLimit = 45f;
        try
        {
            foreach (var (name, pts) in hub)
            {
                var (t, ok, y) = Probe(cc, pts, sb);
                float worst = 0; bool all = true;
                foreach (var b in benches)
                {
                    var route = new List<Vector3> { b, new Vector3(b.x * 0.25f, 0, -4.0f) }; route.AddRange(pts);
                    var (tb, okb, _) = Probe(cc, route.ToArray(), sb); worst = Mathf.Max(worst, tb); all &= okb;
                }
                sb.Append($"arch -> {name} | {t:0.0} | {(ok ? "yes" : "NO")} | {y:0.00}\n");
                sb.Append($"bench -> {name} (slowest bench) | {worst:0.0} | {(all ? "yes" : "NO")} |\n");
            }
            foreach (var (name, pts) in other)
            {
                var (t, ok, y) = Probe(cc, pts, sb);
                sb.Append($"{name} | {t:0.0} | {(ok ? "yes" : "NO")} | {y:0.00}\n");
            }
        }
        finally { Object.DestroyImmediate(go); foreach (var p in parked) if (p) p.SetActive(true); }
        return sb.ToString();
    }

    static (float, bool, float) Probe(CharacterController cc, Vector3[] pts, StringBuilder sb)
    {
        var go = cc.gameObject;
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
        return (t, ok, go.transform.position.y);
    }

    static Vector3 At(string n) { var g = GameObject.Find(n); var p = g ? g.transform.position : Vector3.zero; p.y = Mathf.Max(0, p.y - 0.4f); return p; }

    // ------------------------------------------------------------------ screenshots from eye height (1.0 m above the floor you stand on), the whole house open
    public static string Shots()
    {
        OpenHouse();
        var parked = new List<GameObject>();
        foreach (var c in Object.FindObjectsByType<CharacterController>()) { parked.Add(c.gameObject); c.gameObject.SetActive(false); }
        Transform refs = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)) if (t.name == "TEST_ScaleRefs") refs = t;
        if (refs) refs.gameObject.SetActive(true);
        var poses = new (string, Vector3, Vector3)[]
        {
            ("bench_P2",       new Vector3(-2.5f, 1f, -2.2f),     new Vector3(-6, 180, 0)),
            ("bench_P4",       new Vector3(7.5f, 1f, -2.2f),      new Vector3(-6, 209, 0)),
            ("arch",           L(0, -14.6f, 1f),                  new Vector3(-10, 180, 0)),
            ("frontdoor",      L(0, -33.6f, 1f),                  new Vector3(-12, 0, 0)),
            ("counter",        L(-1.8f, -19.4f, 1f),              new Vector3(0, 249, 0)),
            ("lounge_board",   L(-3.4f, -21.6f, 1f),              new Vector3(-24, 10, 0)),
            ("fireplace",      L(4.5f, -27.5f, 1f),               new Vector3(0, 72, 0)),
            ("stair_w",        L(-4.5f, -14.6f, 1f),              new Vector3(-12, 228, 0)),
            ("kitchen_door",   new Vector3(-15.5f, 1f, -11.8f),   new Vector3(-4, 90, 0)),
            ("postal_door",    new Vector3(15.5f, 1f, -10.3f),    new Vector3(-4, 270, 0)),
            ("corridor_w",     L(-11f, -15.2f, 1f),               new Vector3(0, 180, 0)),
            ("gallery_s",      L(0, -32f, GAL + 1f),              new Vector3(14, 0, 0)),
            ("gallery_w",      L(-10f, -33.8f, GAL + 1f),         new Vector3(2, 40, 0)),
            ("dressup",        L(2.5f, -29.5f, 1f),               new Vector3(-2, 118, 0)),
            ("slide_top",      L(11f, -18.5f, GAL + 1f),          new Vector3(14, 300, 0)),
        };
        Directory.CreateDirectory("Screenshots");
        foreach (var (n, p, e) in poses) Pose($"Screenshots/hub_{n}.png", p, Quaternion.Euler(e), false);
        // plan view of the hall + hub (hub roof and LVL_Grand ceilings hidden)
        var hidden = new List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>())
            if (r.enabled && r.bounds.min.y > 3.5f) { hidden.Add(r); r.enabled = false; }
        bool fog = RenderSettings.fog; RenderSettings.fog = false;   // 80 m of exp2 haze would hide everything
        Pose("Screenshots/hub_plan.png", new Vector3(0, 80f, -10f), Quaternion.Euler(90, 0, 0), true, 22f);
        RenderSettings.fog = fog;
        foreach (var r in hidden) r.enabled = true;
        if (refs) refs.gameObject.SetActive(false);
        foreach (var p in parked) if (p) p.SetActive(true);
        return $"{poses.Length + 1} shots in Screenshots/hub_*.png";
    }

    // ------------------------------------------------------------------ LVL_Grand after the re-lay: the lounge is gone, the hall's south wall is an arch
    public static string RelayGrand()
    {
        const string path = "Assets/Art/Prefabs/Level/LVL_Grand.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var log = new StringBuilder($"LVL_Grand root at {root.transform.position}\n");
        try
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            Vector3? sign = null;
            foreach (var t in all) if (t && t.name == "Sign LOUNGE") sign = t.position;
            int gone = 0;
            foreach (var t in all)
            {
                if (!t) continue;
                var n = t.name; var p = t.position;
                bool lounge = p.z < -5.3f && p.z > -13.3f && Mathf.Abs(p.x) < 12.2f && p.y < 4f;
                bool drop = n == "Lounge Ceiling" || n == "Big Bauble" || n.Contains("LOUNGE") || (n == "Beam" && lounge)
                            || (n == "Sign Trim" && sign.HasValue && Vector3.Distance(p, sign.Value) < 0.6f);
                if (drop) { Object.DestroyImmediate(t.gameObject); gone++; }
            }
            log.Append($"removed {gone} lounge pieces (ceiling, beams, baubles, the LOUNGE sign)\n");
            // the hall's south wall (z -5) is now the 12 m x 4.2 m arch: split the high wall and the 3.6 m rail around it
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t || Mathf.Abs(t.position.z + 5f) > 0.1f || t.lossyScale.x < 20f) continue;
                if (t.name == "High Wall") { SplitAroundArch(t, 4.2f); log.Append("split High Wall at z -5\n"); }
                else if (t.name == "Rail 3.6") { SplitAroundArch(t, float.MaxValue); log.Append("split Rail 3.6 at z -5\n"); }
            }
            // curtains on the hall's centre south window must clear the arch top
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t && t.name == "Curtain Fold" && Mathf.Abs(t.position.x) < 6f && Mathf.Abs(t.position.z + 4.72f) < 0.1f)
                {
                    const float top = 6.95f, bottom = 4.35f;
                    t.position = new Vector3(t.position.x, (top + bottom) / 2, t.position.z);
                    var s = t.localScale; s.y = (top - bottom) / 2; t.localScale = s;
                }
            // VFX PR #7: hanging decor swings when an elf walks under it, so it can't be static-batched (other static flags stay)
            var swing = new HashSet<string> { "Bauble", "Big Bauble", "Wreath", "Lamp Drum", "Lamp Cap", "Lamp Base", "Lamp Cord", "Star Cord", "Star Point" };
            int unbatched = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t && swing.Contains(t.name))
                {
                    var f = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                    if ((f & StaticEditorFlags.BatchingStatic) != 0) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, f & ~StaticEditorFlags.BatchingStatic); unbatched++; }
                }
            log.Append($"BatchingStatic off on {unbatched} hanging pieces (VFX swing)\n");
            // the hub loads with the house
            var loader = System.Type.GetType("ElfWorkshop.HubLoader, Assembly-CSharp");
            if (loader == null) log.Append("HubLoader type MISSING (compile Assets/Art/Scripts/Level/HubLoader.cs first)\n");
            else if (!root.GetComponent(loader)) { root.AddComponent(loader); log.Append("added HubLoader\n"); }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        // the scene must be in the build list for SceneManager to load it
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(sc => sc.path == ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); log.Append("added Env_Hub to the build scenes\n"); }
        return log.ToString();
    }

    // Replace a long piece on the z -5 wall line by the parts left and right of the arch (x -6..6) and, when the piece
    // reaches above archTop, the part over the arch.
    static void SplitAroundArch(Transform t, float archTop)
    {
        var p = t.position; var s = t.lossyScale;
        float x0 = p.x - s.x / 2, x1 = p.x + s.x / 2, y0 = p.y - s.y / 2, y1 = p.y + s.y / 2;
        void Piece(float a, float b, float c, float d)
        {
            if (b - a < 0.02f || d - c < 0.02f) return;
            var go = Object.Instantiate(t.gameObject, t.parent); go.name = t.name;
            go.transform.position = new Vector3((a + b) / 2, (c + d) / 2, p.z);
            go.transform.localScale = new Vector3(b - a, d - c, s.z);
        }
        Piece(x0, -ArchW / 2, y0, y1);
        Piece(ArchW / 2, x1, y0, y1);
        if (y1 > archTop) Piece(-ArchW / 2, ArchW / 2, Mathf.Max(y0, archTop), y1);
        Object.DestroyImmediate(t.gameObject);
    }

    static void Pose(string path, Vector3 pos, Quaternion rot, bool ortho, float orthoSize = 13.5f)
    {
        var go = new GameObject("HubShotCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Backdrop;
            if (ortho) { cam.orthographic = true; cam.orthographicSize = orthoSize; }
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
