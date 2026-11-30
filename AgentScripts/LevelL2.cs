using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

// L2 (Map v3): builds Assets/Scenes/Env_L2.unity from the grey-box FBX (Tools/level/map_v3.py -> Assets/Art/Models/Level/L2_*.fbx).
// HubLoader (on LVL_Grand) loads it with the house. COL_* -> BoxColliders, LIGHT_* -> unshadowed point lights,
// MAT_/WP_/POLE_/MARK_ empties stay as anchors (Game Dev: ScatterParts, the guide arrow, the pole ride).
//   unity command script run --file AgentScripts/LevelL2.cs --entry LevelL2.Build
//   unity command script run --file AgentScripts/LevelL2.cs --entry LevelL2.Shots   (Screenshots/l2_*.png, eye 1.0 m)
public static class LevelL2
{
    const string ScenePath = "Assets/Scenes/Env_L2.unity", ModelDir = "Assets/Art/Models/Level", MatDir = "Assets/Art/Materials";
    static readonly string[] Spaces = { "L2_Warehouse", "L2_PaintShop", "L2_Dock", "L2_Courtyard", "L2_Stables", "L2_Attic" };

    public static string Build()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Env_L2").transform;
        int cols = 0, lights = 0, anchors = 0; long tris = 0;
        foreach (var n in Spaces)
        {
            var src = Model(n);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
            go.name = n;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (!t) continue;
                string tn = t.name;
                if (tn.StartsWith("COL_"))
                {
                    var mf = t.GetComponent<MeshFilter>();
                    if (mf && mf.sharedMesh) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = mf.sharedMesh.bounds.center; b.size = mf.sharedMesh.bounds.size; cols++; }
                    Object.DestroyImmediate(t.GetComponent<MeshRenderer>()); Object.DestroyImmediate(mf);
                    continue;
                }
                var bits = tn.Split('_');
                if (bits.Length >= 4 && bits[0] == "LIGHT")
                {
                    var l = t.gameObject.AddComponent<Light>();
                    l.type = LightType.Point; l.shadows = LightShadows.None;
                    l.color = ColorUtility.TryParseHtmlString("#" + bits[1], out var c) ? c : Color.white;
                    l.intensity = float.Parse(bits[2], System.Globalization.CultureInfo.InvariantCulture);
                    l.range = float.Parse(bits[3], System.Globalization.CultureInfo.InvariantCulture);
                    lights++; continue;
                }
                if (tn.StartsWith("MAT_") || tn.StartsWith("WP_") || tn.StartsWith("POLE_")) anchors++;
                var r = t.GetComponent<MeshRenderer>();
                if (r)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) if (mats[i]) mats[i] = Remap(mats[i].name);
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = tn.Contains("Wall") || tn.Contains("Floor") || tn.Contains("Ceiling") || tn.Contains("Roof") || tn.Contains("Snow")
                        ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    var f = t.GetComponent<MeshFilter>(); if (f && f.sharedMesh) tris += f.sharedMesh.triangles.Length / 3;
                }
                t.gameObject.isStatic = true;
            }
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath)) { list.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
        AssetDatabase.SaveAssets();
        return $"saved {ScenePath}: {tris} tris, {cols} colliders, {lights} lights, {anchors} anchors (MAT_/WP_/POLE_)";
    }

    // eye-height shots inside each new space (Workshop + Env_Hub + Env_L2 open)
    public static string Shots()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity", OpenSceneMode.Single);
        EditorSceneManager.OpenScene("Assets/Scenes/Env_Hub.unity", OpenSceneMode.Additive);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        var parked = new List<GameObject>();
        foreach (var c in Object.FindObjectsByType<CharacterController>()) { parked.Add(c.gameObject); c.gameObject.SetActive(false); }
        var poses = new (string, Vector3, Vector3)[]
        {
            ("warehouse",   new Vector3(13.2f, 1f, -3.5f),  new Vector3(-12, 20, 0)),
            ("paintshop",   new Vector3(21.0f, 1f, -6.0f),  new Vector3(-4, 140, 0)),
            ("dock",        new Vector3(-10.5f, 1f, 15.0f), new Vector3(-10, 50, 0)),
            ("courtyard",   new Vector3(-16.0f, 1f, 6.0f),  new Vector3(-6, -30, 0)),
            ("stables",     new Vector3(-30.8f, 1f, 13.0f), new Vector3(-6, -95, 0)),
            ("attic",       new Vector3(-11.0f, 8.5f, -4.2f), new Vector3(-4, 60, 0)),
            ("attic_stair", new Vector3(-9.0f, 6.0f, -16.2f), new Vector3(-12, -20, 0)),
        };
        Directory.CreateDirectory("Screenshots");
        foreach (var (n, p, e) in poses) Pose($"Screenshots/l2_{n}.png", p, Quaternion.Euler(e));
        foreach (var g in parked) if (g) g.SetActive(true);
        return $"{poses.Length} shots: Screenshots/l2_*.png";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("L2ShotCam") { hideFlags = HideFlags.HideAndDontSave };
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

    static GameObject Model(string n)
    {
        string path = $"{ModelDir}/{n}.fbx";
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!imp) throw new System.Exception("missing model " + path + " (run Tools/level/map_v3.py, then refresh)");
        if (!imp.bakeAxisConversion || imp.importAnimation)
        {
            imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // materials by name, the same rules as AgentScripts/Imports.cs Remap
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
        if (!m && (n.StartsWith("M_")))
        {
            bool glow = n.StartsWith("M_Glow_"), gloss = n.EndsWith("_Gloss");
            string hex = n.Replace("M_Glow_", "").Replace("M_", "").Replace("_Gloss", "");
            var c = ColorUtility.TryParseHtmlString("#" + hex, out var col) ? col : Color.magenta;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", gloss ? 0.55f : 0.3f);
            if (glow) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * 3f); }
            AssetDatabase.CreateAsset(m, path);
        }
        return cache[n] = m;
    }
}
