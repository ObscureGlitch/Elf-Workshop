using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Particle & UI design's builder (vault/Design/UI.md §2, ART_DIRECTION v2 §8). Never edits other lanes' builders.
//   unity command script run --file AgentScripts/UiStyle.cs --entry UiStyle.Fonts         SDF assets + TMP default
//   unity command script run --file AgentScripts/UiStyle.cs --entry UiStyle.ApplyPrefabs  swap every prefab's text to the new fonts
//   unity command script run --file AgentScripts/UiStyle.cs --entry UiStyle.ApplyScenes   same for every scene (run after the scene split)
// Rule: number-only text -> Nunito ExtraBold (tabular digits); headings (UI size >= 40, or world-space signs) -> Fredoka Bold;
// everything else -> Nunito ExtraBold. The fonts are already heavy, so faux bold is cleared. Outline material presets map across.
public static class UiStyle
{
    const string Dir = "Assets/Art/Fonts";
    public const string Display = "Fredoka-Bold", DisplaySemi = "Fredoka-SemiBold", Body = "Nunito-ExtraBold";
    // ASCII + Latin-1 + the typographic marks UI Text.md uses.
    const string Chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~"
        + "¡¢£¤¥¦§¨©ª«¬®¯°±²³´µ¶·¸¹º»¼½¾¿ÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖ×ØÙÚÛÜÝÞßàáâãäåæçèéêëìíîïðñòóôõö÷øùúûüýþÿ"
        + "‘’“”–—…•€™";
    static readonly Regex NumberOnly = new Regex(@"^[\s\d:+\-−x×/·.,%★]*(s|pts|%)?\s*$");

    public static string Fonts()
    {
        var log = new List<string>();
        var display = Make(Display, 90, 2048, log);
        var semi = Make(DisplaySemi, 72, 1024, log);
        var body = Make(Body, 72, 1024, log);
        foreach (var fa in new[] { display, semi }) SetFallback(fa, body);
        SetFallback(body, display);
        foreach (var fa in new[] { display, semi, body }) OutlinePreset(fa);

        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        var so = new SerializedObject(settings);
        so.FindProperty("m_defaultFontAsset").objectReferenceValue = body;
        var fb = so.FindProperty("m_fallbackFontAssets");
        fb.arraySize = 1; fb.GetArrayElementAtIndex(0).objectReferenceValue = display;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        log.Add($"TMP default = {body.name}, global fallback = {display.name}");
        return string.Join("\n", log);
    }

