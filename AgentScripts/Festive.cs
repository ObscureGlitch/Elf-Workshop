using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;

// Festive lighting pass (user, 16:45: "the map feels too sad, empty, and depressing"): brighter, warmer ambient,
// a warmer key light, strong bloom so the emissive string lights glow, and a warm, saturated grade.
// Shot() renders the OPEN scene (real ambient + post, unlike ArtReview's preview scenes) from the hall.
//   unity command script run --file AgentScripts/Festive.cs --entry Festive.Shot  (before)
//   unity command script run --file AgentScripts/Festive.cs --entry Festive.Apply
public static class Festive
{
    // ART_DIRECTION v2 §6: cool moonlight key, warmth from practical lights, gradient ambient (shadows blue, light gold),
    // post that only finishes the image: SMH split, bloom, linear fog from 10 m, vignette, thin film grain. No warm grade.
    static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

    public static string ApplyV2()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                l.color = Hex("#8FA0D0"); l.intensity = 0.75f;   // AR6: brighter l.shadows = LightShadows.Soft; l.shadowStrength = 0.8f;
                l.transform.rotation = Quaternion.Euler(38f, 160f, 0f);   // through the south windows, low and long
            }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("#7A8AB0");   // AR6 (Art-Pass-Fuller.md 1): ambient x1.35, "a bit too dark"
        RenderSettings.ambientEquatorColor = Hex("#C9A882");
        RenderSettings.ambientGroundColor = Hex("#A8785A");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 70f;   // the 12 m hub greyed out at 10 m
        RenderSettings.fogColor = Hex("#6E5A7A");

        var profile = Object.FindAnyObjectByType<Volume>().sharedProfile;
        T Get<T>() where T : VolumeComponent => profile.TryGet(out T c) ? c : profile.Add<T>(true);
        var tone = Get<Tonemapping>(); tone.active = true; tone.mode.Override(TonemappingMode.Neutral);
        var bloom = Get<Bloom>(); bloom.active = true;
        bloom.threshold.Override(0.9f); bloom.intensity.Override(0.4f); bloom.scatter.Override(0.6f); bloom.tint.Override(Color.white);
        var color = Get<ColorAdjustments>(); color.active = true;
        color.postExposure.Override(0.65f);   // AR6: was 0.45 (0.8 washed the kitchen out) color.saturation.Override(16f); color.contrast.Override(6f); color.colorFilter.Override(Color.white);
        if (profile.TryGet(out WhiteBalance wb)) { wb.temperature.Override(0f); wb.tint.Override(0f); wb.active = false; }
        var smh = Get<ShadowsMidtonesHighlights>(); smh.active = true;
        smh.shadows.Override(new Vector4(0.92f, 0.96f, 1.12f, 0f));      // shadows toward blue
        smh.highlights.Override(new Vector4(1.06f, 1.0f, 0.92f, 0f));    // highlights slightly warm
        smh.midtones.Override(new Vector4(1.03f, 1.0f, 0.95f, 0f));      // v2.1 warmth: midtones lean gold so floors and walls stay cozy
        var vig = Get<Vignette>(); vig.active = true; vig.intensity.Override(0.2f); vig.color.Override(Hex("#1A1F33"));
        var grain = Get<FilmGrain>(); grain.active = true; grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.12f);
        foreach (var c in profile.components) EditorUtility.SetDirty(c);   // the jam exposure bump never saved: dirty each component
        EditorUtility.SetDirty(profile);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        return "v2 light + post applied";
    }

    public static string Apply()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.color = new Color(1f, 0.91f, 0.8f); l.intensity = 1.4f; }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.86f, 0.82f, 0.76f);      // warm cream from above
        RenderSettings.ambientEquatorColor = new Color(0.80f, 0.68f, 0.55f);  // gold at eye level
        RenderSettings.ambientGroundColor = new Color(0.38f, 0.27f, 0.21f);   // warm wood bounce

        var vol = Object.FindAnyObjectByType<Volume>();
        var profile = vol.sharedProfile;
        T Get<T>() where T : VolumeComponent => profile.TryGet(out T c) ? c : profile.Add<T>(true);
        var bloom = Get<Bloom>(); bloom.active = true;
        bloom.threshold.Override(0.85f); bloom.intensity.Override(1.1f); bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(1f, 0.88f, 0.7f));
        var color = Get<ColorAdjustments>(); color.active = true;
        color.postExposure.Override(0.25f); color.saturation.Override(14f); color.contrast.Override(8f);
        color.colorFilter.Override(Color.white);
        var wb = Get<WhiteBalance>(); wb.active = true; wb.temperature.Override(5f); wb.tint.Override(0f);
        var vig = Get<Vignette>(); vig.active = true; vig.intensity.Override(0.18f); vig.color.Override(new Color(0.25f, 0.1f, 0.05f));
        EditorUtility.SetDirty(profile);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        return "festive light + post applied";
    }

    // Keep the 27 s loop small for WebGL: mono, Vorbis ~50, compressed in memory.
    public static string MusicImport()
    {
        const string path = "Assets/Art/Audio/Resources/music_festive.wav";
        AssetDatabase.ImportAsset(path);
        var imp = (AudioImporter)AssetImporter.GetAtPath(path);
        if (!imp) return "missing " + path;
        imp.forceToMono = true;
        imp.loadInBackground = true;
        var st = imp.defaultSampleSettings;
        st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.5f;
        imp.defaultSampleSettings = st;
        imp.SaveAndReimport();
        return "music import set";
    }

    // Title menu, edited in place (keeps fileIDs): "spray" hint -> "fold", plus an ElfCount label mirroring Input_Code.
    public static string TitleExtras()
    {
        const string path = "Assets/Art/Prefabs/UI/UI_TitleMenu.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var spray = root.transform.Find("Controls/spray");
            if (spray) { spray.name = "fold"; spray.GetComponent<TMPro.TMP_Text>().text = "fold"; }
            if (!root.transform.Find("ElfCount"))
            {
                var src = root.transform.Find("Controls/fold") ?? root.transform.Find("Controls/grab");
                var ec = Object.Instantiate(src.gameObject, root.transform);
                ec.name = "ElfCount";
                var rt = (RectTransform)ec.transform;
                rt.anchoredPosition = new Vector2(-330, -330); rt.sizeDelta = new Vector2(240, 60);
                var t = ec.GetComponent<TMPro.TMP_Text>(); t.text = "2 elves"; t.fontSize = 34;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "title extras";
    }

    public static string Check()
    {
        var riders = Object.FindObjectsByType<ElfWorkshop.BeltRiders>(FindObjectsSortMode.None);
        var names = string.Join(",", System.Array.ConvertAll(riders, r => r.name));
        int stations = 0; foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Station_")) stations++;
        var hud = new System.Text.StringBuilder();
        foreach (var n in new[] { "UI_Inventory", "UI_QuotaBar", "UI_Shop", "UI_Cancelled", "UI_TitleMenu" })
        {
            bool found = false;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == n && t.gameObject.scene.IsValid()) { found = true; break; }
            hud.Append(n).Append(found ? " ok; " : " MISSING; ");
        }
        EditorSceneManager.SaveOpenScenes();
        return $"riders[{riders.Length}]: {names} | stations {stations} | {hud} | scene {EditorSceneManager.GetActiveScene().path} dirty={EditorSceneManager.GetActiveScene().isDirty}";
    }

    // Edit-mode preview of the decor belt riders (runs BeltRiders.Start/Update by reflection, then removes the riders; scene not saved).
    public static string ShotRiders()
    {
        var made = new System.Collections.Generic.List<GameObject>();
        foreach (var r in Object.FindObjectsByType<ElfWorkshop.BeltRiders>(FindObjectsSortMode.None))
        {
            int before = r.transform.childCount;
            typeof(ElfWorkshop.BeltRiders).GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(r, null);
            typeof(ElfWorkshop.BeltRiders).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(r, null);
            for (int i = before; i < r.transform.childCount; i++) made.Add(r.transform.GetChild(i).gameObject);
        }
        var go = new GameObject("RiderCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(new Vector3(-8.6f, 1.6f, -2.5f), Quaternion.Euler(-14f, -48f, 0f));
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes("Screenshots/festive_riders.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
        finally
        {
            Object.DestroyImmediate(go);
            foreach (var m in made) Object.DestroyImmediate(m);
            EditorSceneManager.GetActiveScene();
        }
        return $"riders shot, {made.Count} temp riders removed";
    }

    // New wing: one shot per room (real scene, with post).
    public static string RoomShots()
    {
        Pose("Screenshots/room_living.png", new Vector3(-12.8f, 1.5f, -4.3f), Quaternion.Euler(8f, -55f, 0f));
        Pose("Screenshots/room_kitchen.png", new Vector3(-12.9f, 1.5f, -5.8f), Quaternion.Euler(10f, -122f, 0f));
        Pose("Screenshots/room_postal.png", new Vector3(12.9f, 1.5f, -5.8f), Quaternion.Euler(10f, 128f, 0f));
        return "room shots";
    }

    static void Pose(string path, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject("RoomCam") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f;
            go.transform.SetPositionAndRotation(pos, rot);
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
        finally { Object.DestroyImmediate(go); }
    }

    // FX_PartBeam gets the PartBeacon (icy column, floor ring, bobbing part icon); NightFlow may also call SetIcon.
    public static string Beacon()
    {
        const string path = "Assets/Art/Prefabs/FX_PartBeam.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!root.GetComponent<ElfWorkshop.PartBeacon>()) root.AddComponent<ElfWorkshop.PartBeacon>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "beacon on FX_PartBeam";
    }

    // Edit-mode preview of a beacon over the hall floor (Awake + LateUpdate by hand), then removed.
    public static string ShotBeacon()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/FX_PartBeam.prefab");
        var b = (GameObject)Object.Instantiate(src, new Vector3(-5.0f, 0.02f, -2.6f), Quaternion.identity);
        try
        {
            var pb = b.GetComponent<ElfWorkshop.PartBeacon>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(ElfWorkshop.PartBeacon).GetMethod("Awake", flags).Invoke(pb, null);
            var icon = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/Parts/T_Part_Toy_BlockTower_BigBlock.png");
            foreach (var o in icon) if (o is Sprite sp) pb.SetIcon(sp);
            typeof(ElfWorkshop.PartBeacon).GetMethod("LateUpdate", flags).Invoke(pb, null);
            Pose("Screenshots/part_beacon.png", new Vector3(2.0f, 1.0f, -3.4f), Quaternion.Euler(-4f, -84f, 0f));
        }
        finally { Object.DestroyImmediate(b); }
        return "beacon shot";
    }

    // Morning board for the user: the SAME camera spots before and after every art pass.
    const string Board = "D:/Mini Gamejam/art-staging/morning-board";
    public static string ShotArch()
    {
        Pose("D:/Mini Gamejam/art-staging/morning-board/arch_to_hub_after.png", new Vector3(0f, 1.0f, 3.0f), Quaternion.Euler(4f, 180f, 0f));
        Pose("D:/Mini Gamejam/art-staging/morning-board/kitchen_door_after.png", new Vector3(-16.5f, 1.0f, -11.8f), Quaternion.Euler(4f, 90f, 0f));
        return "arch shots";
    }

    public static string BoardBefore() => BoardShots("before");
    public static string BoardAfter() => BoardShots("after");
    public static string BoardAR6Before() => BoardShots("ar6_before");
    public static string BoardAR6After() => BoardShots("ar6_after");

    static string BoardShots(string tag)
    {
        if (!GameObject.Find("Env_Workshop")) EditorSceneManager.OpenScene("Assets/Scenes/Workshop.unity", OpenSceneMode.Single);
        Directory.CreateDirectory(Board);
        Pose($"{Board}/hall_{tag}.png", new Vector3(10.0f, 1.7f, -4.3f), Quaternion.Euler(6f, -60f, 0f));
        Pose($"{Board}/kitchen_{tag}.png", new Vector3(-12.9f, 1.5f, -5.8f), Quaternion.Euler(10f, -122f, 0f));
        Pose($"{Board}/belt_{tag}.png", new Vector3(1.0f, 1.6f, 5.6f), Quaternion.Euler(8f, 55f, 0f));
        Pose($"{Board}/bench_{tag}.png", new Vector3(-2.5f, 1.0f, -1.7f), Quaternion.Euler(18f, 0f, 0f));   // first-person at station 2
        var elfSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Elf_P1.prefab");
        var elf = (GameObject)Object.Instantiate(elfSrc, new Vector3(-6.0f, 0f, -3.2f), Quaternion.Euler(0, 200, 0));
        try { Pose($"{Board}/elf_{tag}.png", new Vector3(-5.6f, 1.05f, -4.6f), Quaternion.Euler(4f, -15f, 0f)); }
        finally { Object.DestroyImmediate(elf); }
        return "board " + tag;
    }

    public static string ShotAfter() => Shot("Screenshots/festive_hall.png");
    public static string ShotBefore() => Shot("Screenshots/festive_hall_before.png");

    static string Shot(string path)
    {
        string[] views = { "hall", "belt" };
        var poses = new[] { (new Vector3(10.0f, 1.7f, -4.3f), Quaternion.Euler(6f, -60f, 0f)), (new Vector3(1.0f, 1.6f, 5.6f), Quaternion.Euler(8f, 55f, 0f)) };
        for (int i = 0; i < poses.Length; i++)
        {
            var go = new GameObject("FestiveShotCam") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f;
                go.transform.SetPositionAndRotation(poses[i].Item1, poses[i].Item2);
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null; cam.targetTexture = null;
                Directory.CreateDirectory("Screenshots");
                File.WriteAllBytes(path.Replace("_hall", "_" + views[i]), tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            finally { Object.DestroyImmediate(go); }
        }
        return path;
    }
}
