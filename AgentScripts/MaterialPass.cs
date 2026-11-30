using UnityEditor;
using UnityEngine;

// ART_DIRECTION v2 §4: two material families, felt and painted, each with its own response (no single plastic shine).
// Applies to EVERY palette material in Assets/Art/Materials. Felt hexes are listed; everything else is painted.
//   unity command script run --file AgentScripts/MaterialPass.cs --entry MaterialPass.Run
public static class MaterialPass
{
    // Felt and fabric colours (matte, smoothness 0.05). Skin and leather get their own values.
    static readonly string[] Felt = { "2E7D3E", "EBCB9F", "F7F2EA", "D08F4E", "B8463F", "2E6A8E", "B08A5A", "1F4A3A" };
    static readonly (string hex, float smooth, float metal)[] Special =
    {
        ("F4C8A4", 0.22f, 0f), ("9C6644", 0.22f, 0f), ("E8907A", 0.25f, 0f),   // skin, nose
        ("6B3E26", 0.30f, 0f),                                                // leather mittens, boots, belt
        ("9FB4C2", 0.60f, 0.6f), ("C87533", 0.65f, 0.7f),                      // tin, copper
        ("4A5A7A", 0.45f, 0.35f),                                             // iron
        ("F5C542", 0.70f, 1.0f),                                              // gold
    };

    public static string Run()
    {
        int felt = 0, painted = 0, lacquer = 0, special = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith("MT_"))   // textured: MT_<tex>_<hex>
            {
                var tm = AssetDatabase.LoadAssetAtPath<Material>(path);
                string tex = name.Split('_')[1];
                tm.SetFloat("_Smoothness", tex is "Wood" or "Planks" ? 0.30f : tex is "Stone" or "Tiles" ? 0.15f : tex == "Plaster" ? 0.12f : 0.05f);
                tm.SetFloat("_Metallic", 0f);
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/T_{tex}_N.png");   // AR6: less flat
                if (nrm) { tm.SetTexture("_BumpMap", nrm); tm.SetFloat("_BumpScale", tex == "Plaster" ? 0.4f : 0.7f); tm.EnableKeyword("_NORMALMAP"); }
                EditorUtility.SetDirty(tm); painted++;
                continue;
            }
            if (!name.StartsWith("M_") || name.StartsWith("M_Glow_") || name is "M_Tape" or "M_Ghost" or "M_Beam" or "M_FX" or "M_Snowflake" or "M_GiftPaper") continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m || !m.HasProperty("_Smoothness")) continue;
            if (name.Length < 8 || !System.Text.RegularExpressions.Regex.IsMatch(name.Substring(2, 6), "^[0-9A-Fa-f]{6}$")) continue;   // named materials (M_Soot...) keep their own finish
            string hex = name.Substring(2, 6);
            bool gloss = name.EndsWith("_Gloss");
            float s = 0.30f, metal = 0f;   // painted wood / paper default
            int sp = System.Array.FindIndex(Special, x => x.hex == hex);
            if (sp >= 0) { s = Special[sp].smooth; metal = Special[sp].metal; special++; }
            else if (System.Array.IndexOf(Felt, hex) >= 0 && !gloss) { s = 0.05f; felt++; }
            else if (gloss) { s = 0.55f; lacquer++; }   // toy lacquer, baubles
            else painted++;
            m.SetFloat("_Smoothness", s);
            m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
        return $"felt {felt}, painted {painted}, lacquer {lacquer}, special {special}";
    }
}