    static TMP_FontAsset Make(string name, int pointSize, int atlas, List<string> log)
    {
        string path = $"{Dir}/{name} SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing) { log.Add($"{name} SDF: exists"); return existing; }
        var font = AssetDatabase.LoadAssetAtPath<Font>($"{Dir}/{name}.ttf");
        var fa = TMP_FontAsset.CreateFontAsset(font, pointSize, pointSize / 8, GlyphRenderMode.SDFAA, atlas, atlas, AtlasPopulationMode.Dynamic, false);
        fa.name = name + " SDF";
        fa.TryAddCharacters(Chars, out string missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static; // baked: no runtime glyph rasterising
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = name + " Atlas"; AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = name + " SDF Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
        EditorUtility.SetDirty(fa);
        log.Add($"{name} SDF: {atlas}² static" + (string.IsNullOrEmpty(missing) ? "" : $", not in font: {missing}"));
        return fa;
    }

    static void SetFallback(TMP_FontAsset fa, TMP_FontAsset fallback)
    {
        fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        EditorUtility.SetDirty(fa);
    }

    // "<font> SDF Outline": chocolate ink outline for text that sits straight on the 3D scene or on gold.
    static Material OutlinePreset(TMP_FontAsset fa)
    {
        string path = $"{Dir}/{fa.name} Outline.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(fa.material); AssetDatabase.CreateAsset(m, path); }
        m.SetColor(ShaderUtilities.ID_OutlineColor, Palette.ElfLeather);
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static string ApplyPrefabs()
    {
        var fonts = Load();
        var log = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Art", "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = 0;
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) if (Restyle(t, fonts, log, path)) n++;
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); log.Add($"{path}: {n} texts"); }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return string.Join("\n", log);
    }

    public static string ApplyScenes()
    {
        var fonts = Load();
        var log = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            int n = 0;
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<TMP_Text>(true))
                    if (!PrefabUtility.IsPartOfPrefabInstance(t) && Restyle(t, fonts, log, path)) n++; // prefab instances follow their prefab
            if (n > 0) EditorSceneManager.SaveScene(scene);
            log.Add($"{path}: {n} texts");
            if (EditorSceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
        }
        return string.Join("\n", log);
    }

    // Prefab-instance overrides that still point at LiberationSans (font or its material) beat the prefab's new font,
    // and a Fredoka font with a LiberationSans material garbles. Remove just those overrides, in nested prefabs and scenes.
    //   --entry UiStyle.StripOldFontOverrides
    public static string StripOldFontOverrides()
    {
        var log = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Art", "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.gameObject != root && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) n += Strip(t.gameObject);
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); log.Add($"{path}: {n} overrides removed"); }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            int n = 0;
            foreach (var go in scene.GetRootGameObjects())
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                    if (PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) n += Strip(t.gameObject);
            if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            log.Add($"{path}: {n} overrides removed");
        }
        return string.Join("\n", log);
    }

    static int Strip(GameObject instanceRoot)
    {
        var mods = PrefabUtility.GetPropertyModifications(instanceRoot);
        if (mods == null) return 0;
        var keep = new List<PropertyModification>();
        foreach (var m in mods)
            if (!(m.objectReference && AssetDatabase.GetAssetPath(m.objectReference).Contains("LiberationSans"))) keep.Add(m);
        int removed = mods.Length - keep.Count;
        if (removed > 0) PrefabUtility.SetPropertyModifications(instanceRoot, keep.ToArray());
        return removed;
    }

    struct Fonts3 { public TMP_FontAsset display, body; public Material displayOutline, bodyOutline; }

    static Fonts3 Load()
    {
        var f = new Fonts3
        {
            display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Dir}/{Display} SDF.asset"),
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{Dir}/{Body} SDF.asset"),
        };
        f.displayOutline = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/{Display} SDF Outline.mat");
        f.bodyOutline = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/{Body} SDF Outline.mat");
        if (!f.display || !f.body || !f.displayOutline || !f.bodyOutline) throw new System.Exception("Run UiStyle.Fonts first");
        return f;
    }

    static bool Restyle(TMP_Text t, Fonts3 f, List<string> log, string where)
    {
        bool outline = t.fontSharedMaterial && (t.fontSharedMaterial.name.Contains("Outline") || t.fontSharedMaterial.IsKeywordEnabled(ShaderUtilities.Keyword_Outline));
        bool world = !(t is TextMeshProUGUI);
        string raw = t.text ?? "";
        bool number = raw.Length > 0 && NumberOnly.IsMatch(raw);
        bool heading = world || t.fontSize >= 40f;
        var font = number ? f.body : heading ? f.display : f.body;
        if (t.font == font && (t.fontStyle & FontStyles.Bold) == 0) return false;
        t.font = font;
        t.fontSharedMaterial = outline ? (font == f.display ? f.displayOutline : f.bodyOutline) : font.material;
        t.fontStyle &= ~FontStyles.Bold;
        if (!world && !heading && t.fontSize < 24f && t.gameObject.activeInHierarchy)
            log.Add($"  small text ({t.fontSize}px) at {where}: {t.name} \"{raw}\"");
        EditorUtility.SetDirty(t);
        return true;
    }

    // "★" (U+2605) isn't in Fredoka or Nunito, so "on pace for 2★" lost its star. TMP falls back to the default sprite
    // asset for missing characters: a one-glyph sprite asset maps U+2605 to our own star art (T_Star). The old default
    // (TMP's emoji sheet) stays as its fallback.  --entry UiStyle.StarGlyph
    public static string StarGlyph()
    {
        const string path = Dir + "/Glyphs SDF Sprites.asset";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/T_Star.png");
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        var so = new SerializedObject(settings);
        var def = so.FindProperty("m_defaultSpriteAsset");
        var old = def.objectReferenceValue as TMP_SpriteAsset;
        var sa = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(path);
        if (!sa)
        {
            sa = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            sa.name = "Glyphs SDF Sprites";
            sa.spriteSheet = tex;
            sa.fallbackSpriteAssets = new List<TMP_SpriteAsset>();
            var glyph = new TMP_SpriteGlyph { index = 0, glyphRect = new UnityEngine.TextCore.GlyphRect(0, 0, tex.width, tex.height),
                metrics = new UnityEngine.TextCore.GlyphMetrics(tex.width, tex.height, 0, tex.height * 0.86f, tex.width * 1.05f), scale = 1f };
            sa.spriteGlyphTable.Add(glyph);
            sa.spriteCharacterTable.Add(new TMP_SpriteCharacter(0x2605, glyph) { name = "star", scale = 1f });
            var mat = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "Glyphs Material" };
            mat.SetTexture(ShaderUtilities.ID_MainTex, tex);
            sa.material = mat;
            AssetDatabase.CreateAsset(sa, path);
            AssetDatabase.AddObjectToAsset(mat, sa);
        }
        if (sa.fallbackSpriteAssets == null) sa.fallbackSpriteAssets = new List<TMP_SpriteAsset>();
        if (old && old != sa && !sa.fallbackSpriteAssets.Contains(old)) sa.fallbackSpriteAssets.Add(old);
        var sso = new SerializedObject(sa); var ver = sso.FindProperty("m_Version");
        if (ver != null && ver.stringValue != "1.1.0") { ver.stringValue = "1.1.0"; sso.ApplyModifiedPropertiesWithoutUndo(); } // else TMP "upgrades" it as legacy
        sa.UpdateLookupTables();
        EditorUtility.SetDirty(sa);
        def.objectReferenceValue = sa;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return $"{path}: U+2605 -> T_Star; TMP default sprite asset (fallback: {(old ? old.name : "none")})";
    }

    // Review shots at any size (Game art gate: 1080p, a 4K crop, 16:10): UI prefabs over the workshop backdrop.
    //   --entry UiStyle.Shots   -> Screenshots/ui_review/<prefab>_<w>x<h>.png
    public static string Shots()
    {
        var log = new List<string>();
        foreach (var p in new[] { "UI_TitleMenu", "UI_Shop", "UI_Cancelled" })
        {
            log.Add(Shot(p, 3840, 2160));
            log.Add(Shot(p, 1920, 1200));
        }
        return string.Join("\n", log);
    }

    public static string ShotsHud() => string.Join("\n", Shot("UI_HUD", 1920, 1080), Shot("UI_Pause", 1920, 1080), Shot("UI_Settings", 1920, 1080),
        Shot("UI_HUD", 1920, 1200), Shot("UI_Settings", 3840, 2160));

    public static string Shot(string prefab, int w, int h)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        try
        {
            var camGo = new GameObject("Cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene; cam.targetTexture = rt; cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Backdrop;
            cam.transform.position = new Vector3(0, 1f, -2f);
            var env = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Env_Workshop.prefab");
            if (env) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene((GameObject)PrefabUtility.InstantiatePrefab(env), scene);
            var light = new GameObject("Key").AddComponent<Light>(); light.type = LightType.Directional; light.color = Palette.KeyLight;
            light.transform.rotation = Quaternion.Euler(45, -30, 0); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var canvasGo = new GameObject("Canvas", typeof(RectTransform)); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasGo, scene);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>(); // the game's scaler (UI.md §2)
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/UI/{prefab}.prefab"));
            go.transform.SetParent(canvasGo.transform, false);
            if (go.GetComponent<Canvas>()) // overlay-canvas prefabs are saved at scale 0 / size 0; Unity sizes them at runtime
            {
                var r = (RectTransform)go.transform;
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; r.anchoredPosition = Vector2.zero; r.localScale = Vector3.one;
            }
            if (prefab == "UI_HUD") SampleHud(go.transform); // preview copy only, never saved
            // ScaleWithScreenSize reads Screen size, not the RT: size the canvas rect by hand for this shot.
            float s = Mathf.Pow(2, Mathf.Lerp(Mathf.Log(w / 1920f, 2), Mathf.Log(h / 1080f, 2), 0.5f));
            canvas.scaleFactor = s; scaler.enabled = false;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null; // release the RT only after the camera lets go
            System.IO.Directory.CreateDirectory("Screenshots/ui_review");
            string path = $"Screenshots/ui_review/{prefab}_{w}x{h}.png";
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }
        finally { cam_cleanup(rt); EditorSceneManager.ClosePreviewScene(scene); }
    }

    // Mid-round sample state for HUD shots, strings from vault/Design/UI Text.md.
    static void SampleHud(Transform hud)
    {
        void Set(string n, string text) { foreach (var t in hud.GetComponentsInChildren<TMP_Text>(true)) if (t.name == n) t.text = text; } // texts may sit inside chips
        Set("RoundText", "Round 2 of 5"); Set("ScoresText", "Gold Elf  120\nRed Elf  90");
        Set("HintText", "Parts glow. Follow the light beams!");
        Set("TimerText", "0:12<size=60%>  par 0:30</size>");
        foreach (var n in new[] { "UI_Crosshair", "UI_Inventory", "UI_QuotaBar" }) { var t = hud.Find(n); if (t) t.gameObject.SetActive(true); }
        var strip = hud.Find("StageStrip"); if (strip) strip.gameObject.SetActive(true); // shows on the first stage in play
    }

    static void cam_cleanup(RenderTexture rt) { RenderTexture.active = null; rt.Release(); Object.DestroyImmediate(rt); }

    // Self-check for the classifier (run: --entry UiStyle.Check).
    public static string Check()
    {
        string[] nums = { "120", "48s", "+20", "2:05", "x0.85", "134 pts" };
        string[] words = { "Buy · 40", "Santa's Shop", "Round 2 of 5", "Solo", "3 of 5" };
        var bad = new List<string>();
        foreach (var s in nums) if (!NumberOnly.IsMatch(s)) bad.Add("should be number: " + s);
        foreach (var s in words) if (NumberOnly.IsMatch(s)) bad.Add("should be words: " + s);
        return bad.Count == 0 ? "ok" : string.Join("\n", bad);
    }
}
