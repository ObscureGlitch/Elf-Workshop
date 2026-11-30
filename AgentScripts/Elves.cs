using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Swap Modeler's elves (Assets/Art/Models/Modeler/Elf_P1..4.fbx: pre-turned to face +Z, scale 1, root identity) into the
// existing Elf_P1..P4 prefabs IN PLACE: same asset GUIDs, same root components (CapsuleCollider, ElfLook, anything
// Game Dev added), Golden Hat + Coal Smudge kept. Only the visual children change; the new model is scaled uniformly to
// the old visual height so colliders, nameplates and camera heights stay right. ElfGesture finds "Arm R"/"Arm L".
//   unity command script run --file AgentScripts/Elves.cs --entry Elves.Swap
// Jam bug (fixed here): the swap reset the FBX root's +90 X import rotation to identity, laying the elf on its back
// (0.28 m tall), so it was scaled ~5x. The root rotation is now kept, heights come from each mesh's own bounds through
// its transform, and an elf whose new height is outside 0.9-2.0 m is aborted instead of saved.
public static class Elves
{
    const float MinNew = 0.9f, MaxNew = 2.0f;   // a new model outside this is a bad import: abort that elf

    public static string Swap()
    {
        var log = new List<string>();
        for (int n = 1; n <= 4; n++)
        {
            string modelPath = $"Assets/Art/Models/Modeler/Elf_P{n}.fbx", prefabPath = $"Assets/Art/Prefabs/Elf_P{n}.prefab";
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (!imp) { log.Add($"P{n}: missing {modelPath}"); continue; }
            imp.globalScale = 1f; imp.useFileScale = true; imp.bakeAxisConversion = true;
            imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.addCollider = false;
            imp.SaveAndReimport();
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);   // M_<hex> -> the project's palette materials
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

                Physics.SyncTransforms();
                var oldBox = VisualBounds(root, golden, coal, null);
                var oldHead = PartBounds(root, "Head", golden, coal);
                float oldH = oldBox.max.y - root.transform.position.y;

                var keep = new List<GameObject>();
                for (int i = 0; i < root.transform.childCount; i++) keep.Add(root.transform.GetChild(i).gameObject);
                // Re-running on an already-swapped prefab: keep its scale (re-measuring the new elf would drift, e.g. P4's short jester hat).
                var prevVis = root.transform.Find("Visual");
                float kPrev = prevVis && model.transform.localScale.x > 0f ? prevVis.localScale.x / model.transform.localScale.x : 0f;
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                vis.name = "Visual";
                // Keep the FBX root's own import rotation (Blender's empty root comes in at +90 X). Resetting it to identity
                // laid the elf on its back (0.28 m tall), which is what scaled the jam swap ~5x.
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = model.transform.localRotation; vis.transform.localScale = model.transform.localScale;
                Physics.SyncTransforms();
                float newH = VisualBounds(vis, null, null, null).max.y - root.transform.position.y;
                if (newH < MinNew || newH > MaxNew)
                {
                    log.Add($"P{n}: ABORTED, new model measures {newH:0.00} m (expected ~1.30); prefab not saved");
                    continue;   // finally unloads without saving
                }
                foreach (var c in keep) if (c != golden && c != coal) Object.DestroyImmediate(c);
                PrefabUtility.UnpackPrefabInstance(vis, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                // Same body size for all four: the jester (P4) is shorter only because its prongs go sideways.
                float k = kPrev > 0f ? kPrev : oldH > 0.5f ? oldH / Mathf.Max(newH, 1.30f) : 1f;
                vis.transform.localScale = model.transform.localScale * k;
                foreach (var col in vis.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

                Transform hat = null, armR = null, armL = null, nose = null, head = null, body = null;
                foreach (var t in vis.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Elf_Hat") hat = t;
                    if (t.name == "Arm R") armR = t;
                    if (t.name == "Arm L") armL = t;
                    if (t.name == "Elf_Nose") nose = t;
                    if (t.name == "Elf_Head") head = t;
                    if (t.name == "Elf_Body") body = t;
                }
                bool flipped = false;   // the face must point at +Z like the old elves
                if (nose && head && MeshBounds(nose).center.z < MeshBounds(head).center.z)
                {
                    vis.transform.localRotation = Quaternion.Euler(0, 180, 0) * vis.transform.localRotation; flipped = true;
                }

                // Golden Hat sits where the elf's own hat sits, sized to the new head.
                if (golden && hat)
                {
                    golden.transform.position = hat.position;
                    if (head && oldHead.size.x > 0.1f) golden.transform.localScale *= MeshBounds(head).size.x / oldHead.size.x;
                }
                // Coal Smudge: soot on the new cheek, forehead and tummy; smoke puffs above the head.
                if (coal && head && body) FitCoal(coal.transform, MeshBounds(head), MeshBounds(body));

                look.Wire(golden, coal, hat ? new[] { hat.gameObject } : new GameObject[0]);
                if (golden) golden.SetActive(false);
                if (coal) coal.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                log.Add($"P{n}: swapped (old {oldH:0.00} m, new {newH:0.00} m, scale {k:0.00}, hat {(hat ? "ok" : "MISSING")}, Arm R {(armR ? "ok" : "MISSING")}, Arm L {(armL ? "ok" : "MISSING")}, face {(nose && head ? (flipped ? "turned 180" : "ok") : "SKIPPED")}, tris {Tris(vis)})");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }

    // Coal Elf soot: three big near-black smudges on both cheeks and the forehead, sitting on the head's surface and
    // facing out, so the loser reads from the podium camera. Smoke puffs float above the head.
    static void FitCoal(Transform coal, Bounds head, Bounds body)
    {
        var soot = SootMaterial();
        var spots = new[] { new Vector2(0.52f, -0.22f), new Vector2(-0.55f, -0.18f), new Vector2(0.1f, 0.24f) };   // (x, y) on the face, in head half-extents
        int s = 0, m = 0;
        foreach (Transform c in coal)
        {
            if (c.name == "Soot")
            {
                if (s >= spots.Length) { c.gameObject.SetActive(false); s++; continue; }
                var q = spots[s++];
                var e = head.extents;
                float zz = Mathf.Sqrt(Mathf.Max(0.05f, 1f - q.x * q.x - q.y * q.y));   // on the head ellipsoid's front
                var n = new Vector3(q.x / e.x, q.y / e.y, zz / e.z).normalized;          // ellipsoid normal there
                c.position = head.center + new Vector3(q.x * e.x, q.y * e.y, zz * e.z) - n * 0.004f;
                c.rotation = Quaternion.LookRotation(n) * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, s * 70f, 0f);
                float d = s == 3 ? 0.11f : 0.13f;                                         // forehead a touch smaller
                var mf = c.GetComponent<MeshFilter>();
                var size = mf && mf.sharedMesh ? mf.sharedMesh.bounds.size : Vector3.one * 0.09f;
                c.localScale = new Vector3(d / Mathf.Max(size.x, 1e-3f), 0.012f / Mathf.Max(size.y, 1e-3f), d * 0.8f / Mathf.Max(size.z, 1e-3f));
                c.gameObject.SetActive(true);
                var r = c.GetComponent<MeshRenderer>(); if (r && soot) r.sharedMaterial = soot;
            }
            else if (c.name == "Smoke")
            {
                c.position = new Vector3(head.center.x + head.extents.x * 0.4f + m * 0.04f, head.max.y + 0.25f + m * 0.11f, head.center.z - 0.05f);
                m++;
            }
        }
    }

    // Near-black soot (~85% dark), its own material so the shared M_<hex> palette materials stay untouched.
    static Material SootMaterial()
    {
        const string path = "Assets/Art/Materials/M_Soot.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_383845.mat");
        mat = src ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.15f, 0.15f, 0.17f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // World bounds of every MeshRenderer under `under`, from mesh bounds (Renderer.bounds is stale in prefab contents).
    static Bounds VisualBounds(GameObject under, GameObject skipA, GameObject skipB, string onlyName)
    {
        bool any = false; var b = new Bounds();
        foreach (var r in under.GetComponentsInChildren<MeshRenderer>(true))
        {
            if ((skipA && r.transform.IsChildOf(skipA.transform)) || (skipB && r.transform.IsChildOf(skipB.transform))) continue;
            if (onlyName != null && r.name != onlyName) continue;
            var mb = MeshBounds(r.transform);
            if (mb.size == Vector3.zero) continue;
            if (any) b.Encapsulate(mb); else { b = mb; any = true; }
        }
        return b;
    }

    static Bounds PartBounds(GameObject root, string name, GameObject skipA, GameObject skipB) => VisualBounds(root, skipA, skipB, name);

    static Bounds MeshBounds(Transform t)
    {
        var f = t.GetComponent<MeshFilter>();
        if (!f || !f.sharedMesh) return new Bounds(t.position, Vector3.zero);
        var lb = f.sharedMesh.bounds; var m = t.localToWorldMatrix;
        var b = new Bounds(m.MultiplyPoint3x4(lb.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            b.Encapsulate(m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
        return b;
    }

    static int Tris(GameObject g)
    {
        int t = 0;
        foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) t += f.sharedMesh.triangles.Length / 3;
        return t;
    }
}
