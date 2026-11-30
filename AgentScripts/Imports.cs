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
        foreach (var name in new[] { "Gift_Spare_Red", "Gift_Spare_Green", "Gift_Spare_Gold", "Siren", "Env_Workshop", "Santa", "ShakeStage", "GoldenHat", "Coal", "Conveyor", "FixStation", "Chute" })
        {
            string path = $"{ModelDir}/{name}.fbx";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) { made.Add($"{name}: missing {path}"); continue; }
            Configure(path);
            made.Add(Build(name, path));
        }
        made.Add(TapeMaterial());
        made.Add(GhostMaterial());
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // M_Ghost: see-through glowing pale gold for the toy-building ghost (GhostPulse animates it). No shadows: the
    // ghost's renderers should have shadowCastingMode Off (Game Dev's ghost builder).
    // Quick entry: just the two transparent materials (no FBX rebuild). Verifies they survive a reimport.
    public static string Materials()
    {
        string r = GhostMaterial() + "\n" + TapeMaterial();
        AssetDatabase.ImportAsset(MatDir + "/M_Ghost.mat", ImportAssetOptions.ForceUpdate);
        var g = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Ghost.mat");
        return r + $"\nafter reimport: src {g.GetFloat("_SrcBlend")}, emission {g.IsKeywordEnabled("_EMISSION")}, transparent {g.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")}, alpha {g.GetColor("_BaseColor").a}";
    }

    static string GhostMaterial()
    {
        const string path = MatDir + "/M_Ghost.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetColor("_BaseColor", new Color(1f, 0.92f, 0.62f, 0.35f));
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.4f) * 1.4f);
        m.SetFloat("_Smoothness", 0.6f);
        m.SetFloat("_Metallic", 0f);
        UrpValidate(m);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
        return $"{path} (src {m.GetFloat("_SrcBlend")}, emission {m.IsKeywordEnabled("_EMISSION")}, transparent {m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")}, queue {m.renderQueue})";
    }

    // Run URP's own material setup (what its validation re-derives on import), so the saved state is already the
    // validated one and Unity stops rewriting the file: blend factors from _Surface/_Blend (_SrcBlend becomes One with
    // preserve-specular, which is still normal alpha translucency), keywords, render queue, emission flag.
    static void UrpValidate(Material m)
    {
        BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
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
        m.SetFloat("_Smoothness", 0.35f);   // glossy enough to read as tape, low enough that its highlight never trips bloom (the "tape glows" bug)
        m.SetFloat("_Metallic", 0f);
        UrpValidate(m);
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
            if (name == "Env_Workshop") { AddKit(go); Room(go); }   // AddBeltFrames: off until the kit has a stretchable frame (tiled 1 m modules read choppy)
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

    // ---------- Modeler stations + kitchen kit (Tools/modeler; ART_DIRECTION v2). workshop.py stops emitting its own boxes
    // (KIT flag), the Station_N markers, colliders and belt surfaces stay. Kit pieces are authored in the map's layout.
    static GameObject KitModel(string n)
    {
        string path = $"Assets/Art/Models/Modeler/{n}.fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!imp) return null;
        if (!imp.bakeAxisConversion)
        {
            imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static GameObject KitPut(Transform parent, string n, Vector3 pos, float yaw = 0f, Vector3? scale = null)
    {
        var src = KitModel(n);
        if (!src) return null;
        var go = (GameObject)Object.Instantiate(src, parent);
        go.name = n;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0) * src.transform.rotation);   // keep the FBX root's import rotation
        if (scale.HasValue) go.transform.localScale = Vector3.Scale(src.transform.localScale, scale.Value);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        return go;
    }

    static void AddKit(GameObject root)
    {
        var kit = new GameObject("Kit").transform; kit.SetParent(root.transform, false);
        float[] bx = { -7.5f, -2.5f, 2.5f, 7.5f }, lx = { 1.5f, 3.3f, 6.7f, 8.5f };
        for (int i = 0; i < 4; i++)
        {
            KitPut(kit, $"Station_Bench_P{i + 1}", new Vector3(bx[i], 0f, 0f));
            KitPut(kit, $"Hatch_In_P{i + 1}", new Vector3(bx[i] - 0.8f, 0f, 4.85f));
            KitPut(kit, "Hatch_ToSanta", new Vector3(lx[i], 0f, 12.78f));
        }
        KitPut(kit, "Kitchen_Island", new Vector3(-16.0f, 0f, -8.8f));
        foreach (float oz in new[] { -11.2f, -8.4f }) KitPut(kit, "Kitchen_Oven", new Vector3(-19.45f, 0f, oz), 90f);   // fronts (+Z) face into the kitchen (+X)
    }

    // Belt frames tiled under every belt surface (sized from the surface mesh), legs on the floor-standing station belts.
    static void AddBeltFrames(GameObject root)
    {
        var frames = new GameObject("Kit Belt Frames").transform; frames.SetParent(root.transform, false);
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            bool decor = t.name.StartsWith("DecorBelt") && t.name != "DecorBelts";
            if (!(t.name == "InBelt" || t.name == "OutBelt" || decor)) continue;
            var r = t.GetComponent<Renderer>(); if (!r) continue;
            var b = r.bounds;
            bool alongZ = b.size.z >= b.size.x;
            float len = alongZ ? b.size.z : b.size.x, wid = alongZ ? b.size.x : b.size.z;
            int n = Mathf.Max(1, Mathf.RoundToInt(len));
            float y0 = b.max.y - 0.75f - 0.012f, yaw = alongZ ? 0f : 90f;   // frame top just under the scrolling surface
            for (int k = 0; k < n; k++)
            {
                float a = -len / 2 + (k + 0.5f) * len / n;
                var p = b.center + (alongZ ? new Vector3(0, 0, a) : new Vector3(a, 0, 0)); p.y = y0;
                KitPut(frames, "Belt_Frame_1m", p, yaw, new Vector3(wid / 0.7f, 1f, len / n * 1.06f));   // 6% overlap: no gaps between the rail tiles
            }
            if (!decor)
                for (float a = -len / 2 + 0.3f; a <= len / 2 - 0.29f; a += Mathf.Max(0.6f, (len - 0.6f) / Mathf.Max(1, Mathf.Round(len / 2.5f))))
                {
                    var p = b.center + (alongZ ? new Vector3(0, 0, a) : new Vector3(a, 0, 0)); p.y = y0;
                    KitPut(frames, "Belt_Leg", p, yaw);
                }
        }
        foreach (var r in frames.GetComponentsInChildren<Renderer>(true)) { r.gameObject.isStatic = true; r.shadowCastingMode = ShadowCastingMode.Off; }
    }

    static void Room(GameObject root)
    {
        // The roof, walls and floors must not throw the key light's shadow over the whole map.
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            string n = r.gameObject.name + " " + r.transform.parent?.name;
            bool shell = n.Contains("Walls") || n.Contains("Timber") || n.Contains("Outside") || n.Contains("Window") || n.Contains("Floor");
            // WebGL: only the big furniture casts the key light's shadow; decor, lights and gifts don't (halves the shadow pass).
            bool big = n.Contains("Bench") || n.Contains("Tree") || n.Contains("Sofa") || n.Contains("Fireplace") || n.Contains("Boiler") || n.Contains("TV") || n.Contains("Repair");
            r.shadowCastingMode = !shell && big ? ShadowCastingMode.On : ShadowCastingMode.Off;
            bool hero = false;   // hero lanterns swing (VFX DecorWobble): never batching-static
            for (var t = r.transform; t; t = t.parent) if (t.name.StartsWith("Lantern ")) { hero = true; break; }
            r.gameObject.isStatic = !hero;
        }

        // Blender helpers (Tools/blender/workshop.py): COL_* boxes -> colliders, LIGHT_* empties -> lights, MARK_*@yaw -> anchors.
        var all = root.GetComponentsInChildren<Transform>(true);
        Transform tvMark = null;
        var snowMarks = new List<Transform>();
        foreach (var t in all)
        {
            if (!t) continue;
            string n = t.name;
            if (n.StartsWith("COL_"))
            {
                var mf = t.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh)
                {
                    var b = t.gameObject.AddComponent<BoxCollider>();
                    b.center = mf.sharedMesh.bounds.center; b.size = mf.sharedMesh.bounds.size;
                }
                Object.DestroyImmediate(t.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(mf);
                t.gameObject.isStatic = true;
            }
            else if (n.StartsWith("LIGHT_"))
            {
                var p = n.Split('_');   // LIGHT_<hex>_<intensity>_<range>[_F]
                var l = t.gameObject.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = ColorUtility.TryParseHtmlString("#" + p[1], out var c) ? c : Color.white;
                // v2: practicals carry the warmth against a cool moon key, so they're ~4x the jam values, with 1.7x reach (warm pools dominate where players work) (tuned on the morning board)
                l.intensity = 4.0f * float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
                l.range = 1.7f * float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture);
                bool flick = System.Array.IndexOf(p, "F") > 3, shadow = System.Array.IndexOf(p, "S") > 3;   // LIGHT_<hex>_<i>_<r>[_F][_S]
                l.shadows = shadow ? LightShadows.Soft : LightShadows.None;   // v2: only the fireplaces cast shadows (<= 4 in view)
                if (flick) t.gameObject.AddComponent<ElfWorkshop.FlickerLight>();
                // URP adds this on first render if missing, which showed up as 27 scene overrides: bake it into the prefab
                if (!t.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()) t.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
                t.name = "Light " + p[1];
            }
            else if (n.StartsWith("MARK_") || (n.StartsWith("DecorBelt") && n != "DecorBelts") || (t.parent && t.parent.name.StartsWith("Station_") && n.Length > 3 && n[0] == 'S' && n[2] == '_'))
            {
                // MARK_Name@yaw anywhere, and the station contract: Station_N/SN_Child@yaw -> Station_N/Child
                int at = n.IndexOf('@');
                float yaw = at > 0 ? float.Parse(n.Substring(at + 1), System.Globalization.CultureInfo.InvariantCulture) : 0f;
                string clean = at > 0 ? n.Substring(0, at) : n;
                if (!clean.StartsWith("MARK_") && !clean.StartsWith("DecorBelt")) clean = clean.Substring(3);
                t.name = clean;
                bool decor = clean.StartsWith("DecorBelt");   // wall-mounted present conveyors between two chutes (decoration only)
                if (clean == "InBelt" || clean == "OutBelt" || decor)
                {
                    // Game Dev's ConveyorBelt reads transform.forward as the travel direction, so the object must carry only
                    // the yaw. Bake the import's axis conversion into a copy of the mesh, then set rotation = yaw.
                    var mf = t.GetComponent<MeshFilter>();
                    var want = Quaternion.Euler(0, yaw, 0);
                    var bake = Quaternion.Inverse(want) * t.rotation;
                    var src = mf.sharedMesh;
                    var m = Object.Instantiate(src);
                    m.name = $"{t.parent.name}_{clean}";
                    var vs = src.vertices; var ns = src.normals;
                    for (int k = 0; k < vs.Length; k++) { vs[k] = bake * vs[k]; if (k < ns.Length) ns[k] = bake * ns[k]; }
                    m.vertices = vs; m.normals = ns; m.RecalculateBounds();
                    if (Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) < 1f)   // texture V must run along this belt's travel, not world +Z
                    {
                        var uvs = src.uv;
                        for (int k = 0; k < uvs.Length; k++) uvs[k].y = -uvs[k].y;
                        m.uv = uvs;
                    }
                    AssetDatabase.AddObjectToAsset(m, "Assets/Art/Meshes/Env_Workshop_Fixed.asset");
                    mf.sharedMesh = m;
                    t.rotation = want;
                    var bc = t.gameObject.AddComponent<BoxCollider>();   // thin box at the belt top
                    bc.center = m.bounds.center - new Vector3(0, 0.03f, 0); bc.size = new Vector3(m.bounds.size.x, 0.06f, m.bounds.size.z);
                    t.gameObject.AddComponent<ElfWorkshop.BeltScroll>();
                    t.gameObject.isStatic = false;
                    if (decor)   // station belts stay empty for the players' gifts (user, 16:45); only the decor belts carry presents
                    {
                        var riders = t.gameObject.AddComponent<ElfWorkshop.BeltRiders>();
                        var rso = new SerializedObject(riders);
                        var rp = rso.FindProperty("riderPrefabs");
                        string[] gifts = { "Gift_Spare_Red", "Gift_Spare_Green", "Gift_Spare_Gold" };
                        rp.arraySize = gifts.Length;
                        for (int g = 0; g < gifts.Length; g++) rp.GetArrayElementAtIndex(g).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{gifts[g]}.prefab");
                        rso.FindProperty("scale").floatValue = 0.8f;   // big enough to read above the rails from the floor
                        rso.FindProperty("count").intValue = Mathf.Max(3, Mathf.RoundToInt(m.bounds.size.z / 1.1f));
                        rso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                else t.rotation = Quaternion.Euler(0, yaw, 0);
                if (clean == "MARK_TVScreen") tvMark = t;
                if (clean.StartsWith("MARK_Siren"))   // Game Dev finds it with GetComponentInChildren<SirenLight>()
                {
                    var sirenSrc = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Siren.prefab");
                    if (sirenSrc)
                    {
                        var sir = (GameObject)PrefabUtility.InstantiatePrefab(sirenSrc, t);
                        sir.transform.localPosition = Vector3.zero; sir.transform.localRotation = Quaternion.identity;
                    }
                }
                if (clean.StartsWith("MARK_Snow")) snowMarks.Add(t);
            }
        }

        foreach (var m in snowMarks) Snow2D(root.transform, m);
        if (tvMark) TvCanvas(root.transform, tvMark.position);
    }

    // Real 2D snow: billboarded flake sprites in three parallax layers between the trees and the windows.
    static void Snow2D(Transform root, Transform mark)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_Snowflake.mat");
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_SnowSoft.png"));
            mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, $"{MatDir}/M_Snowflake.mat");
        }
        var layers = new[] { (depth: 0.4f, size: 0.09f, speed: 0.55f, rate: 70f), (depth: 2.0f, size: 0.06f, speed: 0.4f, rate: 90f), (depth: 4.5f, size: 0.035f, speed: 0.28f, rate: 120f) };
        for (int i = 0; i < layers.Length; i++)
        {
            var (depth, size, speed, rate) = layers[i];
            var go = new GameObject($"{mark.name.Replace("MARK_", "")} Layer {i + 1}");
            go.transform.SetParent(root, false);
            go.transform.position = mark.position + mark.forward * depth;          // outward from the window, further = smaller and slower
            go.transform.rotation = mark.rotation * Quaternion.Euler(90, 0, 0);    // emit downward; box spans the marker's right
            bool wide = mark.name.Contains("South");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = 4.2f / speed;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.95f - i * 0.2f);   // far layers fainter
            main.maxParticles = wide ? 600 : 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = wide ? rate : rate * 0.3f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(wide ? 26f : 6f, 0.6f, 0.01f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.35f; noise.scrollSpeed = 0.2f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }

    // World-space canvas on the TV glass (room.py: screen centre x 3.01, y 1.98, front at z 4.645), wired to TvScreen.
    static void TvCanvas(Transform root, Vector3 glass)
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
            t.font = TMPro.TMP_Settings.defaultFontAsset;   // Fredoka (UI.md); its own material, so re-exports keep the UI font
            t.fontSharedMaterial = t.font ? t.font.material : t.fontSharedMaterial;
            t.text = text; t.fontSize = size; t.color = c; t.fontStyle = TMPro.FontStyles.Normal;   // Fredoka is already bold
            t.alignment = TMPro.TextAlignmentOptions.Center; t.raycastTarget = false;
            t.outlineWidth = 0.25f; t.outlineColor = new Color32(0x16, 0x20, 0x2E, 255);
            return t;
        }

        var go = new GameObject("TV Screen", typeof(RectTransform));
        go.transform.SetParent(root, false);
        var rtc = (RectTransform)go.transform;
        rtc.position = glass;   // MARK_TVScreen sits just in front of the glass
        rtc.sizeDelta = new Vector2(1160, 740);
        rtc.localScale = Vector3.one * 0.00138f;   // 1160 x 740 layout fills the 1.6 x 1.02 m screen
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
        var letter = I("From Santa", rtc, S("Assets/Art/UI/T_SantaLetter.png"), new Vector2(170, 136), new Vector2(470, 40));
        letter.transform.localRotation = Quaternion.Euler(0, 0, -8);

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
            m.SetFloat("_Smoothness", tex == "Wood" || tex == "Planks" ? 0.30f : tex == "Stone" || tex == "Tiles" ? 0.15f : tex == "Plaster" ? 0.12f : 0.05f);   // v2 families (ART_DIRECTION §4): painted wood, stone, plaster; felt/rug matte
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
