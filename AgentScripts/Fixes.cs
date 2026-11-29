using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// User play-test fixes, 19:05.
public static class Fixes
{
    // "Tape glows super bright when applied": no emission on M_Tape, so bloom ignores it.
    public static string Tape()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_Tape.mat");
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
        return "M_Tape emission off";
    }

    // "Giant christmas tree in the main area": the Modeler's tree, stretched to the 7.2 m hall, replacing the 3.3 m one.
    public static string GiantTree()
    {
        var old = GameObject.Find("LVL_GiantTree"); if (old) Object.DestroyImmediate(old);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Modeler/ChristmasTree.fbx");
        var go = (GameObject)Object.Instantiate(src);
        go.name = "LVL_GiantTree";
        go.transform.SetPositionAndRotation(new Vector3(0f, 0f, 0.15f), src.transform.rotation);
        go.transform.localScale = Vector3.Scale(src.transform.localScale, new Vector3(2.1f, 2.1f, 2.6f));   // FBX root: z is up before the import rotation
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var env = GameObject.Find("Env_Workshop");
        int hidden = 0;
        if (env) foreach (var t in env.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Big Tree") && t.GetComponent<Renderer>()) { t.GetComponent<Renderer>().enabled = false; hidden++; }
        var b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        go.transform.position += Vector3.up * (0f - b.min.y);   // sit the pot on the floor whatever the model's pivot
        b.center += Vector3.up * (0f - b.min.y);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
        return $"bottom now {b.min.y:0.00}; giant tree {b.size.y:0.0} m tall, {b.size.x:0.0} m wide; old tree renderers hidden {hidden}";
    }

    public static string UndoGiantTree()
    {
        var old = GameObject.Find("LVL_GiantTree"); if (old) Object.DestroyImmediate(old);
        int shown = 0;
        var env = GameObject.Find("Env_Workshop");
        if (env) foreach (var r in env.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Big Tree") && !r.enabled) { r.enabled = true; shown++; }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
        return $"giant tree removed, original tree renderers back {shown}";
    }
}
