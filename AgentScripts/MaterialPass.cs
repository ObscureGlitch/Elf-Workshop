using UnityEditor;
using UnityEngine;

// Breaks the "everything is the same smooth plastic" look: each material family gets its own finish.
//   unity command script run --file AgentScripts/MaterialPass.cs --entry MaterialPass.Run
public static class MaterialPass
{
    // hex -> (smoothness, metallic). Felt/plush/paper matte, toy plastic glossy, tin a little metal, skin soft.
    static readonly (string hex, float smooth, float metal, string why)[] Finishes =
    {
        ("2E7D3E", 0.05f, 0f, "elf felt / tree"),
        ("EBCB9F", 0.04f, 0f, "felt trim, fluffy cuffs"),
        ("F7F2EA", 0.03f, 0f, "Santa's fur"),
        ("6B3E26", 0.30f, 0f, "leather mittens, boots, belt"),
        ("D08F4E", 0.04f, 0f, "teddy plush"),
        ("F4C8A4", 0.22f, 0f, "skin"),
        ("9C6644", 0.22f, 0f, "skin"),
        ("E8907A", 0.25f, 0f, "nose"),
        ("FFE15A", 0.55f, 0f, "toy plastic"),
        ("D2393D", 0.50f, 0f, "toy plastic, red parts"),
        ("9FB4C2", 0.62f, 0.45f, "tin robot / rocket / machine"),
        ("4A5A7A", 0.45f, 0.35f, "iron lanterns"),
        ("F1E3C8", 0.08f, 0f, "cream paint / paper"),
    };

    public static string Run()
    {
        int n = 0;
        foreach (var (hex, smooth, metal, _) in Finishes)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/M_{hex}.mat");
            if (!m) continue;
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            n++;
        }
        AssetDatabase.SaveAssets();
        return $"{n} materials tuned";
    }
}
