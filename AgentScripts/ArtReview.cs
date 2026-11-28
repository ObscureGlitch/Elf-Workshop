using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Renders the art prefabs in an isolated preview scene. Touches no open scene.
//   Render   -> Screenshots/art_review.png   (top-down game-camera angle, all prefabs, confetti, paper)
//   EyeLevel -> Screenshots/eye_level.png    (first person at 1 m eye height: bench, toys, elves, paper-spray view-model)
public static class ArtReview
{
    // Proposed first-person toy size (0.5 = half the top-down size). Render-only until Game Dev adopts it.
    const float ToyScale = 0.5f;

    public static string Render() => Shoot("Screenshots/art_review.png", 32f, Quaternion.Euler(55f, 0f, 0f), new Vector3(0, 0.3f, 0), 13f, (scene, cam) =>
    {
        Floor(scene, new Vector3(12, 0.5f, 8), Vector3.zero);
        for (int i = 0; i < 4; i++) Spawn(scene, $"Elf_P{i + 1}", new Vector3(-3f + i * 2f, 0, 1.5f));
        string[] toys = { "Toy_BlockTower", "Toy_Train", "Toy_Teddy", "Toy_Rocket", "Toy_Robot" };
        for (int i = 0; i < toys.Length; i++) Spawn(scene, toys[i], new Vector3(-3.6f + i * 1.8f, 0, -1f));

        var fxSrc = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/Art/Prefabs/FX_Confetti.prefab");
        if (fxSrc)
        {
            var fx = Add(scene, Object.Instantiate(fxSrc.gameObject)).GetComponent<ParticleSystem>();
            fx.transform.position = new Vector3(0, 0.5f, -1f);
            fx.Simulate(0.45f, true, true);
        }

        var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_GiftPaper.mat");
        var rng = new System.Random(1);
        for (int i = 0; i < 6; i++)
        {
            var s = Add(scene, GameObject.CreatePrimitive(PrimitiveType.Cube));
            float size = 0.18f + (float)rng.NextDouble() * 0.12f;
            s.transform.localScale = new Vector3(size, 0.01f, size);
            s.transform.position = new Vector3(-1f + i * 0.4f, 0.01f + i * 0.002f, -2.4f + (float)rng.NextDouble() * 0.3f);
            s.transform.rotation = Quaternion.Euler(0, rng.Next(360), 0);
            s.GetComponent<Renderer>().sharedMaterial = paper;
        }
    });

    public static string EyeLevel() => Shoot("Screenshots/eye_level.png", 70f, Quaternion.Euler(14f, 0f, 0f), new Vector3(0, 1.0f, 0), 0f, (scene, cam) =>
    {
        Floor(scene, new Vector3(10, 0.5f, 10), new Vector3(0, 0, 3));
        Box(scene, "M_F1E3C8", new Vector3(10, 3f, 0.3f), new Vector3(0, 1.5f, 5f));
        // Bench at 0.6 m, sized for ~1.3 m elves (the old 0.9 m bench was eye height).
        Box(scene, "M_F1E3C8", new Vector3(3.2f, 0.6f, 1.0f), new Vector3(0, 0.3f, 1.3f));
        Box(scene, "M_7A4E32", new Vector3(3.3f, 0.05f, 1.1f), new Vector3(0, 0.625f, 1.3f)); // walnut bench top

        string[] toys = { "Toy_BlockTower", "Toy_Train", "Toy_Teddy", "Toy_Rocket", "Toy_Robot" };
        for (int i = 0; i < toys.Length; i++) Spawn(scene, toys[i], new Vector3(-1.2f + i * 0.6f, 0.65f, 1.25f)).transform.localScale = Vector3.one * ToyScale;
        for (int i = 0; i < 4; i++) Spawn(scene, $"Elf_P{i + 1}", new Vector3(-2.1f + i * 1.4f, 0, 2.6f));

        var vm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/VM_PaperSpray.prefab");
        if (vm)
        {
            var v = (GameObject)PrefabUtility.InstantiatePrefab(vm);
            v.transform.SetParent(cam.transform, false);
        }
    });

    // ---------- helpers ----------

    static GameObject Add(Scene scene, GameObject go) { SceneManager.MoveGameObjectToScene(go, scene); return go; }

    static GameObject Spawn(Scene scene, string prefab, Vector3 at)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{prefab}.prefab");
        var go = Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(src));
        go.transform.position = at;
        go.transform.rotation = Quaternion.Euler(0, 180, 0); // face the camera
        return go;
    }

    static GameObject Box(Scene scene, string mat, Vector3 size, Vector3 at)
    {
        var b = Add(scene, GameObject.CreatePrimitive(PrimitiveType.Cube));
        b.transform.localScale = size;
        b.transform.position = at;
        b.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/{mat}.mat");
        return b;
    }

    static void Floor(Scene scene, Vector3 size, Vector3 center) =>
        Box(scene, "M_7A4E32", size, center + new Vector3(0, -size.y / 2f, 0));

    static string Shoot(string outPath, float fov, Quaternion camRot, Vector3 lookAt, float distance, System.Action<Scene, Camera> build)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var light = Add(scene, new GameObject("Key")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Palette.KeyLight; light.intensity = 1.3f; light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            var fill = Add(scene, new GameObject("Fill")).AddComponent<Light>(); // stands in for ambient, which preview scenes lack
            fill.type = LightType.Directional;
            fill.color = Palette.AmbientSky; fill.intensity = 0.5f; fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(60f, 150f, 0f);

            var cam = Add(scene, new GameObject("Cam")).AddComponent<Camera>();
            cam.scene = scene;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Backdrop;
            cam.transform.rotation = camRot;
            cam.transform.position = lookAt - cam.transform.forward * distance;

            build(scene, cam);

            var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);

            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return outPath;
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
