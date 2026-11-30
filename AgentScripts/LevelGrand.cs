using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using TMPro;

// LVL_Grand rebuilt from the Modeler-kit pieces (Tools/level/grand.py -> Assets/Art/Models/Level/Grand_*.fbx).
// Replaces the old raw-cube LVL_Grand (GrandHall.cs, jam). Keeps the prefab asset (GUID) and its root components
// (HubLoader), so Workshop.unity's instance updates in place.
//   unity command script run --file AgentScripts/LevelGrand.cs --entry LevelGrand.Rebuild
public static class LevelGrand
{
    const string PrefabPath = "Assets/Art/Prefabs/Level/LVL_Grand.prefab";
    const string ModelDir = "Assets/Art/Models/Level", MatDir = "Assets/Art/Materials";
    const string Font = "Assets/Art/Fonts/Fredoka-Bold SDF.asset";

    static readonly string[] WorldPieces = { "Grand_Shell", "Grand_GearWall", "Grand_MailTube", "Grand_Cookie", "Grand_TrainRing",
                                             "Grand_PipeRun", "Grand_PotRack", "Grand_MailLine" };

    public static string Rebuild()
    {
        AssetDatabase.Refresh();
        var log = new System.Text.StringBuilder();
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            // one big accent shape per room, the shell, the low rooms' ceiling motifs: authored where they stand
            var world = G(root.transform, "World");
            foreach (var n in WorldPieces) Put(world, n, Vector3.zero, 0f);

            // king-post trusses (the tall rooms' ceiling motif), spanning across each room's short side
            var trusses = G(root.transform, "Trusses");
            foreach (float x in new[] { -10f, -6f, -2f, 2f, 6f, 10f }) Put(trusses, "Grand_Truss_Hall", new Vector3(x, 5.4f, 0f), 0f);
            foreach (float x in new[] { 2f, 6f, 10f }) Put(trusses, "Grand_Truss_Belt", new Vector3(x, 5.4f, 9.07f), 0f);
            foreach (float z in new[] { -3f, 0f, 3f }) Put(trusses, "Grand_Truss_Living", new Vector3(-16.13f, 5.4f, z), 90f);

            // round night-sky windows, only on outside walls (the hall's south wall now opens to the hub)
            var windows = G(root.transform, "Windows");
            PutFacing(windows, "Grand_RoundWindow", new Vector3(11.86f, 5.6f, 0f), Vector3.left);
            PutFacing(windows, "Grand_RoundWindow", new Vector3(-19.86f, 5.1f, 0f), Vector3.right);
            PutFacing(windows, "Grand_RoundWindow", new Vector3(11.86f, 5.1f, 9.07f), Vector3.left);

            // signs (UI font) and painted floor arrows to the stations
            var signs = G(root.transform, "Wayfinding");
            Sign(signs, "TO SANTA", "L", new Vector3(5f, 4.6f, 12.95f), Vector3.back);
            Sign(signs, "REPAIR", "M", new Vector3(-5f, 2.95f, 4.84f), Vector3.back);
            Sign(signs, "TO SANTA", "M", new Vector3(5f, 2.95f, 4.84f), Vector3.back);
            Sign(signs, "HALL", "S", new Vector3(-5f, 2.95f, 5.16f), Vector3.forward);
            Sign(signs, "HALL", "S", new Vector3(5f, 2.95f, 5.16f), Vector3.forward);
            Sign(signs, "LIVING ROOM", "S", new Vector3(-11.84f, 2.3f, -2.5f), Vector3.right);
            Sign(signs, "KITCHEN", "S", new Vector3(-11.84f, 2.95f, -11.8f), Vector3.right);
            Sign(signs, "POSTAL", "S", new Vector3(11.84f, 2.95f, -10.3f), Vector3.left);
            Sign(signs, "SANTA'S MAIL", "M", new Vector3(18.2f, 2.65f, -12.95f), Vector3.forward);
            foreach (float z in new[] { 1.6f, 2.6f, 3.6f, 6.6f, 8.1f, 9.6f }) Put(signs, "Grand_FloorArrow_Cream", new Vector3(-5f, 0.004f, z), 0f);
            foreach (float z in new[] { 1.6f, 2.6f, 3.6f, 5.9f }) Put(signs, "Grand_FloorArrow_Red", new Vector3(5f, 0.004f, z), 0f);

            // LIGHT_<hex>_<intensity>_<range> empties -> warm, unshadowed point lights (the truss uplights)
            int lights = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var bits = t.name.Split('_');
                if (bits.Length < 4 || bits[0] != "LIGHT" || t.GetComponent<Light>()) continue;
                var l = t.gameObject.AddComponent<Light>();
                l.type = LightType.Point; l.shadows = LightShadows.None;
                l.color = ColorUtility.TryParseHtmlString("#" + bits[1], out var c) ? c : Color.white;
                l.intensity = float.Parse(bits[2], System.Globalization.CultureInfo.InvariantCulture);
                l.range = float.Parse(bits[3], System.Globalization.CultureInfo.InvariantCulture);
                lights++;
            }

