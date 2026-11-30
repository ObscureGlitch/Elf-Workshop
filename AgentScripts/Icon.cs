using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;

// Game icon + itch cover from the real scene: a temporary Elf_P1 hugging a red gift in front of the hall tree, a warm key
// light, two passes per shot (full scene, then only the hero on magenta for a mask). Tools/make_icon.py composites them
// (blurred bokeh background, sharp hero, candy-cane rim, logo). Temp objects are destroyed; the scene is never saved.
//   unity command script run --file AgentScripts/Icon.cs --entry Icon.Shoot
public static class Icon
{
    const int Hero = 30;   // temp layer for the mask pass

    public static string Shoot()
    {
        var elfSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Elf_P1.prefab");
        var giftSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Gift_Spare_Red.prefab");
        var tape = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_Tape.mat");
        var root = new GameObject("IconTemp");
        try
        {
            var elf = (GameObject)Object.Instantiate(elfSrc, new Vector3(0f, 0f, -1.7f), Quaternion.Euler(0, 180, 0), root.transform);
            var eb = Bounds(elf);
            var gift = (GameObject)Object.Instantiate(giftSrc, root.transform);
            float gs = 0.44f / Mathf.Max(0.01f, Bounds(gift).size.x);   // gift about 0.5 m wide: a big hug-sized box
            gift.transform.localScale *= gs;
            gift.transform.SetPositionAndRotation(new Vector3(0.02f, eb.min.y + eb.size.y * 0.13f, -1.98f), Quaternion.Euler(4, 18, -6));
            var gb = Bounds(gift);
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);   // a crooked tape strip across the front
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            strip.transform.SetParent(root.transform);
            strip.transform.position = new Vector3(gb.center.x, gb.center.y + gb.size.y * 0.1f, gb.min.z - 0.005f);
            strip.transform.rotation = Quaternion.Euler(0, 18, 14);
            strip.transform.localScale = new Vector3(gb.size.x * 0.9f, 0.06f, 0.01f);
            strip.GetComponent<Renderer>().sharedMaterial = tape;
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Hero;

            var key = new GameObject("IconKey").AddComponent<Light>();
            key.transform.SetParent(root.transform);
            key.type = LightType.Point; key.color = new Color(1f, 0.86f, 0.68f); key.intensity = 2.2f; key.range = 4f; key.shadows = LightShadows.None;
            key.transform.position = new Vector3(-0.8f, 1.6f, -3.0f);
            var rim = new GameObject("IconRim").AddComponent<Light>();
            rim.transform.SetParent(root.transform);
            rim.type = LightType.Point; rim.color = new Color(1f, 0.75f, 0.45f); rim.intensity = 2.5f; rim.range = 3f; rim.shadows = LightShadows.None;
            rim.transform.position = new Vector3(0.7f, 1.7f, -1.2f);

            var head = new Vector3(0f, eb.min.y + eb.size.y * 0.55f, -1.8f);
            Pass("icon", head + new Vector3(0.12f, 0.0f, -1.9f), head + Vector3.down * 0.05f, 40f, 1024, 1024);
            Pass("cover", head + new Vector3(0.3f, 0.2f, -3.1f), head + new Vector3(0.75f, 0.0f, 0f), 42f, 1260, 1000);   // elf on the left third, room for the logo on the right
            return $"icon + cover passes written (elf height {eb.size.y:0.00} m)";
        }
        finally { Object.DestroyImmediate(root); }
    }

    static void Pass(string name, Vector3 pos, Vector3 look, float fov, int w, int h)
    {
        Render($"Screenshots/_{name}_full.png", pos, look, fov, w, h, ~0, false);
        Render($"Screenshots/_{name}_mask.png", pos, look, fov, w, h, 1 << Hero, true);
    }

    static void Render(string path, Vector3 pos, Vector3 look, float fov, int w, int h, int mask, bool maskPass)
    {
        var go = new GameObject("IconCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.cullingMask = mask;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = !maskPass; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (maskPass) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta; }
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }

    static Bounds Bounds(GameObject g)
    {
        var b = new Bounds(g.transform.position, Vector3.zero);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
        return b;
    }
}
