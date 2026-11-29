using System.Linq;
using System.Text;
using UnityEngine;

// Read-only: for each MAT_01..18, list renderers (not floors/walls/ceilings) whose bounds reach into a 0.5 m box
// around and above the spot, i.e. decor that could hide a part spawned there. Merged Env meshes are huge, so they
// are only reported when they are small pieces; LVL_* roots are listed by object name so they can be moved.
//   unity command script run --file AgentScripts/MatCheck.cs --entry MatCheck.Run
public static class MatCheck
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        for (int i = 1; i <= 18; i++)
        {
            var mat = GameObject.Find($"MAT_{i:00}");
            if (!mat) { sb.AppendLine($"MAT_{i:00}: MISSING"); continue; }
            var p = mat.transform.position;
            var box = new Bounds(p + Vector3.up * 0.25f, new Vector3(1.0f, 0.7f, 1.0f));
            var hits = rs.Where(r => r.bounds.Intersects(box) && r.bounds.size.magnitude < 6f   // skip whole-room merged meshes
                                     && !r.name.Contains("Floor") && !r.name.Contains("Wall") && !r.name.Contains("Plank") && !r.name.Contains("Tile"))
                         .Select(r => $"{r.transform.root.name}/{r.name}").Distinct().ToArray();
            sb.AppendLine($"MAT_{i:00} {p}: {(hits.Length == 0 ? "clear" : string.Join(", ", hits))}");
        }
        return sb.ToString();
    }
}
