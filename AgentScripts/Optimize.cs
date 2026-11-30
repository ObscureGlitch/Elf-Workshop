using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// WebGL pass on the open scene: everything under Env_Workshop that doesn't move is static (static batching),
// decor MeshColliders become boxes, and a cost report. GPU instancing is skipped on purpose: URP's SRP Batcher
// is on, and it ignores instancing for SRP-compatible Lit materials; static batching is the win here.
//   unity command script run --file AgentScripts/Optimize.cs --entry Optimize.Run
public static class Optimize
{
    public static string Run()
    {
        var env = GameObject.Find("Env_Workshop");
        if (!env) return "no Env_Workshop in scene";
        int madeStatic = 0, boxed = 0;
        foreach (var r in env.GetComponentsInChildren<Renderer>(true))
        {
            if (r.GetComponentInParent<ElfWorkshop.BeltScroll>() || r.GetComponentInParent<ElfWorkshop.SirenLight>()) continue;   // these move/animate
            bool lantern = false; for (var t = r.transform; t; t = t.parent) if (t.name.StartsWith("Lantern ")) lantern = true;
            if (lantern) continue;   // hero lanterns swing
            if (!r.gameObject.isStatic) { r.gameObject.isStatic = true; madeStatic++; }
        }
        foreach (var mc in env.GetComponentsInChildren<MeshCollider>(true))
        {
            var b = mc.sharedMesh ? mc.sharedMesh.bounds : new Bounds();
            var bc = mc.gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
            Object.DestroyImmediate(mc); boxed++;
        }
        var rs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        long tris = rs.Where(f => f.sharedMesh && f.GetComponent<Renderer>() && f.GetComponent<Renderer>().enabled).Sum(f => (long)f.sharedMesh.triangles.Length / 3);
        int casters = env.GetComponentsInChildren<Renderer>(true).Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
        int lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.type != LightType.Directional);
        int mats = env.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().Count();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return $"made static {madeStatic}, mesh->box colliders {boxed} | scene tris {tris}, env renderers {env.GetComponentsInChildren<Renderer>(true).Length}, shadow casters {casters}, env materials {mats}, point lights {lights}";
    }
}
