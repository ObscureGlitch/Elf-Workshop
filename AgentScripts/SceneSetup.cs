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
                col.center = new Vector3(0, 0.65f, 0); col.radius = 0.28f; col.height = 1.3f;
                Save(elf);
            }
            Save(BlockTower()); Save(Train()); Save(Teddy()); Save(Rocket()); Save(Robot());
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // Primitive stand-in for the user's elf reference sheet (ART_DIRECTION.md §2): chibi, about 1.3 m with the hat.
    // Faces +Z, pivot at the feet. Per player: hat band color, hair, skin, and hat style
    // (P1/P2 drooping hat with a gold bell, P3 upright hat with a pom-pom, P4 two-pointed jester hat).
    static Transform Elf(Transform parent, int player)
    {
        var elf = new GameObject($"Elf P{player + 1}").transform;
        elf.SetParent(parent, false);
        Color green = Palette.ElfPrimary, cream = Palette.ElfSecondary, leather = Palette.ElfLeather;
        Color skin = Palette.Skin[player], hair = Palette.Hair[player];

        // Body
        Prim(elf, PrimitiveType.Capsule, "Tunic", green, new Vector3(0, 0.48f, 0), new Vector3(0.44f, 0.2f, 0.38f));
        Prim(elf, PrimitiveType.Cylinder, "Tunic Hem", green, new Vector3(0, 0.33f, 0), new Vector3(0.48f, 0.04f, 0.42f));
        Prim(elf, PrimitiveType.Cylinder, "Belt", leather, new Vector3(0, 0.42f, 0), new Vector3(0.45f, 0.03f, 0.39f));
        Prim(elf, PrimitiveType.Cube, "Buckle", Palette.Accent, new Vector3(0, 0.42f, 0.205f), new Vector3(0.1f, 0.07f, 0.03f));
        Prim(elf, PrimitiveType.Cylinder, "Collar", cream, new Vector3(0, 0.66f, 0), new Vector3(0.36f, 0.03f, 0.32f));
        foreach (var s in new[] { -1f, 1f })
        {
            string side = s < 0 ? " L" : " R";
            var armTilt = Quaternion.Euler(0, 0, 30f * s); // arms hang slightly out from the body
            Prim(elf, PrimitiveType.Sphere, "Boot" + side, leather, new Vector3(0.1f * s, 0.07f, 0.03f), new Vector3(0.17f, 0.14f, 0.26f));
            Prim(elf, PrimitiveType.Cylinder, "Boot Cuff" + side, leather, new Vector3(0.1f * s, 0.14f, 0), new Vector3(0.17f, 0.03f, 0.17f));
            Prim(elf, PrimitiveType.Capsule, "Leg" + side, green, new Vector3(0.09f * s, 0.22f, 0), new Vector3(0.13f, 0.1f, 0.13f));
            Prim(elf, PrimitiveType.Capsule, "Arm" + side, green, new Vector3(0.26f * s, 0.52f, 0), new Vector3(0.12f, 0.13f, 0.12f), armTilt);
            Prim(elf, PrimitiveType.Cylinder, "Cuff" + side, cream, new Vector3(0.33f * s, 0.4f, 0), new Vector3(0.14f, 0.03f, 0.14f), armTilt);
            Prim(elf, PrimitiveType.Sphere, "Mitten" + side, leather, new Vector3(0.36f * s, 0.32f, 0.01f), new Vector3(0.15f, 0.16f, 0.13f));
            Prim(elf, PrimitiveType.Sphere, "Thumb" + side, leather, new Vector3(0.3f * s, 0.35f, 0.06f), Vector3.one * 0.06f);
        }

        // Head: big round head, pointy ears, rosy nose, dot eyes, a small smile.
        Prim(elf, PrimitiveType.Sphere, "Head", skin, new Vector3(0, 0.88f, 0), Vector3.one * 0.5f);
        foreach (var s in new[] { -1f, 1f })
        {
            Prim(elf, PrimitiveType.Capsule, s < 0 ? "Ear L" : "Ear R", skin, new Vector3(0.26f * s, 0.9f, -0.02f),
                 new Vector3(0.07f, 0.1f, 0.04f), Quaternion.Euler(0, 0, -55f * s));
            Prim(elf, PrimitiveType.Sphere, "Eye", Color.black, new Vector3(0.09f * s, 0.9f, 0.225f), new Vector3(0.06f, 0.08f, 0.04f));
        }
        Prim(elf, PrimitiveType.Sphere, "Nose", Palette.ElfNose, new Vector3(0, 0.85f, 0.25f), Vector3.one * 0.07f);
        Prim(elf, PrimitiveType.Capsule, "Smile", leather, new Vector3(0, 0.79f, 0.232f), new Vector3(0.025f, 0.04f, 0.02f), Quaternion.Euler(0, 0, 90));
        Prim(elf, PrimitiveType.Sphere, "Hair", hair, new Vector3(0, 0.95f, -0.05f), new Vector3(0.54f, 0.4f, 0.52f));
        Prim(elf, PrimitiveType.Sphere, "Fringe", hair, new Vector3(0, 1.04f, 0.15f), new Vector3(0.42f, 0.12f, 0.16f));

        // Hat: band in the player's color, green felt stepped cone, gold bells.
        Prim(elf, PrimitiveType.Cylinder, "Hat Band", Palette.Players[player], new Vector3(0, 1.07f, -0.02f), new Vector3(0.56f, 0.05f, 0.54f));
        if (player == 2) // cream band next to cream hair-line and face: a thin chocolate edge keeps it readable
            Prim(elf, PrimitiveType.Cylinder, "Band Edge", leather, new Vector3(0, 1.045f, -0.02f), new Vector3(0.575f, 0.012f, 0.555f));
        Prim(elf, PrimitiveType.Cylinder, "Hat", green, new Vector3(0, 1.15f, -0.03f), new Vector3(0.48f, 0.07f, 0.46f));
        void Droop(float s, string side)
        {
            Prim(elf, PrimitiveType.Cylinder, "Hat Mid" + side, green, new Vector3(0.04f * s, 1.26f, -0.05f), new Vector3(0.36f, 0.07f, 0.34f), Quaternion.Euler(0, 0, -10f * s));
            Prim(elf, PrimitiveType.Cylinder, "Hat Top" + side, green, new Vector3(0.12f * s, 1.34f, -0.07f), new Vector3(0.24f, 0.06f, 0.22f), Quaternion.Euler(0, 0, -30f * s));
            Prim(elf, PrimitiveType.Cylinder, "Hat Tip" + side, green, new Vector3(0.22f * s, 1.36f, -0.08f), new Vector3(0.14f, 0.05f, 0.13f), Quaternion.Euler(0, 0, -60f * s));
            Prim(elf, PrimitiveType.Sphere, "Bell" + side, Palette.Accent, new Vector3(0.29f * s, 1.31f, -0.08f), Vector3.one * 0.1f);
        }
        switch (player)
        {
            case 2: // upright hat with a pom-pom
                Prim(elf, PrimitiveType.Cylinder, "Hat Mid", green, new Vector3(0, 1.26f, -0.03f), new Vector3(0.36f, 0.07f, 0.34f));
                Prim(elf, PrimitiveType.Cylinder, "Hat Top", green, new Vector3(0, 1.35f, -0.03f), new Vector3(0.22f, 0.05f, 0.21f));
                Prim(elf, PrimitiveType.Sphere, "Pom", cream, new Vector3(0, 1.45f, -0.03f), Vector3.one * 0.18f);
                break;
            case 3: Droop(-1f, " L"); Droop(1f, " R"); break; // jester: two points
            default: Droop(1f, ""); break;
        }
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

    static GameObject Prim(Transform parent, PrimitiveType type, string name, Color c, Vector3 localPos, Vector3 scale, Quaternion? rot = null, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = Mat(c);
        return go;
    }

    // ---------- First-person view-models (camera space: +Z forward, +Y up, root sits at the camera) ----------

    // VM_Hands, VM_Tape, VM_PaperSpray, UI_Crosshair. Prefabs only, no scene.
    public static string ViewModels()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Prefabs")) AssetDatabase.CreateFolder("Assets/Art", "Prefabs");
        var preview = EditorSceneManager.NewPreviewScene();
        var made = new List<string>();
        try
        {
            void Save(Transform t)
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(t.gameObject, preview);
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = ShadowCastingMode.Off; // floating hands would cast odd shadows
                string path = $"Assets/Art/Prefabs/{t.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(t.gameObject, path);
                made.Add(path);
            }

            var hands = new GameObject("VM_Hands").transform;
            Hand(hands, -1f, new Vector3(-0.22f, -0.24f, 0.42f), Quaternion.Euler(0, 10, 0));
            Hand(hands, 1f, new Vector3(0.22f, -0.24f, 0.42f), Quaternion.Euler(0, -10, 0));
            Save(hands);

            var tape = new GameObject("VM_Tape").transform;
            Hand(tape, -1f, new Vector3(-0.22f, -0.26f, 0.42f), Quaternion.Euler(0, 10, 0));
            Hand(tape, 1f, new Vector3(0.21f, -0.25f, 0.44f), Quaternion.Euler(-20, -15, 0));
            var roll = new GameObject("Tape Roll").transform;
            roll.SetParent(tape, false);
            roll.localPosition = new Vector3(0.19f, -0.17f, 0.5f);
            roll.localRotation = Quaternion.Euler(0, -40, 90); // tilted so the ring face shows
            Prim(roll, PrimitiveType.Cylinder, "Tape", Palette.Walls, Vector3.zero, new Vector3(0.14f, 0.035f, 0.14f));
            Prim(roll, PrimitiveType.Cylinder, "Core", Palette.ToyBrown, Vector3.zero, new Vector3(0.075f, 0.038f, 0.075f));
            Save(tape);

            // Paper spray: a stubby candy-red "paper cannon" with a gift-paper roll loaded on top.
            var spray = new GameObject("VM_PaperSpray").transform;
            var gun = new GameObject("Paper Cannon").transform;
            gun.SetParent(spray, false);
            gun.localPosition = new Vector3(0.24f, -0.2f, 0.48f);
            gun.localRotation = Quaternion.Euler(-4f, -10f, 0f); // angled in a little so the side of the cannon shows
            var along = Quaternion.Euler(90, 0, 0); // cylinder axis along +Z
            Prim(gun, PrimitiveType.Cylinder, "Barrel", Palette.Props, Vector3.zero, new Vector3(0.11f, 0.14f, 0.11f), along);
            Prim(gun, PrimitiveType.Cylinder, "Band", Palette.ElfSecondary, new Vector3(0, 0, -0.1f), new Vector3(0.118f, 0.012f, 0.118f), along);
            Prim(gun, PrimitiveType.Cylinder, "Nozzle", Palette.ToyMetal, new Vector3(0, 0, 0.16f), new Vector3(0.08f, 0.04f, 0.08f), along);
            Prim(gun, PrimitiveType.Cylinder, "Muzzle", Palette.ToyMetal, new Vector3(0, 0, 0.2f), new Vector3(0.11f, 0.012f, 0.11f), along);
            Prim(gun, PrimitiveType.Cube, "Grip", Palette.ElfLeather, new Vector3(0, -0.09f, -0.06f), new Vector3(0.04f, 0.11f, 0.05f), Quaternion.Euler(15, 0, 0));
            var paperRoll = Prim(gun, PrimitiveType.Cylinder, "Paper Roll", Color.white, new Vector3(0, 0.075f, -0.02f), new Vector3(0.07f, 0.075f, 0.07f), Quaternion.Euler(0, 0, 90));
            var paper = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_GiftPaper.mat");
            if (paper) paperRoll.GetComponent<Renderer>().sharedMaterial = paper;
            Hand(spray, 1f, new Vector3(0.25f, -0.32f, 0.42f), Quaternion.Euler(-30, -12, 0));
            Hand(spray, -1f, new Vector3(0.13f, -0.28f, 0.6f), Quaternion.Euler(-10, 20, 0));
            Save(spray);

            made.Add(Crosshair(preview));
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return string.Join("\n", made);
    }

    // One first-person hand: green sleeve going back off-screen, cream cuff, brown mitten with a thumb (matches the elf sheet).
    static void Hand(Transform parent, float side, Vector3 pos, Quaternion rot)
    {
        var h = new GameObject(side < 0 ? "Hand L" : "Hand R").transform;
        h.SetParent(parent, false);
        h.localPosition = pos; h.localRotation = rot;
        var along = Quaternion.Euler(90, 0, 0);
        Prim(h, PrimitiveType.Capsule, "Sleeve", Palette.ElfPrimary, new Vector3(0, 0, -0.14f), new Vector3(0.1f, 0.12f, 0.1f), along);
        Prim(h, PrimitiveType.Cylinder, "Cuff", Palette.ElfSecondary, new Vector3(0, 0, -0.03f), new Vector3(0.125f, 0.025f, 0.125f), along);
        Prim(h, PrimitiveType.Sphere, "Mitten", Palette.ElfLeather, new Vector3(0, 0, 0.05f), new Vector3(0.12f, 0.1f, 0.14f));
        Prim(h, PrimitiveType.Sphere, "Thumb", Palette.ElfLeather, new Vector3(-0.055f * side, 0.03f, 0.04f), Vector3.one * 0.05f);
    }

    // UI_Crosshair: a cream dot (idle) and a ring (aiming at something usable), plus a gift-tag style interact prompt.
    // Parent it under the HUD Canvas. Sprites are made by Python into Assets/Art/UI/.
    static string Crosshair(UnityEngine.SceneManagement.Scene preview)
    {
        Sprite LoadSprite(string file, Vector4 border)
        {
            string p = "Assets/Art/UI/" + file;
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.spriteBorder = border;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        var dot = LoadSprite("T_Crosshair_Dot.png", Vector4.zero);
        var ring = LoadSprite("T_Crosshair_Ring.png", Vector4.zero);
        var pill = LoadSprite("T_UI_Pill.png", new Vector4(28, 28, 28, 28));

        RectTransform Ui(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent) go.transform.SetParent(parent, false);
            else UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, preview);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        var root = Ui("UI_Crosshair", null, new Vector2(64, 64), Vector2.zero);
        var dotImg = Ui("Dot", root, new Vector2(16, 16), Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();
        dotImg.sprite = dot; dotImg.raycastTarget = false;
        var ringImg = Ui("Ring", root, new Vector2(44, 44), Vector2.zero).gameObject.AddComponent<UnityEngine.UI.Image>();
        ringImg.sprite = ring; ringImg.raycastTarget = false;
        ringImg.gameObject.SetActive(false); // Game Dev: show Ring instead of Dot while looking at something usable

        var prompt = Ui("Prompt", root, new Vector2(240, 56), new Vector2(0, -70));
        var bg = prompt.gameObject.AddComponent<UnityEngine.UI.Image>();
        bg.sprite = pill; bg.type = UnityEngine.UI.Image.Type.Sliced; bg.raycastTarget = false;
        var label = Ui("Label", prompt, new Vector2(220, 48), Vector2.zero).gameObject.AddComponent<TMPro.TextMeshProUGUI>();
        label.text = "<b>[E]</b> Pick up";
        label.fontSize = 28;
        label.color = Palette.ElfLeather;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.raycastTarget = false;
        prompt.gameObject.SetActive(false); // Game Dev: enable and set Label.text when an action is available

        const string path = "Assets/Art/Prefabs/UI_Crosshair.prefab";
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
        return path;
    }

    // ---------- Critique pass: room, paper scraps, URP quality ----------

    // Env_Workshop: Christmas Eve room around the existing play area (floor at y 0, back wall at z 5.25).
    // Walls keep their colliders (the first-person elf must not walk out); everything else is visual only.
    public static string Environment()
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("Env_Workshop").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, preview);
            const float h = 3.2f;
            Prim(root, PrimitiveType.Cube, "Wall Back", Palette.Walls, new Vector3(0, h / 2, 5.4f), new Vector3(14.6f, h, 0.3f), null, true);
            Prim(root, PrimitiveType.Cube, "Wall Front", Palette.Walls, new Vector3(0, h / 2, -6.15f), new Vector3(14.6f, h, 0.3f), null, true);
            Prim(root, PrimitiveType.Cube, "Wall Left", Palette.Walls, new Vector3(-7.15f, h / 2, -0.4f), new Vector3(0.3f, h, 11.8f), null, true);
            Prim(root, PrimitiveType.Cube, "Wall Right", Palette.Walls, new Vector3(7.15f, h / 2, -0.4f), new Vector3(0.3f, h, 11.8f), null, true);
            Prim(root, PrimitiveType.Cube, "Skirting", Palette.Floor, new Vector3(0, 0.08f, 5.24f), new Vector3(14.2f, 0.16f, 0.04f));

            // Workbench matching Game Dev's Bench Collider (4 x 0.6 x 1.6, top at 0.6 m, centred z 1.5) and ToySpot at y 0.6.
            // Caramel body + walnut top (critique A1: not cream). Both keep colliders; to move it, move Bench and ToySpot together.
            var bench = new GameObject("Bench").transform;
            bench.SetParent(root, false);
            bench.localPosition = new Vector3(0, 0, 1.5f);
            Prim(bench, PrimitiveType.Cube, "Body", Palette.ToyBrown, new Vector3(0, 0.275f, 0), new Vector3(3.8f, 0.55f, 1.5f), null, true);
            Prim(bench, PrimitiveType.Cube, "Top", Palette.Floor, new Vector3(0, 0.575f, 0), new Vector3(4f, 0.05f, 1.6f), null, true);

            // Window: night sky, cream frame and cross bars, snow falling between glass and frame.
            var win = new GameObject("Window").transform;
            win.SetParent(root, false);
            win.localPosition = new Vector3(-3f, 1.75f, 5.24f);
            Prim(win, PrimitiveType.Cube, "Sky", Palette.Backdrop, Vector3.zero, new Vector3(2.0f, 1.4f, 0.02f));
            Prim(win, PrimitiveType.Cube, "Frame Top", Palette.ElfSecondary, new Vector3(0, 0.74f, -0.04f), new Vector3(2.2f, 0.1f, 0.08f));
            Prim(win, PrimitiveType.Cube, "Frame Bottom", Palette.ElfSecondary, new Vector3(0, -0.74f, -0.06f), new Vector3(2.3f, 0.1f, 0.14f));
            Prim(win, PrimitiveType.Cube, "Frame Left", Palette.ElfSecondary, new Vector3(-1.05f, 0, -0.04f), new Vector3(0.1f, 1.5f, 0.08f));
            Prim(win, PrimitiveType.Cube, "Frame Right", Palette.ElfSecondary, new Vector3(1.05f, 0, -0.04f), new Vector3(0.1f, 1.5f, 0.08f));
            Prim(win, PrimitiveType.Cube, "Bar V", Palette.ElfSecondary, new Vector3(0, 0, -0.04f), new Vector3(0.06f, 1.4f, 0.05f));
            Prim(win, PrimitiveType.Cube, "Bar H", Palette.ElfSecondary, new Vector3(0, 0, -0.04f), new Vector3(2.0f, 0.06f, 0.05f));
            Snow(win);

            // Tree: trunk, three felt tiers, gold star, glowing bulbs in the player colors (bloom catches them).
            var tree = new GameObject("Tree").transform;
            tree.SetParent(root, false);
            tree.localPosition = new Vector3(5.6f, 0, 4.2f);
            Prim(tree, PrimitiveType.Cylinder, "Trunk", Palette.ToyBrown, new Vector3(0, 0.2f, 0), new Vector3(0.25f, 0.2f, 0.25f));
            Prim(tree, PrimitiveType.Cylinder, "Pot", Palette.Props, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.15f, 0.5f));
            float[] tierY = { 0.65f, 1.15f, 1.6f }, tierW = { 1.5f, 1.1f, 0.7f };
            for (int i = 0; i < 3; i++)
                Prim(tree, PrimitiveType.Cylinder, $"Tier {i + 1}", Palette.ElfPrimary, new Vector3(0, tierY[i], 0), new Vector3(tierW[i], 0.22f, tierW[i]));
            Prim(tree, PrimitiveType.Cube, "Star A", Palette.Accent, new Vector3(0, 1.98f, 0), new Vector3(0.22f, 0.22f, 0.06f), Quaternion.Euler(0, 0, 45));
            Prim(tree, PrimitiveType.Cube, "Star B", Palette.Accent, new Vector3(0, 1.98f, 0), new Vector3(0.22f, 0.22f, 0.06f));
            var rng = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                int tier = i % 3;
                float a = i * 2.4f, r = tierW[tier] * 0.5f;
                var pos = new Vector3(Mathf.Cos(a) * r, tierY[tier] - 0.12f + (float)rng.NextDouble() * 0.06f, Mathf.Sin(a) * r);
                var bulb = Prim(tree, PrimitiveType.Sphere, "Bulb", Palette.Players[i % 4], pos, Vector3.one * 0.09f);
                bulb.GetComponent<Renderer>().sharedMaterial = Glow(Palette.Players[i % 4]);
            }

            const string path = "Assets/Art/Prefabs/Env_Workshop.prefab";
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            AssetDatabase.SaveAssets();
            return path;
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    static void Snow(Transform window)
    {
        var go = new GameObject("Snow");
        go.transform.SetParent(window, false);
        go.transform.localPosition = new Vector3(0, 0.66f, -0.02f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.playOnAwake = true;
        main.startLifetime = 3.2f;
        main.startSpeed = 0.4f;                    // 0.4 m/s x 3.2 s = falls the 1.3 m window, then dies at the sill
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
        main.startColor = Color.white;
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = ps.emission; em.rateOverTime = 30f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(1.9f, 0.01f, 0.01f);
        go.transform.localRotation = Quaternion.Euler(90, 0, 0); // emit downward
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.08f; noise.frequency = 0.6f; // gentle drift
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        r.sharedMaterial = ConfettiMaterial();
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // Emissive bulb material: HDR emission above bloom's threshold of 1.
    static Material Glow(Color c)
    {
        string path = $"{MatDir}/M_Glow_{ColorUtility.ToHtmlStringRGB(c)}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", c * 3f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // FX_PaperScraps in a Resources folder so Juice.Ripped can load it: flat torn bits in paper colors.
    public static string PaperScraps()
    {
        const string dir = "Assets/Art/Resources";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Art", "Resources");
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = new GameObject("FX_PaperScraps");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, preview);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.005f, 0.008f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.8f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var colors = new Gradient { mode = GradientMode.Fixed };
            colors.SetKeys(new[] { new GradientColorKey(Palette.Props, 0.6f), new GradientColorKey(Palette.Walls, 1f) }, // paper colors: candy red + cream
                           new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.15f;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.5f; // paper flutters, it doesn't fly off
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            r.sharedMaterial = ConfettiMaterial();
            string path = dir + "/FX_PaperScraps.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            AssetDatabase.SaveAssets();
            return path;
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    // Critique A2: crisper WebGL image. Mobile tier is the WebGL tier.
    public static string UrpQuality()
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        var so = new SerializedObject(asset);
        so.FindProperty("m_MSAA").intValue = 2;
        so.FindProperty("m_RenderScale").floatValue = 1f;
        so.FindProperty("m_ShadowDistance").floatValue = 10f;
        so.FindProperty("m_SoftShadowsSupported").boolValue = true;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        return $"MSAA {asset.msaaSampleCount}, scale {asset.renderScale}, shadows {asset.shadowDistance} m";
    }

    // FX_PartBeam: a soft gold light column with rising sparkles, so scattered toy parts can be spotted across rooms.
    // Parent one to each part (pivot at the floor). No collider, no shadows, one transparent mesh + one small particle system.
    public static string PartBeam()
    {
        const string path = "Assets/Art/Prefabs/FX_PartBeam.prefab";
        const string matPath = MatDir + "/M_Beam.mat";
        var beamMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!beamMat) { beamMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(beamMat, matPath); }
        beamMat.SetFloat("_Surface", 1f); beamMat.SetFloat("_Blend", 1f);   // additive: glows without darkening what's behind it
        beamMat.SetFloat("_ZWrite", 0f);
        beamMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        beamMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        beamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        beamMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        beamMat.SetOverrideTag("RenderType", "Transparent");
        beamMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.45f, 0.22f));
        beamMat.EnableKeyword("_EMISSION");
        beamMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        beamMat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.4f) * 0.8f);
        EditorUtility.SetDirty(beamMat);

        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("FX_PartBeam");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Beam";
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0, 1.4f, 0);
            beam.transform.localScale = new Vector3(0.28f, 1.4f, 0.28f);   // 2.8 m column
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            var r = beam.GetComponent<MeshRenderer>();
            r.sharedMaterial = beamMat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;

            var sp = new GameObject("Sparkles");
            sp.transform.SetParent(root.transform, false);
            sp.transform.localRotation = Quaternion.Euler(-90, 0, 0);   // emit upward
            var ps = sp.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = 1.8f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.Accent, Color.white);
            main.maxParticles = 40; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 14f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.18f;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
            var pr = sp.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Snowflake.mat") ?? ConfettiMaterial();
            pr.shadowCastingMode = ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        AssetDatabase.SaveAssets();
        return path;
    }

    // Chunky confetti burst for ScorePop: little cubes in palette colors that pop up, tumble and fall. Prefab only, no scene.
    public static string ConfettiPrefab()
    {
        const string path = "Assets/Art/Resources/FX/FX_Confetti.prefab";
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
