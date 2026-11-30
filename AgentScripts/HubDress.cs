using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

// Hub dressing (Game art, on Level design's Env_Hub blockout; vault/Design/Art-Hub.md, ART_DIRECTION v2).
// - the giant tree (Assets/Art/Models/Env_HubTree.fbx from Tools/blender/hub_tree.py) on HUB_Tree; the blockout placeholder
//   keeps its collider, loses its renderers
// - warm practical lights on the HUB_Light_* anchors (star + fire shadowed, the rest tight unshadowed pools)
// - moonlit window panes; BO_* blockout materials restyled to the palette families (felt / painted / plaster / planks)
// Everything lives under one child "HUB_Dressing" of the Env_Hub root, so it's easy to see and to remove.
//   unity command script run --file AgentScripts/HubDress.cs --entry HubDress.Build   then  HubDress.Shots
public static class HubDress
{
    const string HubScene = "Assets/Scenes/Env_Hub.unity", TreeFbx = "Assets/Art/Models/Env_HubTree.fbx";
    static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

    public static string Build()
    {
        var scene = EditorSceneManager.OpenScene(HubScene, OpenSceneMode.Single);
        Transform Find(string n) { foreach (var g in scene.GetRootGameObjects()) foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        var hubRoot = scene.GetRootGameObjects()[0].transform;
        var old = Find("HUB_Dressing"); if (old) Object.DestroyImmediate(old.gameObject);
        var dress = new GameObject("HUB_Dressing").transform; dress.SetParent(hubRoot, false);

        // --- tree
        var imp = (ModelImporter)AssetImporter.GetAtPath(TreeFbx);
        if (!imp.bakeAxisConversion)
        {
            imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
        }
        var anchor = Find("HUB_Tree");
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(TreeFbx);
        var tree = (GameObject)PrefabUtility.InstantiatePrefab(src, dress);   // a model-prefab instance: small scene diff, follows FBX re-exports
        tree.name = "HUB_GiantTree";
        tree.transform.SetPositionAndRotation(anchor.position, src.transform.rotation);
        int lights = 0;
        foreach (var t in tree.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("LIGHT_")) { var p = t.name.Split('_'); var l = t.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = Hex("#" + p[1]); l.intensity = 6f; l.range = 14f; l.shadows = LightShadows.None; t.gameObject.AddComponent<UniversalAdditionalLightData>(); t.name = "Light Star"; lights++; }
            // default look = a "good night" tree: lit bulbs and garland, plain baubles; TreeLights (VFX) drives the states at runtime
            if (t.name.StartsWith("BulbsDim_") || t.name.StartsWith("Tree_OrnamentsLit") || (t.name.StartsWith("Tree_Garland_") && !t.name.StartsWith("Tree_GarlandLit") && !t.name.StartsWith("Tree_GarlandRope"))) t.gameObject.SetActive(false);
        }
        foreach (var r in tree.GetComponentsInChildren<Renderer>(true)) { r.gameObject.isStatic = true; r.shadowCastingMode = r.name.StartsWith("Tree_Body") || r.name.StartsWith("Tree_Pot") ? ShadowCastingMode.On : ShadowCastingMode.Off; }
        var ph = Find("BLOCKOUT_TreePlaceholder");
        if (ph) foreach (var r in ph.GetComponentsInChildren<Renderer>(true)) r.enabled = false;   // keep its trunk/pot collider

        // --- pass 2: window frames/sills/snow, wall vignettes, garland swags (Tools/blender/hub_dress.py, built in world coords)
        const string DressFbx = "Assets/Art/Models/Env_HubDress.fbx";
        var dimp = (ModelImporter)AssetImporter.GetAtPath(DressFbx);
        if (!dimp.bakeAxisConversion)
        {
            dimp.bakeAxisConversion = true; dimp.importAnimation = false; dimp.animationType = ModelImporterAnimationType.None;
            dimp.SaveAndReimport();
            dimp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            dimp.SaveAndReimport();
        }
        var dsrc = AssetDatabase.LoadAssetAtPath<GameObject>(DressFbx);
        var set = (GameObject)PrefabUtility.InstantiatePrefab(dsrc, dress);
        set.name = "HUB_DressSet";
        set.transform.SetPositionAndRotation(Vector3.zero, dsrc.transform.rotation);
        foreach (var r in set.GetComponentsInChildren<Renderer>(true)) { r.gameObject.isStatic = true; r.shadowCastingMode = ShadowCastingMode.Off; }

        // --- practical lights on Level design's anchors
        void Lamp(string a, string hex, float i, float range, bool shadow, bool flicker = false)
        {
            var at = Find(a); if (!at) return;
            var go = new GameObject("Light " + a.Replace("HUB_Light_", "")); go.transform.SetParent(dress, false); go.transform.position = at.position;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Hex(hex); l.intensity = i; l.range = range;
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            go.AddComponent<UniversalAdditionalLightData>();
            if (flicker) go.AddComponent<ElfWorkshop.FlickerLight>();
            lights++;
        }
        // pass 2: the same punch as the hall's light-warmth pass (x1.6, a touch more range)
        Lamp("HUB_Light_Fire", "#FF8A2A", 11f, 11f, true, true);
        Lamp("HUB_Light_Counter", "#FFC27A", 6.5f, 7.5f, false);
        Lamp("HUB_Light_Fireside", "#FFC27A", 5f, 6f, false);
        Lamp("HUB_Light_Board", "#FFD9A0", 5.5f, 7f, false);
        Lamp("HUB_Light_DressUp", "#FFC27A", 5f, 6f, false);
        Lamp("HUB_Light_Lounge_W", "#FFC27A", 8f, 10f, false);
        Lamp("HUB_Light_Lounge_E", "#FFC27A", 8f, 10f, false);
        // tree fill: warm light from the star's side onto the lower tiers so they don't drop to near-black
        void Fill(string n, Vector3 at, float i, float range)
        {
            var go = new GameObject(n); go.transform.SetParent(dress, false); go.transform.position = at;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Hex("#FFD9A0"); l.intensity = i; l.range = range; l.shadows = LightShadows.None;
            go.AddComponent<UniversalAdditionalLightData>(); lights++;
        }
        Fill("Light Tree Fill S", anchor.position + new Vector3(0f, 4.5f, -5.5f), 6f, 10f);
        Fill("Light Tree Fill N", anchor.position + new Vector3(0f, 6.5f, 5.5f), 5f, 10f);

        // --- blockout materials -> palette families (the meshes stay Level design's)
        void Mat(string bo, string hex, float smooth, string tex = null, Vector2? tiling = null, Color? emit = null, float metal = 0f)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/Blockout/{bo}.mat"); if (!m) return;
            m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            m.SetTexture("_BaseMap", tex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/T_{tex}.png"));
            m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            var nrm = tex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/T_{tex}_N.png");   // AR6
            m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 0.7f);
            if (nrm) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            EditorUtility.SetDirty(m);
        }
        Mat("BO_Wall", "#FFFFFF", 0.12f, "WallHolly", new Vector2(8f, 7f));   // AR6: holly wallpaper (RGB, white tint); blockout UVs are 0-1 per face, ~2 m repeat on the 15 m walls
        Mat("BO_Floor", "#9A6844", 0.30f, "Planks", new Vector2(22, 22));
        Mat("BO_Ceiling", "#5E3A24", 0.25f, "Wood", new Vector2(6, 6));
        Mat("BO_Structure", "#86563A", 0.30f, "Wood", new Vector2(2, 2));
        Mat("BO_Stair", "#9A6440", 0.30f, "Wood");
        Mat("BO_Rail", "#5E3A24", 0.30f, "Wood");
        Mat("BO_Door", "#6B3E26", 0.30f, "Wood");
        Mat("BO_Sofa", "#2E6A8E", 0.05f, "Felt");
        Mat("BO_Rug", "#C8423F", 0.05f, "Rug", new Vector2(4, 4));
        Mat("BO_Stone", "#C9805E", 0.15f, "Brick", new Vector2(3, 4));   // AR6: the fireplace is brick
        Mat("BO_Board", "#232B42", 0.20f);
        Mat("BO_Slide", "#FFE15A", 0.55f);
        Mat("BO_Gift", "#D2393D", 0.55f);
        Mat("BO_Interact", "#D2393D", 0.30f);
        Mat("BO_Star", "#F5C542", 0.70f, null, null, Hex("#F5C542") * 3f, 1f);
        Mat("BO_Window", "#FFFFFF", 0.60f, "NightSky", null, Color.white * 0.9f);   // pass 2: moon + stars + snowy hills
        var win = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Blockout/BO_Window.mat");
        win.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_NightSky.png"));   // moonlit night glass: cool, softly glowing

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return $"hub dressed: tree + {lights} lights, blockout restyled";
    }

    // The hub as the player sees it: Workshop + Env_Hub together (as at runtime).
    public static string Shots()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity", OpenSceneMode.Single);
        EditorSceneManager.OpenScene(HubScene, OpenSceneMode.Additive);
        const string B = "D:/Mini Gamejam/art-staging/morning-board";
        Directory.CreateDirectory(B);
        Pose($"{B}/hub_frontdoor_after.png", new Vector3(0f, 1.6f, -25.6f), Quaternion.Euler(-12f, 0f, 0f));
        Pose($"{B}/hub_from_bench_after.png", new Vector3(-2.5f, 1.0f, -1.7f), Quaternion.Euler(-2f, 180f, 0f));
        Pose($"{B}/hub_gallery_after.png", new Vector3(-9.5f, 6.2f, -26.0f), Quaternion.Euler(10f, 50f, 0f));
        Pose($"{B}/hub_fireside_after.png", new Vector3(5.0f, 1.5f, -22.5f), Quaternion.Euler(2f, 50f, 0f));
        return "hub shots";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("HubCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            go.transform.SetPositionAndRotation(pos, rot);
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
