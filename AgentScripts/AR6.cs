using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;

// AR6 global wins (vault/Design/Art-Pass-Fuller.md): normal-map importers for T_*_N, SSAO on both URP renderers.
// Run order on a Game art Editor turn:  AR6.Setup -> MaterialPass.Run -> Festive.ApplyV2 (Workshop open) -> HubDress.Build
public static class AR6
{
    public static string Setup()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("T_ t:Texture2D", new[] { "Assets/Art/Textures" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith("_N.png")) continue;
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.textureType == TextureImporterType.NormalMap) continue;
            ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); n++;
        }
        foreach (var name in new[] { "T_WallStripe", "T_WallHolly" })   // RGB wallpapers: colour textures, not tint masks
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"Assets/Art/Textures/{name}.png");
            if (ti && !ti.sRGBTexture) { ti.sRGBTexture = true; ti.SaveAndReimport(); }
        }

        int added = 0;
        foreach (var rp in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
        {
            var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rp);
            if (!data || data.rendererFeatures.Any(f => f is ScreenSpaceAmbientOcclusion)) continue;
            var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ssao, data);
            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures"); var map = so.FindProperty("m_RendererFeatureMap");
            list.InsertArrayElementAtIndex(list.arraySize); list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ssao;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long id);
            map.InsertArrayElementAtIndex(map.arraySize); map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            var s = new SerializedObject(ssao).FindProperty("m_Settings");   // soft contact shadows: corners, under furniture and shelves
            void F(string p, float v) { var q = s.FindPropertyRelative(p); if (q != null) q.floatValue = v; }
            F("Intensity", 0.5f); F("Radius", 0.25f); F("DirectLightingStrength", 0.25f);   // 0.8 / 0.3 smudged the kitchen floor
            var ds = s.FindPropertyRelative("Downsample"); if (ds != null) ds.boolValue = rp.Contains("Mobile");
            s.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ssao); EditorUtility.SetDirty(data); added++;
        }
        AssetDatabase.SaveAssets();
        return $"normal maps {n}, SSAO added to {added} renderers";
    }
}
