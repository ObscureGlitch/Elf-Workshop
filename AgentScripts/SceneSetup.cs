using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Applies ART_DIRECTION.md to the open scene: light, ambient, post, camera, plus a throwaway graybox to judge the look.
// Re-runnable: it replaces what it made before.
public static class SceneSetup
{
    const string MatDir = "Assets/Art/Materials";

    public static string All()
    {
        Lighting();
        Post();
        var group = CameraRig();
        Graybox(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        return "ok";
    }

    static void Lighting()
    {
        var light = Object.FindAnyObjectByType<Light>();
        light.color = Palette.KeyLight;
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.75f;
        light.transform.rotation = Quaternion.Euler(45f, -35f, 0f); // fireplace side, 45° up

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.AmbientSky;
        RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
        RenderSettings.ambientGroundColor = Palette.AmbientGround;
    }

    static void Post()
    {
        var profile = Object.FindAnyObjectByType<Volume>().sharedProfile;
        T Get<T>() where T : VolumeComponent => profile.TryGet(out T c) ? c : profile.Add<T>(true);

        var tone = Get<Tonemapping>(); tone.active = true;
        tone.mode.Override(TonemappingMode.Neutral);
        var bloom = Get<Bloom>(); bloom.active = true;
        bloom.threshold.Override(1f); bloom.intensity.Override(0.3f);
        var color = Get<ColorAdjustments>(); color.active = true;
        color.saturation.Override(10f); color.contrast.Override(5f);
        var vig = Get<Vignette>(); vig.active = true;
        vig.intensity.Override(0.2f);
        if (profile.TryGet(out DepthOfField dof)) dof.active = false;
        EditorUtility.SetDirty(profile);
    }

    static CinemachineTargetGroup CameraRig()
    {
        Destroy("CM Workshop Camera", "Elf Target Group");

        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Palette.Backdrop;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        if (!cam.GetComponent<CinemachineBrain>()) cam.gameObject.AddComponent<CinemachineBrain>();

        // Gameplay code adds each elf with group.AddMember(elf, 1, 1).
        var group = new GameObject("Elf Target Group").AddComponent<CinemachineTargetGroup>();

        var vcamGo = new GameObject("CM Workshop Camera");
        vcamGo.transform.rotation = Quaternion.Euler(55f, 0f, 0f); // fixed Overcooked tilt, never rotates
        var vcam = vcamGo.AddComponent<CinemachineCamera>();
        vcam.Lens.FieldOfView = 32f; // narrow FOV = toy diorama
        vcam.Follow = group.transform;
        var pos = vcamGo.AddComponent<CinemachinePositionComposer>();
        pos.CameraDistance = 16f;
        pos.Damping = new Vector3(1.5f, 1.5f, 1.5f);
        var framing = vcamGo.AddComponent<CinemachineGroupFraming>();
        framing.FramingSize = 0.7f;
        framing.SizeAdjustment = CinemachineGroupFraming.SizeAdjustmentModes.DollyOnly;
        framing.DollyRange = new Vector2(-6f, 8f);
        return group;
    }

    // shortcut: preview geometry only, delete "Art Preview (delete me)" once real models land
    static void Graybox(CinemachineTargetGroup group)
    {
        Destroy("Art Preview (delete me)");
        var root = new GameObject("Art Preview (delete me)").transform;

        Box(root, "Floor", Palette.Floor, new Vector3(0, -0.25f, 0), new Vector3(14, 0.5f, 10));
        Box(root, "Back Wall", Palette.Walls, new Vector3(0, 2f, 5.25f), new Vector3(14, 4.5f, 0.5f));
        Box(root, "Bench", Palette.Walls, new Vector3(0, 0.45f, 1.5f), new Vector3(4, 0.9f, 1.6f));
        Box(root, "Gift", Palette.Props, new Vector3(-0.6f, 1.25f, 1.5f), new Vector3(0.7f, 0.7f, 0.7f));
        Box(root, "Gift Ribbon", Palette.Accent, new Vector3(-0.6f, 1.25f, 1.5f), new Vector3(0.72f, 0.72f, 0.14f));
        Prim(root, PrimitiveType.Cylinder, "Tape Roll", Palette.ElfSecondary, new Vector3(0.9f, 1.0f, 1.4f),
             new Vector3(0.45f, 0.08f, 0.45f), Quaternion.Euler(90, 0, 0));

        var spots = new[] { new Vector3(-3, 0, -1), new Vector3(-1, 0, -1.6f), new Vector3(1.2f, 0, -1.4f), new Vector3(3.2f, 0, -0.6f) };
        for (int i = 0; i < 4; i++)
        {
            var elf = Elf(root, i);
            elf.position = spots[i];
            elf.rotation = Quaternion.Euler(0, 180, 0); // face the camera
            group.AddMember(elf, 1f, 1f);
        }
    }

    // Prefabs only, never touches or saves a scene: Assets/Art/Prefabs/Elf_P1..P4 and Toy_*.
    public static string Prefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder("Assets/Art/Prefabs")) AssetDatabase.CreateFolder("Assets/Art", "Prefabs");
        var preview = EditorSceneManager.NewPreviewScene();
        var made = new List<string>();
        try
        {
            void Save(Transform t)
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t.gameObject, preview);
                string path = $"Assets/Art/Prefabs/{t.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(t.gameObject, path);
                made.Add(path);
            }
            for (int i = 0; i < 4; i++)
            {
                var elf = Elf(null, i);
                elf.name = $"Elf_P{i + 1}";
                var col = elf.gameObject.AddComponent<CapsuleCollider>(); // one simple collider; Game Dev adds the Rigidbody
                col.center = new Vector3(0, 0.5f, 0); col.radius = 0.35f; col.height = 1f;
                Save(elf);
            }
            Save(BlockTower()); Save(Train()); Save(Teddy()); Save(Rocket()); Save(Robot());
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // Faces +Z, pivot at the feet. Player color on the hat and ground ring; hat tip shape differs per player.
    static Transform Elf(Transform parent, int player)
    {
        var elf = new GameObject($"Elf P{player + 1}").transform;
        elf.SetParent(parent, false);
        var c = Palette.Players[player];
        var tip = player == 3 ? Palette.Props : Palette.Walls; // white hat needs a colored tip

        Prim(elf, PrimitiveType.Cylinder, "Ground Ring", c, new Vector3(0, 0.01f, 0), new Vector3(1.1f, 0.01f, 1.1f));
        Prim(elf, PrimitiveType.Capsule, "Body", Palette.ElfPrimary, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.5f, 0.7f));
        Prim(elf, PrimitiveType.Cylinder, "Hat Brim", Palette.ElfSecondary, new Vector3(0, 0.98f, 0), new Vector3(0.62f, 0.05f, 0.62f));
        // Stepped cone that leans back a little, so it reads as a floppy elf hat.
        Prim(elf, PrimitiveType.Cylinder, "Hat", c, new Vector3(0, 1.1f, 0), new Vector3(0.5f, 0.1f, 0.5f));
        Prim(elf, PrimitiveType.Cylinder, "Hat Mid", c, new Vector3(0, 1.28f, -0.03f), new Vector3(0.34f, 0.09f, 0.34f));
        Prim(elf, PrimitiveType.Cylinder, "Hat Top", c, new Vector3(0, 1.43f, -0.08f), new Vector3(0.2f, 0.08f, 0.2f));
        var at = new Vector3(0, 1.58f, -0.12f);
        switch (player)
        {
            case 0: Prim(elf, PrimitiveType.Sphere, "Tip Pom", tip, at, Vector3.one * 0.22f); break;
            case 1: Prim(elf, PrimitiveType.Cylinder, "Tip Bell", tip, at, new Vector3(0.26f, 0.07f, 0.26f)); break;
            case 2: Prim(elf, PrimitiveType.Cube, "Tip Star", tip, at, new Vector3(0.2f, 0.2f, 0.06f), Quaternion.Euler(0, 0, 45)); break;
            default: Prim(elf, PrimitiveType.Capsule, "Tip Curl", tip, at + new Vector3(0.08f, -0.03f, 0), new Vector3(0.11f, 0.12f, 0.11f), Quaternion.Euler(0, 0, -70)); break;
        }
        foreach (var x in new[] { -0.12f, 0.12f })
            Prim(elf, PrimitiveType.Sphere, "Eye", Color.black, new Vector3(x, 0.78f, 0.33f), new Vector3(0.08f, 0.12f, 0.04f));
        foreach (var x in new[] { -0.42f, 0.42f })
            Prim(elf, PrimitiveType.Sphere, "Mitten", Palette.ElfSecondary, new Vector3(x, 0.45f, 0.1f), Vector3.one * 0.2f);
        return elf;
    }

    // Toys: 3-5 chunky parts each, colliders kept (paper sticks to them), Wrappable on the root, pivot at the bottom.
    static Transform ToyRoot(string name)
    {
        var t = new GameObject(name).transform;
        t.gameObject.AddComponent<ElfWorkshop.Wrappable>();
        return t;
    }

    static void Part(Transform t, PrimitiveType type, string name, Color c, Vector3 pos, Vector3 scale, Quaternion? rot = null) =>
        Prim(t, type, name, c, pos, scale, rot, keepCollider: true);

    static void Eyes(Transform t, float y, float z, float spread)
    {
        foreach (var x in new[] { -spread, spread })
            Prim(t, PrimitiveType.Sphere, "Eye", Color.black, new Vector3(x, y, z), Vector3.one * 0.07f);
    }

    // Recipes from vault/Design/Toy Recipes.md. Unity has no cone primitive, so cones are capsules or tilted cubes.
    static Transform BlockTower()
    {
        var t = ToyRoot("Toy_BlockTower");
        Part(t, PrimitiveType.Cube, "Big Block", Palette.Props, new Vector3(0, 0.25f, 0), Vector3.one * 0.5f);
        Part(t, PrimitiveType.Cube, "Mid Block", Palette.ToyYellow, new Vector3(0, 0.67f, 0), Vector3.one * 0.34f, Quaternion.Euler(0, 20, 0));
        Part(t, PrimitiveType.Cube, "Small Block", Palette.ToyMetal, new Vector3(0, 0.95f, 0), Vector3.one * 0.22f, Quaternion.Euler(0, -15, 0));
        return t;
    }

    static Transform Train()
    {
        var t = ToyRoot("Toy_Train");
        Part(t, PrimitiveType.Cube, "Body", Palette.Props, new Vector3(0, 0.3f, -0.1f), new Vector3(0.45f, 0.4f, 0.9f));
        Part(t, PrimitiveType.Cylinder, "Boiler", Palette.ToyMetal, new Vector3(0, 0.38f, 0.45f), new Vector3(0.36f, 0.25f, 0.36f), Quaternion.Euler(90, 0, 0));
        Part(t, PrimitiveType.Cylinder, "Chimney", Palette.ToyBrown, new Vector3(0, 0.66f, 0.5f), new Vector3(0.16f, 0.12f, 0.16f));
        Part(t, PrimitiveType.Cylinder, "Wheel L", Palette.Shadow, new Vector3(-0.26f, 0.16f, 0.1f), new Vector3(0.32f, 0.04f, 0.32f), Quaternion.Euler(0, 0, 90));
        Part(t, PrimitiveType.Cylinder, "Wheel R", Palette.Shadow, new Vector3(0.26f, 0.16f, 0.1f), new Vector3(0.32f, 0.04f, 0.32f), Quaternion.Euler(0, 0, 90));
        return t;
    }

    static Transform Rocket()
    {
        var t = ToyRoot("Toy_Rocket");
        Part(t, PrimitiveType.Cylinder, "Body", Palette.Walls, new Vector3(0, 0.5f, 0), new Vector3(0.4f, 0.4f, 0.4f));
        Part(t, PrimitiveType.Capsule, "Nose", Palette.Props, new Vector3(0, 0.95f, 0), new Vector3(0.38f, 0.3f, 0.38f));
        Part(t, PrimitiveType.Cube, "Fin L", Palette.Props, new Vector3(-0.26f, 0.2f, 0), new Vector3(0.22f, 0.36f, 0.06f), Quaternion.Euler(0, 0, -25));
        Part(t, PrimitiveType.Cube, "Fin R", Palette.Props, new Vector3(0.26f, 0.2f, 0), new Vector3(0.22f, 0.36f, 0.06f), Quaternion.Euler(0, 0, 25));
        Part(t, PrimitiveType.Sphere, "Window", Palette.ToyMetal, new Vector3(0, 0.62f, 0.19f), new Vector3(0.18f, 0.18f, 0.08f));
        return t;
    }

    static Transform Teddy()
    {
        var t = ToyRoot("Toy_Teddy");
        Part(t, PrimitiveType.Sphere, "Body", Palette.ToyBrown, new Vector3(0, 0.33f, 0), new Vector3(0.6f, 0.65f, 0.5f));
        Part(t, PrimitiveType.Sphere, "Head", Palette.ToyBrown, new Vector3(0, 0.85f, 0), Vector3.one * 0.45f);
        Part(t, PrimitiveType.Sphere, "Ear L", Palette.ToyBrown, new Vector3(-0.17f, 1.06f, 0), Vector3.one * 0.18f);
        Part(t, PrimitiveType.Sphere, "Ear R", Palette.ToyBrown, new Vector3(0.17f, 1.06f, 0), Vector3.one * 0.18f);
        Prim(t, PrimitiveType.Sphere, "Muzzle", Palette.ElfSecondary, new Vector3(0, 0.8f, 0.2f), new Vector3(0.18f, 0.14f, 0.1f)); // decoration, not a build part
        Eyes(t, 0.92f, 0.2f, 0.09f);
        return t;
    }

    static Transform Robot()
    {
        var t = ToyRoot("Toy_Robot");
        Part(t, PrimitiveType.Cube, "Body", Palette.ToyMetal, new Vector3(0, 0.3f, 0), new Vector3(0.55f, 0.6f, 0.4f));
        Part(t, PrimitiveType.Cube, "Head", Palette.ToyMetal, new Vector3(0, 0.8f, 0), new Vector3(0.42f, 0.32f, 0.36f));
        Part(t, PrimitiveType.Cylinder, "Arm L", Palette.ToyMetal, new Vector3(-0.38f, 0.38f, 0), new Vector3(0.14f, 0.2f, 0.14f));
        Part(t, PrimitiveType.Cylinder, "Arm R", Palette.ToyMetal, new Vector3(0.38f, 0.38f, 0), new Vector3(0.14f, 0.2f, 0.14f));
        Part(t, PrimitiveType.Capsule, "Antenna", Palette.Props, new Vector3(0, 1.08f, 0), new Vector3(0.1f, 0.12f, 0.1f));
        Eyes(t, 0.82f, 0.18f, 0.1f);
        return t;
    }

    static void Box(Transform p, string name, Color c, Vector3 pos, Vector3 size) =>
        Prim(p, PrimitiveType.Cube, name, c, pos, size);

    static void Prim(Transform parent, PrimitiveType type, string name, Color c, Vector3 localPos, Vector3 scale, Quaternion? rot = null, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = Mat(c);
    }

    // Chunky confetti burst for ScorePop: little cubes in palette colors that pop up, tumble and fall. Prefab only, no scene.
    public static string ConfettiPrefab()
    {
        const string path = "Assets/Art/Prefabs/FX_Confetti.prefab";
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = new GameObject("FX_Confetti");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, preview);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1f;
            main.maxParticles = 200;
            var colors = new Gradient { mode = GradientMode.Fixed }; // Fixed = only exact palette colors, no blended in-betweens
            colors.SetKeys(
                new[] { new GradientColorKey(Palette.Props, 0.2f), new GradientColorKey(Palette.Accent, 0.4f), new GradientColorKey(Palette.Walls, 0.6f),
                        new GradientColorKey(Palette.Players[0], 0.8f), new GradientColorKey(Palette.ElfPrimary, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) }); // ScorePop doubles this for a great wrap

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 30f;
            shape.radius = 0.2f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // cone points up

            var rot = ps.rotationOverLifetime; // tumbling flutter
            rot.enabled = true; rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var size = ps.sizeOverLifetime; // shrink away in the last third instead of fading
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.66f, 1f), new Keyframe(1f, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            r.alignment = ParticleSystemRenderSpace.World;
            r.sharedMaterial = ConfettiMaterial();

            PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return path;
    }

    static Material ConfettiMaterial()
    {
        const string path = MatDir + "/M_Confetti.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit")); // lit, so confetti gets the same soft shading
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Candy-cane gift paper for WrapTool sheets. The only textured material in the game (see ART_DIRECTION.md).
    public static string PaperMaterial()
    {
        const string texPath = "Assets/Art/Textures/T_GiftPaper_Stripes.png";
        const string matPath = MatDir + "/M_GiftPaper.mat";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (!tex) return "missing " + texPath;
        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, matPath);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white); // the colors live in the texture
        m.SetFloat("_Smoothness", 0.1f);       // paper is a bit duller than the plastic toys
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return matPath;
    }

    static readonly Dictionary<Color, Material> cache = new();

    // One material per palette color, as the art bible says.
    static Material Mat(Color c)
    {
        if (cache.TryGetValue(c, out var m)) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Art", "Materials");
        string path = $"{MatDir}/M_{ColorUtility.ToHtmlStringRGB(c)}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return cache[c] = m;
    }

    static void Destroy(params string[] names)
    {
        foreach (var n in names)
            for (var go = GameObject.Find(n); go; go = GameObject.Find(n)) Object.DestroyImmediate(go);
    }
}
