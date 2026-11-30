using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

// Build 14 (user: "Try build 14 with models"): Modeler's DECORATIVE models only, placed against walls in the new wing,
// lounge and repair corner, clear of MAT_*, stations, FixPanels, belts and doorways. Excluded on purpose: elves, FP hands,
// tape gun, toys/ghosts (gameplay part names), Santa (never visible), and the machine models (a fake FixPanel would confuse).
// One scene root LVL_Props; static, no shadows, one BoxCollider per floor prop (they stand against walls, off walk paths).
//   Props.Build  /  Props.Shots  /  Props.Remove
public static class Props
{
    const string Dir = "Assets/Art/Models/Modeler";
    // model, position (Unity, floor y), yaw (models face +Z), collider?
    static readonly (string m, Vector3 p, float yaw, bool col)[] Place =
    {
        ("ChristmasTree", new Vector3(-19.35f, 0f, 4.2f), 135f, true),     // living room NW corner, by the fireplace
        ("ToyShelf", new Vector3(-14.2f, 0f, 4.68f), 180f, true),          // living room north wall
        ("Lamp", new Vector3(-12.75f, 0f, 4.45f), 0f, true),               // living room NE corner
        ("Hide_ToyChest", new Vector3(-19.5f, 0f, -0.9f), 90f, true),      // living room west wall, under nothing
        ("Hide_JarShelf", new Vector3(-18.4f, 0f, -5.33f), 180f, true),    // kitchen north wall
        ("Hide_Barrel", new Vector3(-19.5f, 0f, -5.65f), 0f, true),        // kitchen NW corner
        ("Bunting", new Vector3(-16.0f, 3.15f, -6.6f), 0f, false),         // across the kitchen
        ("Hide_Sack", new Vector3(19.3f, 0f, -7.0f), 0f, true),            // postal, next to the sorter
        ("Rug", new Vector3(16.0f, 0.08f, -9.6f), 0f, false),             // origin lump dips 8 cm: lifted               // postal floor (flat)
        ("Bunting", new Vector3(16.0f, 3.15f, -11.0f), 0f, false),         // across the postal office
        // (the lounge wall clock went with the lounge: that wall is now the 12 m arch to the hub)
        ("Hide_Crate", new Vector3(-11.45f, 0f, 8.55f), 0f, true),         // repair corner, by the tool shelf
    };

    public static string Build()
    {
        Remove();
        var root = new GameObject("LVL_Props").transform;
        int tris = 0;
        foreach (var (m, p, yaw, col) in Place)
        {
            string path = $"{Dir}/{m}.fbx";
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!imp) return "missing " + path;
            if (!imp.bakeAxisConversion)
            {
                imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
                imp.SaveAndReimport();
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                imp.SaveAndReimport();
            }
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)Object.Instantiate(src, root);
            go.name = m;
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0) * src.transform.rotation);   // keep the FBX root's import rotation
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var b = new Bounds(p, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                b.Encapsulate(r.bounds);
                var f = r.GetComponent<MeshFilter>(); if (f && f.sharedMesh) tris += f.sharedMesh.triangles.Length / 3;
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))   // AmbientLife swings pendulums: keep them out of static batching
                for (var q = t; q && q != go.transform; q = q.parent)
                    if (q.name.StartsWith("Pendulum")) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.BatchingStatic); break; }
            if (col)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                var s = Quaternion.Inverse(go.transform.rotation) * b.size;
                bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            }
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return $"LVL_Props: {Place.Length} props, {tris} tris";
    }

    public static string Remove()
    {
        var old = GameObject.Find("LVL_Props");
        if (old) { Object.DestroyImmediate(old); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); return "removed"; }
        return "none";
    }

    public static string Shots()
    {
        Pose("Screenshots/props_living.png", new Vector3(-13.0f, 1.5f, -3.8f), Quaternion.Euler(8f, -40f, 0f));
        Pose("Screenshots/props_kitchen.png", new Vector3(-13.2f, 1.5f, -11.6f), Quaternion.Euler(8f, -50f, 0f));
        Pose("Screenshots/props_postal.png", new Vector3(13.0f, 1.5f, -12.2f), Quaternion.Euler(8f, 40f, 0f));
        return "shots";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("PropsCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f;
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
