using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renders every art prefab plus some gift paper in an isolated preview scene, from the game camera angle.
// Touches no open scene. Output: Screenshots/art_review.png
public static class ArtReview
{
    public static string Render()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject Add(GameObject go) { UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene); return go; }
            GameObject Spawn(string prefab, Vector3 at)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{prefab}.prefab");
                var go = Add((GameObject)PrefabUtility.InstantiatePrefab(src));
                go.transform.position = at;
                go.transform.rotation = Quaternion.Euler(0, 180, 0); // face the camera
                return go;
            }

            var floor = Add(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.transform.localScale = new Vector3(12, 0.5f, 8);
            floor.transform.position = new Vector3(0, -0.25f, 0);
            floor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_7A4E32.mat");

            for (int i = 0; i < 4; i++) Spawn($"Elf_P{i + 1}", new Vector3(-3f + i * 2f, 0, 1.5f));
            string[] toys = { "Toy_BlockTower", "Toy_Train", "Toy_Teddy", "Toy_Rocket", "Toy_Robot" };
            for (int i = 0; i < toys.Length; i++) Spawn(toys[i], new Vector3(-3.6f + i * 1.8f, 0, -1f));

            // Confetti frozen mid-burst above the teddy.
            var fxSrc = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/Art/Prefabs/FX_Confetti.prefab");
            if (fxSrc)
            {
                var fx = Add(Object.Instantiate(fxSrc.gameObject)).GetComponent<ParticleSystem>();
                fx.transform.position = new Vector3(0, 0.5f, -1f);
                fx.Simulate(0.45f, true, true);
            }

            // A few loose sheets so we can judge the paper at game distance.
            var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_GiftPaper.mat");
            var rng = new System.Random(1);
            for (int i = 0; i < 6; i++)
            {
                var s = Add(GameObject.CreatePrimitive(PrimitiveType.Cube));
                float size = 0.18f + (float)rng.NextDouble() * 0.12f;
                s.transform.localScale = new Vector3(size, 0.01f, size);
                s.transform.position = new Vector3(-1f + i * 0.4f, 0.01f + i * 0.002f, -2.4f + (float)rng.NextDouble() * 0.3f);
                s.transform.rotation = Quaternion.Euler(0, rng.Next(360), 0);
                s.GetComponent<Renderer>().sharedMaterial = paper;
            }

            var light = Add(new GameObject("Key")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Palette.KeyLight; light.intensity = 1.3f; light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            var fill = Add(new GameObject("Fill")).AddComponent<Light>(); // stands in for the scene's ambient, which preview scenes lack
            fill.type = LightType.Directional;
            fill.color = Palette.AmbientSky; fill.intensity = 0.5f; fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(60f, 150f, 0f);

            var cam = Add(new GameObject("Cam")).AddComponent<Camera>();
            cam.scene = scene;
            cam.fieldOfView = 32f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Backdrop;
            cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
            cam.transform.position = new Vector3(0, 0.3f, 0) - cam.transform.forward * 13f;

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
            File.WriteAllBytes("Screenshots/art_review.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return "Screenshots/art_review.png";
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
