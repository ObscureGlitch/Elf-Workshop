using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

// Co-op props (Modeler PR #13) wired in by Game art: importer settings for the 4 Coop_ FBX + the springy decal
// (full .meta files, same GUIDs), prefabs under Assets/Art/Prefabs/Coop, and the Gameplay prefab's hooks:
// EventDirector.consolePrefabs, WrapStation.clampPrefab / springyDecal.
//   unity command script run --file AgentScripts/Coop.cs --entry Coop.Build      then  Coop.Shots
public static class Coop
{
    const string Models = "Assets/Art/Models/Modeler", Out = "Assets/Art/Prefabs/Coop";

    public static string Build()
    {
        foreach (var m in new[] { "Coop_Console_L", "Coop_Console_R", "Coop_Clamp", "Coop_Handcart" })
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath($"{Models}/{m}.fbx");
            imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
        }
        const string tex = "Assets/Art/Textures/T_SpringyFlap.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
        ti.textureType = TextureImporterType.Default; ti.textureShape = TextureImporterShape.Texture2D;   // the GUID-only stub imported it as a Cubemap
        ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true;
        ti.SaveAndReimport();

        const string matPath = "Assets/Art/Materials/M_SpringyFlap.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
        var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(tex); if (!t2) return "springy texture did not load"; mat.SetTexture("_BaseMap", t2); mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.5f); mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_Smoothness", 0.2f); mat.SetFloat("_Cull", 0f);   // double-sided card
        EditorUtility.SetDirty(mat);

        Directory.CreateDirectory(Out);
        // Consoles: root pivot 0.45 m above the floor (EventDirector aims at the root, like its placeholder cube); box collider.
        var conL = Prefab("Coop_Console_R", "Console_L", -0.45f, true, 180f);   // turned to face the room (fix panel +Z); the turn swaps sides, so the R model keeps the lever outside
        var conR = Prefab("Coop_Console_L", "Console_R", -0.45f, true, 180f);
        var clamp = Prefab("Coop_Clamp", "Clamp", 0f, false, 0f, 0.5f);   // play check: full size stood as tall as the toy
        Prefab("Coop_Handcart", "Handcart", 0f, true);   // ready for Game Dev's Big Order hook (no runtime hook yet)

        const string gp = "Assets/Prefabs/Gameplay.prefab";
        var root = PrefabUtility.LoadPrefabContents(gp);
        try
        {
            var ed = new SerializedObject(root.GetComponentInChildren<ElfWorkshop.EventDirector>(true));
            var arr = ed.FindProperty("consolePrefabs"); arr.arraySize = 2;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = conL; arr.GetArrayElementAtIndex(1).objectReferenceValue = conR;
            ed.ApplyModifiedPropertiesWithoutUndo();
            var ws = new SerializedObject(root.GetComponentInChildren<ElfWorkshop.WrapStation>(true));
            ws.FindProperty("clampPrefab").objectReferenceValue = clamp;
            ws.FindProperty("springyDecal").objectReferenceValue = mat;
            ws.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, gp);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return "coop props wired";
    }

    static GameObject Prefab(string model, string name, float drop, bool collider, float yaw = 0f, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{model}.fbx");
        var root = new GameObject(name);
        try
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            m.transform.localPosition = new Vector3(0, drop, 0); m.transform.localRotation = Quaternion.Euler(0, yaw, 0) * src.transform.rotation; m.transform.localScale *= scale;   // keep the FBX import rotation
            var b = new Bounds(root.transform.position, Vector3.zero); bool any = false;
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = collider ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
            }
            if (collider) { var bc = root.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; }
            return PrefabUtility.SaveAsPrefabAsset(root, $"{Out}/{name}.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    // The consoles beside station 1's fix panel, as EventDirector places them (its fixStation = S1_FixPanel).
    public static string Shots()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity");
        var fix = GameObject.Find("Station_1")?.transform.Find("FixPanel");
        if (!fix) return "no Station_1/FixPanel";
        var made = new System.Collections.Generic.List<GameObject>();
        try
        {
            for (int i = 0; i < 2; i++)
            {
                var c = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Out}/{(i == 0 ? "Console_L" : "Console_R")}.prefab"));
                c.transform.rotation = fix.rotation;
                c.transform.position = fix.position + fix.right * (i == 0 ? -1.6f : 1.6f) + Vector3.up * 0.45f;
                made.Add(c);
            }
            var cl = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Out}/Clamp.prefab"), fix.position + fix.forward * 2.2f + Vector3.up * 0.75f, Quaternion.identity); made.Add(cl);
            var hc = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Out}/Handcart.prefab"), fix.position + fix.forward * 3.2f - fix.right * 1.5f, fix.rotation); made.Add(hc);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); made.Add(q);
            q.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_SpringyFlap.mat");
            q.transform.localScale = Vector3.one * 0.3f;
            var cam = fix.position + fix.forward * 4.6f + Vector3.up * 1.4f;
            q.transform.position = fix.position + fix.forward * 2.2f + fix.right * 0.5f + Vector3.up * 1.0f;
            q.transform.rotation = Quaternion.LookRotation(q.transform.position - cam);
            Pose("D:/Mini Gamejam/art-staging/morning-board/coop_props_after.png", cam, Quaternion.LookRotation(fix.position + Vector3.up * 0.7f - cam));
        }
        finally { foreach (var g in made) Object.DestroyImmediate(g); }
        return "coop shot";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("CoopCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(pos, rot);
            go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
