using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Turns the Blender exports in Assets/Art/Models (made by Tools/blender/*.py) into game prefabs.
//   unity command script run --file AgentScripts/Imports.cs --entry Imports.All
// Materials: Blender names them M_<HEX>, M_<HEX>_Gloss or M_Glow_<HEX>; they map onto Assets/Art/Materials (made if missing).
// Env_Workshop keeps its prefab GUID, so the instance already in Workshop.unity updates in place.
public static class Imports
{
    const string ModelDir = "Assets/Art/Models", MatDir = "Assets/Art/Materials", PrefabDir = "Assets/Art/Prefabs";

    public static string All()
    {
        var made = new List<string>();
        foreach (var name in new[] { "Env_Workshop", "Santa", "ShakeStage", "GoldenHat", "Coal", "Conveyor", "FixStation", "Chute", "Siren", "Gift_Spare_Red", "Gift_Spare_Green", "Gift_Spare_Gold" })
        {
            string path = $"{ModelDir}/{name}.fbx";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) { made.Add($"{name}: missing {path}"); continue; }
            Configure(path);
            made.Add(Build(name, path));
        }
        made.Add(TapeMaterial());
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // M_Tape: glossy cream, a little see-through, like the clear tape in 14-tape-strips.
    static string TapeMaterial()
    {
        const string path = MatDir + "/M_Tape.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f);   // transparent
        m.SetFloat("_Blend", 0f);     // alpha
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetColor("_BaseColor", new Color(0.96f, 0.91f, 0.76f, 0.82f));
        m.SetFloat("_Smoothness", 0.85f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return path;
    }

    static void Configure(string path)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(path);
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.bakeAxisConversion = true;   // Blender Z-up -> Unity Y-up baked into the meshes (no -90 X on objects)
        mi.importCameras = false;
        mi.importLights = false;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        mi.isReadable = true;   // so Build can copy meshes and recalculate their bounds (baked axis conversion leaves them unrotated)
        mi.meshCompression = ModelImporterMeshCompression.Medium;   // smaller WebGL download
        mi.importNormals = ModelImporterNormals.Import;
        mi.SaveAndReimport();
    }

    static string Build(string name, string modelPath)
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            SceneManager.MoveGameObjectToScene(go, preview);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.position = Vector3.zero;
            // The FBX root carries the axis conversion (90 deg on X). Fold it into the children so the prefab root is
            // identity: scene instances override the root rotation (placing or turning a prefab), which would tip it over.
            var rootRot = go.transform.rotation;
            foreach (Transform c in go.transform)
            {
                c.localPosition = rootRot * c.localPosition;
                c.localRotation = rootRot * c.localRotation;
            }
            go.transform.rotation = Quaternion.identity;

            int swapped = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i]) { mats[i] = Remap(mats[i].name); swapped++; }
                r.sharedMaterials = mats;
            }

            FixBounds(go, name);
            if (name == "Env_Workshop") Room(go);
            else
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                Extras(go, name);
            }

            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            return $"{name}: {swapped} material slots";
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    // Unity's bakeAxisConversion rotates the vertices but keeps the old (unrotated) mesh bounds, which breaks culling
    // and anything that measures renderer bounds. Copy each mesh into Assets/Art/Meshes/<name>_Fixed.asset with fresh bounds.
    static void FixBounds(GameObject go, string name)
    {
        string path = $"Assets/Art/Meshes/{name}_Fixed.asset";
        AssetDatabase.DeleteAsset(path);
        bool first = true;
        var done = new Dictionary<Mesh, Mesh>();
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var src = mf.sharedMesh;
            if (!src) continue;
            if (!done.TryGetValue(src, out var copy))
            {
                copy = Object.Instantiate(src);
                copy.name = src.name;
                copy.RecalculateBounds();
                copy.UploadMeshData(true);   // not readable at runtime: keeps WebGL memory down
                if (first) { AssetDatabase.CreateAsset(copy, path); first = false; } else AssetDatabase.AddObjectToAsset(copy, path);
                done[src] = copy;
            }
            mf.sharedMesh = copy;
        }
    }

    // Gameplay-prop extras: simple colliders, the belt scroll, the siren light.
    static void Extras(GameObject go, string name)
    {
        BoxCollider Box(Vector3 c, Vector3 size, bool trigger = false)
        {
            var b = go.AddComponent<BoxCollider>(); b.center = c; b.size = size; b.isTrigger = trigger; return b;
        }
        switch (name)
        {
            case "Conveyor":   // 4 m along +z, belt top at 0.75
                Box(new Vector3(0, 0.4f, 0), new Vector3(0.95f, 0.8f, 4.0f));
                var belt = go.transform.Find("Belt Surface");
                if (belt) belt.gameObject.AddComponent<ElfWorkshop.BeltScroll>();
                break;
            case "FixStation":
                Box(new Vector3(0, 1.2f, 0.15f), new Vector3(0.9f, 1.1f, 0.3f));
                break;
            case "Chute":      // solid pipe, trigger in the funnel mouth for "gift dropped in"
                Box(new Vector3(0, 0.75f, 0), new Vector3(0.62f, 1.5f, 0.62f));
                Box(new Vector3(0, 1.55f, 0), new Vector3(1.0f, 0.3f, 1.0f), trigger: true);
                break;
            case "Siren":
            {
                var l = new GameObject("Spin Light").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.transform.localPosition = new Vector3(0, 0.15f, 0);
                l.transform.localRotation = Quaternion.Euler(20, 0, 0);
                l.type = LightType.Spot; l.spotAngle = 50f; l.range = 8f; l.color = new Color(1f, 0.15f, 0.1f); l.shadows = LightShadows.None;
                var s = go.AddComponent<ElfWorkshop.SirenLight>();
                var so = new SerializedObject(s); so.FindProperty("spin").objectReferenceValue = l; so.ApplyModifiedPropertiesWithoutUndo();
                break;
            }
            default:
                if (name.StartsWith("Gift_Spare"))
                {
                    var r = go.GetComponentInChildren<Renderer>();
                    var b = new Bounds(go.transform.position, Vector3.zero);
                    foreach (var rr in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(rr.bounds);
                    Box(b.center - go.transform.position, b.size);
                }
                break;
        }
    }

    // ---------- room: colliders where the elf can bump, warm lights, snow, no ceiling shadows ----------

    static void Room(GameObject root)
    {
        // The roof and walls must not throw the key light's shadow over the whole room.
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            string n = r.gameObject.name + " " + r.transform.parent?.name;
            bool shell = n.Contains("Walls") || n.Contains("Timber") || n.Contains("Outside") || n.Contains("Window") || n.Contains("Floor");
            r.shadowCastingMode = shell ? ShadowCastingMode.Off : ShadowCastingMode.On;
            r.gameObject.isStatic = true;
        }

        // The decorative belt along the right wall is replaced by Game Dev's working Conveyor prefabs.
        var deco = root.transform.Find("Conveyor");
        if (deco) Object.DestroyImmediate(deco.gameObject);

        var cols = new GameObject("Colliders").transform;
        cols.SetParent(root.transform, false);
        void Box(string n, Vector3 center, Vector3 size)
        {
            var b = new GameObject(n).AddComponent<BoxCollider>();
            b.transform.SetParent(cols, false);
            b.center = center; b.size = size;
        }
        // Same walls as before (inner faces x +-7, z 5.25 and -6), and Game Dev's bench footprint.
        Box("Wall Back", new Vector3(0, 1.8f, 5.38f), new Vector3(14.6f, 3.6f, 0.25f));
        Box("Wall Front", new Vector3(0, 1.8f, -6.13f), new Vector3(14.6f, 3.6f, 0.25f));
        Box("Wall Left", new Vector3(-7.13f, 1.8f, -0.4f), new Vector3(0.25f, 3.6f, 11.8f));
        Box("Wall Right", new Vector3(7.13f, 1.8f, -0.4f), new Vector3(0.25f, 3.6f, 11.8f));
        var bench = new GameObject("Bench Collider").AddComponent<BoxCollider>();   // ToySpot sits on this at y 0.6
        bench.transform.SetParent(root.transform, false);
        bench.center = new Vector3(0, 0.3f, 1.5f); bench.size = new Vector3(4f, 0.6f, 1.6f);
        Box("Fireplace", new Vector3(-4.3f, 0.9f, 4.85f), new Vector3(2.8f, 1.8f, 0.9f));
        Box("Tree", new Vector3(-1.6f, 0.9f, 4.3f), new Vector3(1.6f, 1.8f, 1.6f));
        Box("Machine", new Vector3(5.7f, 0.9f, 4.2f), new Vector3(1.8f, 1.8f, 1.7f));
        Box("Shelves", new Vector3(-6.75f, 1.2f, -1.0f), new Vector3(0.45f, 2.4f, 3.3f));
        Box("Side Table", new Vector3(-4.6f, 0.35f, 0.8f), new Vector3(1.6f, 0.7f, 0.8f));

        // Warm practical lights (no shadows: cheap on WebGL); bloom catches the emissive glass and flames.
        var lights = new GameObject("Lights").transform;
        lights.SetParent(root.transform, false);
        void Point(string n, Vector3 at, string hex, float intensity, float range, bool flicker)
        {
            var l = new GameObject(n).AddComponent<Light>();
            l.transform.SetParent(lights, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.white;
            l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            if (flicker) l.gameObject.AddComponent<ElfWorkshop.FlickerLight>();
        }
        Point("Fire Light", new Vector3(-4.3f, 0.7f, 4.4f), "FF8A2A", 2.5f, 6f, true);
        Point("Lantern Light A", new Vector3(-2.6f, 2.4f, 0.2f), "FFD27A", 1.2f, 5f, false);
        Point("Lantern Light B", new Vector3(2.6f, 2.4f, 0.2f), "FFD27A", 1.2f, 5f, false);
        Point("Tree Light", new Vector3(-1.6f, 1.4f, 3.6f), "FFC870", 0.8f, 3f, true);

        Snow(root.transform);
        TvCanvas(root.transform);
    }

    // World-space canvas on the TV glass (room.py: screen centre x 3.01, y 1.98, front at z 4.645), wired to TvScreen.
    static void TvCanvas(Transform root)
    {
        Sprite S(string p)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            if (ti == null) return null;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        RectTransform R(string n, Transform parent, Vector2 size, Vector2 pos)
        {
            var rt = (RectTransform)new GameObject(n, typeof(RectTransform)).transform;
            rt.SetParent(parent, false); rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }
        Image I(string n, Transform parent, Sprite s, Vector2 size, Vector2 pos, Color? c = null)
        {
            var img = R(n, parent, size, pos).gameObject.AddComponent<Image>();
            img.sprite = s; img.preserveAspect = true; img.raycastTarget = false; img.color = c ?? Color.white;
            return img;
        }
        TMPro.TextMeshProUGUI T(string n, Transform parent, string text, float size, Vector2 box, Vector2 pos, Color c)
        {
            var t = R(n, parent, box, pos).gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = c; t.fontStyle = TMPro.FontStyles.Bold;
            t.alignment = TMPro.TextAlignmentOptions.Center; t.raycastTarget = false;
            t.outlineWidth = 0.25f; t.outlineColor = new Color32(0x16, 0x20, 0x2E, 255);
            return t;
        }

        var go = new GameObject("TV Screen", typeof(RectTransform));
        go.transform.SetParent(root, false);
        var rtc = (RectTransform)go.transform;
        rtc.localPosition = new Vector3(3.01f, 1.98f, 4.635f);   // just in front of the glass face (z 4.645)
        rtc.sizeDelta = new Vector2(1160, 740);
        rtc.localScale = Vector3.one * 0.001f;   // 1 canvas unit = 1 mm
        var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;

        I("Glass", rtc, S("Assets/Art/UI/T_Screen.png"), new Vector2(1160, 740), Vector2.zero).preserveAspect = false;
        var toy = I("Toy", rtc, null, new Vector2(430, 430), new Vector2(-40, 30));
        var moodBack = I("Mood Back", rtc, S("Assets/Art/UI/T_Dot.png"), new Vector2(150, 150), new Vector2(-470, 230));
        var mood = I("Mood Icon", moodBack.transform, null, new Vector2(100, 100), Vector2.zero);
        var dot = S("Assets/Art/UI/T_Dot.png");
        var pips = new Image[5];
        for (int i = 0; i < 5; i++) pips[i] = I($"Pip {i + 1}", rtc, dot, new Vector2(40, 40), new Vector2(330 + i * 52, 290));
        var hats = new Image[4]; var checks = new Image[4]; var scores = new TMPro.TMP_Text[4];
        var check = S("Assets/Art/UI/T_Check.png");
        for (int i = 0; i < 4; i++)
        {
            var slot = R($"Player {i + 1}", rtc, new Vector2(240, 150), new Vector2(-390 + i * 260, -270));
            hats[i] = I("Hat", slot, S($"Assets/Art/UI/T_Hat_P{i + 1}.png"), new Vector2(110, 110), new Vector2(-55, 0));
            scores[i] = T("Score", slot, "0", 64, new Vector2(140, 90), new Vector2(60, 0), Color.white);
            checks[i] = I("Done", slot, check, new Vector2(64, 64), new Vector2(-15, 40));
        }
        var flash = T("Flash", rtc, "", 260, new Vector2(1100, 400), new Vector2(0, 20), Palette.Accent);

        var icons = new List<Sprite>();
        foreach (var guid in AssetDatabase.FindAssets("T_Icon_Toy_ t:Texture2D", new[] { "Assets/Art/UI/Icons" }))
            icons.Add(S(AssetDatabase.GUIDToAssetPath(guid)));
        var moods = new[] { "Tidy", "Weird", "Rush", "Fragile" };
        var moodSprites = new Sprite[4];
        for (int i = 0; i < 4; i++) moodSprites[i] = S($"Assets/Art/UI/T_Mood_{moods[i]}.png");

        toy.enabled = false; mood.enabled = false; moodBack.enabled = false;   // nothing on screen until ShowOrder
        foreach (var c in checks) c.enabled = false;
        var tv = go.AddComponent<ElfWorkshop.TvScreen>();
        var so = new SerializedObject(tv);
        so.FindProperty("toy").objectReferenceValue = toy;
        so.FindProperty("mood").objectReferenceValue = mood;
        so.FindProperty("moodBack").objectReferenceValue = moodBack;
        so.FindProperty("flash").objectReferenceValue = flash;
        void Arr(string prop, Object[] items) { var p = so.FindProperty(prop); p.arraySize = items.Length; for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i]; }
        Arr("pips", pips); Arr("hats", hats); Arr("checks", checks); Arr("scores", scores);
        Arr("toyIcons", icons.ToArray()); Arr("moodIcons", moodSprites);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Snow(Transform root)
    {
        var go = new GameObject("Snow");
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(0.8f, 3.2f, 5.6f);   // just outside the arched window
        go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.playOnAwake = true;
        main.startLifetime = 6f; main.startSpeed = 0.4f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
        main.startColor = Color.white; main.maxParticles = 200;
        var em = ps.emission; em.rateOverTime = 30f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(2.4f, 0.6f, 0.01f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.1f; noise.frequency = 0.5f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_Confetti.mat");
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- materials ----------

    static readonly Dictionary<string, Material> cache = new();

    // "M_9A6440", "M_F5C542_Gloss", "M_Glow_FFD27A" (Unity may append " (Instance)" or ".001").
    static Material Remap(string raw)
    {
        string n = raw.Replace(" (Instance)", "");
        int dot = n.IndexOf('.'); if (dot > 0) n = n.Substring(0, dot);
        if (cache.TryGetValue(n, out var m) && m) return m;
        string path = $"{MatDir}/{n}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m && n.StartsWith("MT_"))
        {
            // "MT_Wood_9A6440": palette color tinting a hand-made detail texture (Tools/make_textures.py).
            var parts = n.Split('_');
            string tex = parts[1], hex = parts[2];
            var c = ColorUtility.TryParseHtmlString("#" + hex, out var col) ? col : Color.magenta;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/T_{tex}.png"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", tex == "Wood" ? 0.18f : tex == "Stone" ? 0.1f : 0.03f);   // wood a touch waxed, plaster and felt matte
            m.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(m, path);
        }
        if (!m)
        {
            bool glow = n.StartsWith("M_Glow_"), gloss = n.EndsWith("_Gloss");
            string hex = n.Replace("M_Glow_", "").Replace("M_", "").Replace("_Gloss", "");
            var c = ColorUtility.TryParseHtmlString("#" + hex, out var col) ? col : Color.magenta;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", gloss ? 0.75f : 0.2f);
            m.SetFloat("_Metallic", gloss && hex == "F5C542" ? 0.5f : 0f);
            if (glow)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", c * 3f);   // above bloom's threshold of 1
            }
            AssetDatabase.CreateAsset(m, path);
        }
        return cache[n] = m;
    }
}