            // materials by name, static batching everywhere except the train (it can spin later), no shadows from the shell
            int rends = 0; long tris = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<TextMeshPro>()) continue;   // the sign text keeps its font material
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i]) mats[i] = Remap(mats[i].name);
                r.sharedMaterials = mats;
                bool train = false;
                for (var t = r.transform; t; t = t.parent) if (t.name == "Train Pivot") { train = true; break; }
                r.gameObject.isStatic = !train;
                bool shell = false;
                for (var t = r.transform; t; t = t.parent) if (t.name == "Grand_Shell" || t.name.StartsWith("Grand_Truss")) { shell = true; break; }
                r.shadowCastingMode = shell ? ShadowCastingMode.Off : ShadowCastingMode.On;
                rends++;
                var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            }
            log.Append($"rebuilt LVL_Grand: {rends} renderers, {tris} tris, {lights} lights; root components kept: ");
            foreach (var c in root.GetComponents<Component>()) log.Append(c.GetType().Name + " ");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // ------------------------------------------------------------------ before / after shots from the same spots (eye height 1.0 m)
    public static string ShotsBefore() => Shots("before");
    public static string ShotsAfter() => Shots("after");

    static string Shots(string tag)
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Env_Hub.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
        var parked = new List<GameObject>();
        foreach (var c in Object.FindObjectsByType<CharacterController>()) { parked.Add(c.gameObject); c.gameObject.SetActive(false); }
        var poses = new (string, Vector3, Vector3)[]
        {
            ("hall_up",      new Vector3(0f, 1f, -3.5f),     new Vector3(-38, 0, 0)),
            ("hall_east",    new Vector3(-9f, 1f, -3.2f),    new Vector3(-16, 75, 0)),
            ("belt",         new Vector3(5f, 1f, 5.8f),      new Vector3(-14, 0, 0)),
            ("repair",       new Vector3(-5f, 1f, 5.8f),     new Vector3(-8, 25, 0)),
            ("living",       new Vector3(-12.7f, 1f, -2.5f), new Vector3(-16, -80, 0)),
            ("kitchen",      new Vector3(-13.0f, 1f, -11.8f), new Vector3(-6, -80, 0)),
            ("postal",       new Vector3(13.0f, 1f, -10.3f), new Vector3(-8, 115, 0)),
            ("bench_P2",     new Vector3(-2.5f, 1f, 1.8f),   new Vector3(-4, 0, 0)),
            ("arch_to_hub",  new Vector3(-2.5f, 1f, -1.9f),  new Vector3(-8, 172, 0)),   // must still frame the hub tree
        };
        Directory.CreateDirectory("Screenshots");
        foreach (var (n, p, e) in poses) Pose($"Screenshots/grand_{tag}_{n}.png", p, Quaternion.Euler(e));
        foreach (var g in parked) if (g) g.SetActive(true);
        return $"{poses.Length} shots: Screenshots/grand_{tag}_*.png";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("GrandShotCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            go.transform.SetPositionAndRotation(pos, rot);
            var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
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

    // ------------------------------------------------------------------ placing kit models
    static Transform G(Transform p, string n) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }

    static GameObject Model(string n)
    {
        string path = $"{ModelDir}/{n}.fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!imp) throw new System.Exception("missing model " + path + " (run Tools/level/grand.py)");
        if (!imp.bakeAxisConversion || imp.importAnimation)
        {
            imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static GameObject Put(Transform parent, string n, Vector3 pos, float yaw)
    {
        var src = Model(n);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
        go.name = n;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0) * src.transform.rotation);   // keep the FBX root's import rotation
        return go;
    }

    // pieces are authored facing -Z; turn that face toward 'facing' (the room side)
    static GameObject PutFacing(Transform parent, string n, Vector3 pos, Vector3 facing)
    {
        var go = Put(parent, n, pos, 0f);
        go.transform.rotation = Quaternion.LookRotation(-facing) * Model(n).transform.rotation;
        return go;
    }

    static void Sign(Transform parent, string text, string size, Vector3 pos, Vector3 facing)
    {
        var board = PutFacing(parent, "Grand_SignBoard_" + size, pos, facing);
        board.name = "Sign " + text;
        var go = new GameObject("Text " + text);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos + facing * 0.06f, Quaternion.LookRotation(-facing));   // TMP reads from its -Z side
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        tmp.text = text; tmp.color = Palette.ElfSecondary; tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true; tmp.fontSizeMin = 0.3f; tmp.fontSizeMax = 14f; tmp.textWrappingMode = TextWrappingModes.NoWrap;
        var (w, h) = size == "L" ? (6.4f, 1.2f) : size == "M" ? (1.9f, 0.44f) : (1.4f, 0.38f);
        tmp.rectTransform.sizeDelta = new Vector2(w * 0.86f, h * 0.74f);
        tmp.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ materials by name (same rules as AgentScripts/Imports.cs Remap)
    static readonly Dictionary<string, Material> cache = new();
    static Material Remap(string raw)
    {
        string n = raw.Replace(" (Instance)", "");
        int dot = n.IndexOf('.'); if (dot > 0) n = n.Substring(0, dot);
        if (cache.TryGetValue(n, out var m) && m) return m;
        string path = $"{MatDir}/{n}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m && n.StartsWith("MT_"))
        {
            var parts = n.Split('_'); string tex = parts[1], hex = parts[2];
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/T_{tex}.png"));
            m.SetColor("_BaseColor", ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta);
            AssetDatabase.CreateAsset(m, path);
        }
        if (!m)
        {
            bool glow = n.StartsWith("M_Glow_"), gloss = n.EndsWith("_Gloss");
            string hex = n.Replace("M_Glow_", "").Replace("M_", "").Replace("_Gloss", "");
            var c = ColorUtility.TryParseHtmlString("#" + hex, out var col) ? col : Color.magenta;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", gloss ? 0.55f : 0.3f);
            if (glow) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * 3f); }
            AssetDatabase.CreateAsset(m, path);
        }
        return cache[n] = m;
    }
}
