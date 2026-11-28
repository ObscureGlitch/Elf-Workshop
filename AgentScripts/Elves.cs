using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Swap Modeler's elves (Assets/Art/Models/Elves/ElfM_P1..4.fbx, converted by Tools/blender/glb_to_fbx.py) into the
// existing Elf_P1..P4 prefabs IN PLACE: same asset GUIDs, same root components (CapsuleCollider, ElfLook, anything
// Game Dev added), Golden Hat + Coal Smudge kept. Only the visual children change; the new model is scaled to the old
// visual height so colliders and camera heights stay right. ElfGesture finds "Arm R"/"Arm L" in the new model.
//   unity command script run --file AgentScripts/Elves.cs --entry Elves.Swap
public static class Elves
{
    public static string Swap()
    {
        var log = new List<string>();
        for (int n = 1; n <= 4; n++)
        {
            string modelPath = $"Assets/Art/Models/Elves/ElfM_P{n}.fbx", prefabPath = $"Assets/Art/Prefabs/Elf_P{n}.prefab";
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (!imp) { log.Add($"P{n}: missing {modelPath}"); continue; }
            imp.bakeAxisConversion = true; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);   // M_<hex> -> the project's palette materials where they exist
            imp.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var look = root.GetComponent<ElfWorkshop.ElfLook>();
                var so = new SerializedObject(look);
                var golden = so.FindProperty("goldenHat").objectReferenceValue as GameObject;
                var coal = so.FindProperty("coalSmudge").objectReferenceValue as GameObject;
                if (golden) golden.transform.SetParent(root.transform, true);
                if (coal) coal.transform.SetParent(root.transform, true);

                float oldH = Height(root, golden, coal);
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    var c = root.transform.GetChild(i).gameObject;
                    if (c != golden && c != coal) Object.DestroyImmediate(c);
                }
                var vis = (GameObject)Object.Instantiate(model, root.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; vis.transform.localScale = Vector3.one;
                float newH = Height(root, golden, coal);
                if (oldH > 0.1f && newH > 0.1f) vis.transform.localScale = Vector3.one * (oldH / newH);
                foreach (var col in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);

                Transform hat = null, armR = null, nose = null, head = null;
                foreach (var t in vis.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Elf_Hat") hat = t;
                    if (t.name == "Arm R") armR = t;
                    if (t.name == "Elf_Nose") nose = t;
                    if (t.name == "Elf_Head") head = t;
                }
                bool flipped = false;   // the face must point at +Z like the old elves; turn the model if the axis chain left it backwards
                if (nose && head && nose.GetComponent<Renderer>().bounds.center.z < head.GetComponent<Renderer>().bounds.center.z)
                {
                    vis.transform.localRotation = Quaternion.Euler(0, 180, 0); flipped = true;
                }
                if (golden && hat) { golden.transform.position = hat.position; }
                var ownHat = hat ? new[] { hat.gameObject } : new GameObject[0];
                look.Wire(golden, coal, ownHat);
                if (golden) golden.SetActive(false);
                if (coal) coal.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                log.Add($"P{n}: swapped (old {oldH:0.00} m, new {newH:0.00} m, hat {(hat ? "ok" : "MISSING")}, Arm R {(armR ? "ok" : "MISSING")}, face check {(nose && head ? (flipped ? "turned 180" : "ok") : "SKIPPED")}, tris {Tris(vis)})");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    static float Height(GameObject root, GameObject skipA, GameObject skipB)
    {
        float top = 0f;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if ((skipA && r.transform.IsChildOf(skipA.transform)) || (skipB && r.transform.IsChildOf(skipB.transform))) continue;
            if (r is ParticleSystemRenderer) continue;
            top = Mathf.Max(top, r.bounds.max.y - root.transform.position.y);
        }
        return top;
    }

    static int Tris(GameObject g)
    {
        int t = 0;
        foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) t += f.sharedMesh.triangles.Length / 3;
        return t;
    }
}
