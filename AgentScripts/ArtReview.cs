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

        var fxSrc = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/Art/Resources/FX/FX_Confetti.prefab");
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


    // itch cover, rendered at 2x (1260x1000) for supersampling; Tools/make_cover.py downsizes it to 630x500 and adds the logo.
    public static string Cover() => Shoot("Screenshots/cover_raw.png", 34f, Quaternion.Euler(24f, -18f, 0f), new Vector3(0.05f, 0.75f, 2.0f), 4.6f, (scene, cam) =>
    {
        Floor(scene, new Vector3(14, 0.5f, 12), new Vector3(0, 0, -0.4f));
        var env = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Env_Workshop.prefab");
        if (env) Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(env));

        var teddy = Spawn(scene, "Toy_Teddy", new Vector3(0.1f, 0.6f, 1.5f));
        teddy.transform.rotation = Quaternion.Euler(0, 200, 0);
        WrapSome(scene, teddy.transform, 40);
        Spawn(scene, "Toy_Rocket", new Vector3(-0.8f, 0.6f, 1.6f)).transform.localScale = Vector3.one * 0.6f;
        Spawn(scene, "Toy_BlockTower", new Vector3(0.95f, 0.6f, 1.35f)).transform.localScale = Vector3.one * 0.6f;

        var p1 = Spawn(scene, "Elf_P1", new Vector3(-1.55f, 0, 1.9f)); p1.transform.rotation = Quaternion.Euler(0, 160, 0);
        var p2 = Spawn(scene, "Elf_P2", new Vector3(1.45f, 0, 1.95f));   p2.transform.rotation = Quaternion.Euler(0, 205, 0);
        var p3 = Spawn(scene, "Elf_P3", new Vector3(-0.55f, 0, 2.75f));   p3.transform.rotation = Quaternion.Euler(0, 165, 0);
        var p4 = Spawn(scene, "Elf_P4", new Vector3(0.65f, 0, 2.8f));    p4.transform.rotation = Quaternion.Euler(0, 200, 0);

        var fxSrc = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/Art/Resources/FX/FX_Confetti.prefab");
        if (fxSrc)
        {
            var fx = Add(scene, Object.Instantiate(fxSrc.gameObject)).GetComponent<ParticleSystem>();
            fx.transform.position = new Vector3(0.1f, 1.1f, 1.5f);
            fx.Simulate(0.25f, true, true);
        }
    }, 1260, 1000);

    // Sticks gift-paper sheets onto a toy's colliders so it looks half wrapped (the real game does this with physics).
    static void WrapSome(Scene scene, Transform toy, int count)
    {
        var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_GiftPaper.mat");
        var cols = toy.GetComponentsInChildren<Collider>();
        Physics.SyncTransforms();
        var rng = new System.Random(5);
        var center = toy.position + Vector3.up * 0.45f;
        for (int i = 0; i < count; i++)
        {
            // Aim from a random point around the toy toward its middle, keep the hit on the nearest collider.
            var dir = new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 1.4f - 0.4f, (float)rng.NextDouble() * 2 - 1).normalized;
            var from = center + dir * 2f;
            Vector3 best = Vector3.zero, normal = Vector3.up; float bestD = float.MaxValue;
            foreach (var c in cols)
            {
                var p = c.ClosestPoint(from);
                float d = (p - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; normal = (from - p).normalized; }
            }
            var s = Add(scene, GameObject.CreatePrimitive(PrimitiveType.Cube));
            float size = 0.12f + (float)rng.NextDouble() * 0.07f;
            s.transform.localScale = new Vector3(size, 0.01f, size);
            s.transform.position = best + normal * 0.006f;
            s.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, rng.Next(360), 0);
            s.GetComponent<Renderer>().sharedMaterial = paper;
        }
    }


    // UI review: the online screens over a dim workshop backdrop, at 1920x1080 like the HUD's CanvasScaler.
    public static string UiTitle() => UiShot("Screenshots/ui_title.png", "UI_TitleMenu");
    public static string UiShop() => UiShot("Screenshots/ui_shop.png", "UI_Shop");
    public static string UiCancelled() => UiShot("Screenshots/ui_cancelled.png", "UI_Cancelled");
    public static string UiHud() => UiShot("Screenshots/ui_hud.png", "UI_QuotaBar", "UI_Inventory", "UI_AwardCard");
    public static string UiLobby() => UiShot("Screenshots/ui_lobby.png", "UI_Lobby", "UI_MiniScoreboard", "UI_Waiting", "UI_Mood_Tidy", "UI_Mood_Weird", "UI_Mood_Rush", "UI_Mood_Fragile");

    static string UiShot(string outPath, params string[] prefabs) => Shoot(outPath, 60f, Quaternion.identity, new Vector3(0, 1f, 0), 3f, (scene, cam) =>
    {
        Floor(scene, new Vector3(14, 0.5f, 12), Vector3.zero);
        var env = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Env_Workshop.prefab");
        if (env) Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(env));
        cam.transform.position = new Vector3(0, 1f, -2f);

        var canvasGo = Add(scene, new GameObject("Canvas", typeof(RectTransform)));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        for (int i = 0; i < prefabs.Length; i++)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/UI/{prefabs[i]}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            go.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)go.transform;
            if (prefabs[i] == "UI_Lobby") rt.anchoredPosition = new Vector2(-250, 40);
            if (prefabs[i].StartsWith("UI_Mood_")) rt.anchoredPosition = new Vector2(-780 + (i - 3) * 250, -470);
            if (prefabs[i] == "UI_Waiting") { var w = rt.Find("Label"); }
        }
        Canvas.ForceUpdateCanvases();
    }, 1920, 1080);


    // Close-up lineup to compare against the reference sheets: toys in front, elves behind, cream backdrop.
    public static string Lineup() => Shoot("Screenshots/model_lineup.png", 30f, Quaternion.Euler(12f, 0f, 0f), new Vector3(0, 0.6f, 0.4f), 7.0f, (scene, cam) =>
    {
        cam.backgroundColor = new Color(0.96f, 0.91f, 0.84f);
        Floor(scene, new Vector3(14, 0.5f, 10), Vector3.zero);
        string[] toys = { "Toy_BlockTower", "Toy_Train", "Toy_Teddy", "Toy_Rocket", "Toy_Robot" };
        for (int i = 0; i < toys.Length; i++)
        {
            var t = Spawn(scene, toys[i], new Vector3(-2.2f + i * 1.1f, 0, -0.6f));
            t.transform.rotation = Quaternion.Euler(0, 180 + 25, 0);   // three-quarter view like the sheets
        }
        for (int i = 0; i < 4; i++) Spawn(scene, $"Elf_P{i + 1}", new Vector3(-1.5f + i * 1f, 0, 1.0f));
    }, 1600, 900);

    // First-person tools as the player sees them: each view-model parented to its own FP camera in the workshop.
    public static string Tools()
    {
        string[] vms = { "VM_Hands", "VM_Tape", "VM_PaperSpray" };
        foreach (var name in vms)
            Shoot($"Screenshots/model_{name}.png", 70f, Quaternion.Euler(14f, 0f, 0f), new Vector3(0, 1.0f, 0), 0f, (scene, cam) =>
            {
                Floor(scene, new Vector3(14, 0.5f, 12), Vector3.zero);
                var env = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Env_Workshop.prefab");
                if (env) Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(env));
                cam.transform.position = new Vector3(0, 1.0f, -0.2f);
                Spawn(scene, "Toy_Teddy", new Vector3(0, 0.6f, 1.2f)).transform.localScale = Vector3.one * 0.5f;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{name}.prefab");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                go.transform.SetParent(cam.transform, false);
            }, 800, 450);
        return "Screenshots/model_VM_*.png";
    }


    // The Blender room in Unity: first person from the spawn, and a wide shot from the front corner.
    public static string Room()
    {
        // The big map: first person from Station_2's spawn, then a wide shot of every area.
        void Scene(Scene scene, Camera cam)
        {
            var env = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Env_Workshop.prefab");
            Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(env));
            var t = Spawn(scene, "Toy_Teddy", new Vector3(-2.5f, 0.6f, 0f)); t.transform.localScale = Vector3.one * 0.5f;
            var santa = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Santa.prefab");
            if (santa) { var s = Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(santa)); s.transform.position = new Vector3(2.6f, 0, -11.2f); s.transform.rotation = Quaternion.Euler(0, 20, 0); }
            var e1 = Spawn(scene, "Elf_P1", new Vector3(-7.5f, 0, -1.5f)); e1.transform.rotation = Quaternion.Euler(0, 20, 0);
            var e3 = Spawn(scene, "Elf_P3", new Vector3(2.5f, 0, -1.5f)); e3.transform.rotation = Quaternion.Euler(0, -30, 0);
            var e4 = Spawn(scene, "Elf_P4", new Vector3(5.0f, 0, 8.0f)); e4.transform.rotation = Quaternion.Euler(0, 160, 0);
            var e2 = Spawn(scene, "Elf_P2", new Vector3(-6.5f, 0, -8.0f)); e2.transform.rotation = Quaternion.Euler(0, 150, 0);
        }
        Shoot("Screenshots/room_fp.png", 70f, Quaternion.Euler(10f, 0f, 0f), new Vector3(-2.5f, 1.0f, -1.5f), 0f, (scene, cam) =>
        {
            Scene(scene, cam);
            var vm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/VM_Hands.prefab");
            var v = (GameObject)PrefabUtility.InstantiatePrefab(vm); v.transform.SetParent(cam.transform, false);
        }, 1280, 720);
        Shoot("Screenshots/map_hall.png", 70f, Quaternion.Euler(14f, -35f, 0f), new Vector3(11.0f, 2.4f, -4.4f), 0f, Scene, 1280, 720);
        Shoot("Screenshots/map_lounge.png", 70f, Quaternion.Euler(10f, -140f, 0f), new Vector3(10.5f, 1.8f, -6.0f), 0f, Scene, 1280, 720);
        Shoot("Screenshots/map_belt.png", 70f, Quaternion.Euler(14f, 20f, 0f), new Vector3(1.0f, 2.2f, 5.6f), 0f, Scene, 1280, 720);
        return Shoot("Screenshots/map_repair.png", 70f, Quaternion.Euler(12f, -20f, 0f), new Vector3(-0.8f, 2.0f, 5.6f), 0f, Scene, 1280, 720);
    }

    // Toy pictures for the order TV: each toy prefab, three-quarter view, transparent background, 512 px.
    public static string ToyIcons()
    {
        const string dir = "Assets/Art/UI/Icons";
        Directory.CreateDirectory(dir);
        var made = new System.Collections.Generic.List<string>();
        foreach (var toy in new[] { "Toy_BlockTower", "Toy_Train", "Toy_Teddy", "Toy_Rocket", "Toy_Robot" })
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var key = Add(scene, new GameObject("Key")).AddComponent<Light>();
                key.type = LightType.Directional; key.color = Palette.KeyLight; key.intensity = 1.4f;
                key.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                var fill = Add(scene, new GameObject("Fill")).AddComponent<Light>();
                fill.type = LightType.Directional; fill.color = Palette.AmbientSky; fill.intensity = 0.7f;
                fill.transform.rotation = Quaternion.Euler(20f, 160f, 0f);
                var t = Spawn(scene, toy, Vector3.zero);
                t.transform.rotation = Quaternion.Euler(0, 180 + 30, 0);
                var b = new Bounds(t.transform.position, Vector3.zero);
                foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                var cam = Add(scene, new GameObject("Cam")).AddComponent<Camera>();
                cam.scene = scene; cam.fieldOfView = 25f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
                float dist = b.extents.magnitude / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                cam.transform.position = b.center - cam.transform.forward * dist;
                var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
                RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
                string path = $"{dir}/T_Icon_{toy}.png";
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                made.Add(path);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        AssetDatabase.Refresh();
        return string.Join(", ", made);
    }


    // The 2D snow for the Manager: from inside the lounge, looking out of the big south window, particles simulated.
    public static string Snow() => Shoot("Screenshots/map_snow.png", 60f, Quaternion.Euler(-4f, 180f, 0f), new Vector3(0f, 1.6f, -10.2f), 0f, (scene, cam) =>
    {
        var env = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Env_Workshop.prefab");
        var e = Add(scene, (GameObject)PrefabUtility.InstantiatePrefab(env));
        foreach (var ps in e.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(8f, true, true);
    }, 1280, 720);


    // Per-part pictures for the inventory strip: each build part of each toy on its own, transparent, 256 px.
    //   Assets/Art/UI/Parts/T_Part_<ToyPrefab>_<PartName>.png   (spaces removed from part names)
    public static string PartIcons()
    {
        const string dir = "Assets/Art/UI/Parts";
        Directory.CreateDirectory(dir);
        int n = 0;
        foreach (var toy in new[] { "Toy_BlockTower", "Toy_Train", "Toy_Teddy", "Toy_Rocket", "Toy_Robot" })
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{toy}.prefab");
            foreach (Transform part in src.transform)
            {
                if (!part.GetComponent<Collider>()) continue;
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var key = Add(scene, new GameObject("Key")).AddComponent<Light>();
                    key.type = LightType.Directional; key.color = Palette.KeyLight; key.intensity = 1.4f; key.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                    var fill = Add(scene, new GameObject("Fill")).AddComponent<Light>();
                    fill.type = LightType.Directional; fill.color = Palette.AmbientSky; fill.intensity = 0.7f; fill.transform.rotation = Quaternion.Euler(20f, 160f, 0f);
                    var p = Add(scene, Object.Instantiate(part.gameObject));
                    p.transform.position = Vector3.zero; p.transform.rotation = Quaternion.Euler(0, 210, 0) * part.localRotation;
                    var b = new Bounds(p.transform.position, Vector3.zero);
                    foreach (var r in p.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                    var cam = Add(scene, new GameObject("Cam")).AddComponent<Camera>();
                    cam.scene = scene; cam.fieldOfView = 25f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
                    cam.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
                    cam.transform.position = b.center - cam.transform.forward * (b.extents.magnitude / Mathf.Sin(12.5f * Mathf.Deg2Rad) * 1.05f);
                    var rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false); tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
                    File.WriteAllBytes($"{dir}/T_Part_{toy}_{part.name.Replace(" ", "")}.png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    n++;
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("T_Part_ t:Texture2D", new[] { dir }))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport();
        }
        return $"{n} part icons in {dir}";
    }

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

    static string Shoot(string outPath, float fov, Quaternion camRot, Vector3 lookAt, float distance, System.Action<Scene, Camera> build, int width = 1280, int height = 720)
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

            var rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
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
