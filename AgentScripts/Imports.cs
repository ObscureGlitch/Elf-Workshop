using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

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
        foreach (var name in new[] { "Env_Workshop", "Santa", "ShakeStage", "GoldenHat", "Coal" })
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
            else foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;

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
        Box("Conveyor", new Vector3(5.6f, 0.4f, 0.4f), new Vector3(1.0f, 0.8f, 6.1f));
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
