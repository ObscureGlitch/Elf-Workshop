using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Finds what sits between the title/finale (overview) camera and the room: a 9x5 grid of rays from every camera in
// Workshop.unity; reports the first hit per camera (renderers by bounds, since decor has no colliders).
//   unity command script run --file AgentScripts/CamBlock.cs --entry CamBlock.Find
public static class CamBlock
{
    public static string Find()
    {
        if (!GameObject.Find("Env_Workshop")) EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity", OpenSceneMode.Single);
        var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
        var s = "";
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            var hits = new Dictionary<string, int>();
            for (int i = 0; i < 9; i++)
                for (int j = 0; j < 5; j++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3((i + 0.5f) / 9f, (j + 0.5f) / 5f, 0));
                    Renderer best = null; float bd = float.MaxValue;
                    foreach (var r in rs)
                        if (r.bounds.IntersectRay(ray, out float d) && d > cam.nearClipPlane && d < bd && d < 6f) { bd = d; best = r; }
                    if (best) { var k = Path(best.transform) + $" ({bd:F1} m)"; hits[k] = hits.TryGetValue(k, out var c) ? c + 1 : 1; }
                }
            s += $"\n{cam.name} @ {cam.transform.position:F1} rot {cam.transform.eulerAngles:F0} fov {cam.fieldOfView:F0}: "
               + string.Join("; ", hits.OrderByDescending(h => h.Value).Take(4).Select(h => $"{h.Value}x {h.Key}"));
        }
        return s;
    }

    static string Path(Transform t) { var p = t.name; for (var q = t.parent; q; q = q.parent) p = q.name + "/" + p; return p; }
}
