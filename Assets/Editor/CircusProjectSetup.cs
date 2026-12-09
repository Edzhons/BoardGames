using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// One-click project setup: texture imports, generated font/materials/animators, the CircusAssets registry,
/// both game scenes (Circus and LuckyStrip), main menu fixes, player settings and the Windows build.
/// Menu: Tools → Board Games. Command line: -executeMethod CircusProjectSetup.SetupAndBuild
/// </summary>
public static class CircusProjectSetup
{
    const string RegistryPath = "Assets/Resources/CircusAssets.asset";
    const string MaterialFolder = "Assets/Materials/Circus";
    const string RaceScenePath = "Assets/Scenes/Circus.unity";
    const string LuckyStripScenePath = "Assets/Scenes/LuckyStrip.unity";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string BuildFolder = "Build/Windows";
    const string BuildPath = BuildFolder + "/BoardGames.exe";
    const string PreviewFolder = "Assets/Sprites/Previews";
    static readonly string[] BuildScenes = { MenuScenePath, RaceScenePath, LuckyStripScenePath };
    const string GuiSheet = "Assets/Sprites/2D Casual UI/Sprite/GUI.png";
    const string UiKitFolder = "Assets/Sprites/UI Kit";
    const string TextureFolder = "Assets/Textures/Circus";
    const string SunsetSky = "Assets/Customizable Skybox/Stylized Sky/Materials/Sunset1.mat";

    static readonly string[] CharacterNames = { "Grim Reaper", "Fallen Angel", "Dark Angel", "Golem", "Orc", "Knight", "Ranger" };
    static readonly string[] CharacterKeys = { "TheReaper", "FallenAngel1", "FallenAngel2", "Golem", "Orc", "Warrior1", "Warrior2" };
    static readonly string[] CharacterRoots =
    {
        "Assets/Sprites/Characters/EvilMan",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_1",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_2",
        "Assets/Sprites/Characters/Golem",
        "Assets/Sprites/Characters/Orc",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_1",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_2"
    };
    static readonly string[][] AnimationFolders =
    {
        // idle, walk, emote, hurt (relative to the character root)
        new[] { "Idle Blinking", "Walking", "Kicking", "Hurt" },
        new[] { "Idle Blinking", "Walking", "Slashing", "Hurt" },
        new[] { "Idle Blinking", "Walking", "Throwing", "Hurt" },
        new[] { "Idle Blinking", "Walking", "Kicking", "Hurt" },
        new[] { "Idle Blinking", "Walking", "Throwing", "Hurt" },
        new[] { "Idle Blinking", "Walk", "Attack_1", "Hurt" },
        new[] { "Idle Blinking", "Walk", "Attack_1", "Hurt" },
    };

    [MenuItem("Tools/Board Games/Setup Project")]
    public static void Setup()
    {
        ConfigureImports();
        AssetDatabase.Refresh();
        var registry = BuildRegistry();
        BuildRaceScene();
        BuildLuckyStripScene();
        FixMainMenu(registry);
        ConfigurePlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("Circus setup complete.");
    }

    [MenuItem("Tools/Board Games/Setup Project And Build Windows")]
    public static void SetupAndBuild()
    {
        Setup();
        Build();
    }

    [MenuItem("Tools/Board Games/Build Windows")]
    public static void Build()
    {
        // Start from an empty folder so files of the old "Circus Islands" build don't linger next to the new exe.
        if (Directory.Exists(BuildFolder)) Directory.Delete(BuildFolder, true);
        Directory.CreateDirectory(BuildFolder);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = BuildScenes,
            locationPathName = BuildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Windows build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
        Debug.Log("Built " + Path.GetFullPath(BuildPath) + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
    }

    // ── Imports ──────────────────────────────────────────────────────────────
    static void ConfigureImports()
    {
        foreach (var path in Directory.GetFiles(UiKitFolder, "*.png"))
        {
            string file = Path.GetFileNameWithoutExtension(path);
            Vector4 border = file.StartsWith("button") ? new Vector4(56, 52, 56, 52) : file.StartsWith("panel") ? new Vector4(96, 96, 96, 96) : Vector4.zero;
            SpriteImport(path.Replace('\\', '/'), border);
        }
        SpriteImport(TextureFolder + "/swirl.png", Vector4.zero);
        SpriteImport(TextureFolder + "/glow_ring.png", Vector4.zero);
        SpriteImport(TextureFolder + "/soft_dot.png", Vector4.zero);
        if (AssetDatabase.IsValidFolder(PreviewFolder))
            foreach (var path in Directory.GetFiles(PreviewFolder, "*.png")) SpriteImport(path.Replace('\\', '/'), Vector4.zero);
        foreach (var name in new[] { "checker", "tent_stripes", "water" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(TextureFolder + "/" + name + ".png");
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        for (int i = 0; i < CharacterRoots.Length; i++)
            foreach (var folder in AnimationFolders[i]) EnsureSprites(CharacterRoots[i] + "/" + folder);
    }

    static void SpriteImport(string path, Vector4 border)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) { Debug.LogError("Missing texture " + path); return; }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = border;
        importer.spritePixelsPerUnit = 100;
        importer.SaveAndReimport();
    }

    static void EnsureSprites(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) { Debug.LogError("Missing animation folder " + folder); return; }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }

    static Sprite[] Frames(string folder) =>
        AssetDatabase.FindAssets("t:Sprite", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .OrderBy(p => p, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(s => s != null).ToArray();

    // ── Registry ─────────────────────────────────────────────────────────────
    static CircusAssets BuildRegistry()
    {
        EnsureFolder("Assets", "Resources");
        var registry = AssetDatabase.LoadAssetAtPath<CircusAssets>(RegistryPath);
        if (registry == null) { registry = ScriptableObject.CreateInstance<CircusAssets>(); AssetDatabase.CreateAsset(registry, RegistryPath); }

        var gui = AssetDatabase.LoadAllAssetsAtPath(GuiSheet).OfType<Sprite>().ToDictionary(s => s.name);
        Sprite G(int i) => gui.TryGetValue("GUI_" + i, out var s) ? s : throw new Exception("GUI_" + i + " missing");
        Sprite Kit(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(UiKitFolder + "/" + name + ".png") ?? throw new Exception("UI kit sprite missing: " + name);

        registry.panelYellow = Kit("panel_yellow"); registry.panelCream = Kit("panel_cream"); registry.panelBlue = Kit("panel_blue"); registry.panelPurple = Kit("panel_purple"); registry.panelPink = Kit("panel_pink");
        registry.buttonGreen = Kit("button_green"); registry.buttonOrange = Kit("button_orange"); registry.buttonRed = Kit("button_red"); registry.buttonBlue = Kit("button_blue");
        registry.buttonPurple = Kit("button_purple"); registry.buttonTeal = Kit("button_teal"); registry.buttonYellow = Kit("button_yellow");
        registry.circleGreen = Kit("circle_green"); registry.circleOrange = Kit("circle_orange"); registry.circleRed = Kit("circle_red"); registry.circleBlue = Kit("circle_blue");
        registry.circlePurple = Kit("circle_purple"); registry.circleTeal = Kit("circle_teal"); registry.circleYellow = Kit("circle_yellow");
        registry.ribbon = G(68); registry.sliderBack = G(23); registry.sliderFill = G(19);
        registry.medalGold = G(4); registry.medalSilver = G(5); registry.medalBronze = G(6);
        registry.iconLock = G(0); registry.iconPerson = G(1); registry.iconFlag = G(3); registry.iconHeart = G(20); registry.iconCoin = G(21); registry.iconDiamond = G(22);
        registry.iconStar = G(24); registry.iconLightning = G(26); registry.iconClock = G(31); registry.iconPlay = G(33); registry.iconPause = G(34); registry.iconRestart = G(35);
        registry.iconList = G(36); registry.iconInfo = G(42); registry.iconGear = G(43); registry.iconWhiteStar = G(45); registry.iconQuestion = G(46); registry.iconMusic = G(47);
        registry.iconSound = G(48); registry.iconGamepad = G(51); registry.iconFastForward = G(54); registry.iconArrow = G(55); registry.iconPlus = G(60); registry.iconMinus = G(61);
        registry.iconTrophy = G(62); registry.iconExclamation = G(64); registry.iconPeople = G(65); registry.iconCheck = G(66); registry.iconCross = G(67);

        registry.headingFont = EnsureFont("Baloo2-ExtraBold.ttf", "Baloo2 ExtraBold SDF");
        registry.bodyFont = EnsureFont("Baloo2-SemiBold.ttf", "Baloo2 SemiBold SDF");
        var tmpSettings = new SerializedObject(TMP_Settings.instance);
        tmpSettings.FindProperty("m_defaultFontAsset").objectReferenceValue = registry.bodyFont;
        tmpSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(TMP_Settings.instance);

        // Characters
        registry.characters = new CircusAssets.Character[CharacterRoots.Length];
        for (int i = 0; i < CharacterRoots.Length; i++)
        {
            var idle = Frames(CharacterRoots[i] + "/" + AnimationFolders[i][0]);
            var walk = Frames(CharacterRoots[i] + "/" + AnimationFolders[i][1]);
            registry.characters[i] = new CircusAssets.Character
            {
                displayName = CharacterNames[i],
                portrait = idle.FirstOrDefault(),
                idleFrames = idle,
                walkFrames = walk,
                controller = BuildAnimator(i)
            };
        }

        // Audio
        const string Ui = "Assets/Sounds/Free UI Click Sound Effects Pack/AUDIO/";
        AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new Exception("Missing audio " + path);
        registry.musicTracks = new[] { "Happy", "Forest", "Mystery", "Space Walk", "Darkness" }.Select(n => Clip("Assets/Sounds/Casual & Relaxing Game Music/" + n + ".wav")).ToArray();
        registry.click = Clip(Ui + "Button/SFX_UI_Button_Organic_Plastic_Thin_Select_1.wav");
        registry.hover = Clip(Ui + "Plastic/SFX_UI_Click_Organic_Plastic_Soft_Generic_1.wav");
        registry.back = Clip(Ui + "Button/SFX_UI_Button_Organic_Plastic_Thin_Negative_Back_1.wav");
        registry.toggle = Clip(Ui + "Pop/SFX_UI_Click_Designed_Pop_Open_1.wav");
        registry.diceShake = Clip("Assets/Sounds/ShakingDice.mp3");
        registry.diceHit = Clip(Ui + "Wooden/SFX_UI_Click_Organic_Wooden_Select_1.wav");
        registry.hop = Clip(Ui + "Wooden/SFX_UI_Click_Organic_Wooden_Thin_1.wav");
        registry.good = Clip(Ui + "Pop/SFX_UI_Click_Designed_Pop_Mallet_Open_1.wav");
        registry.bad = Clip(Ui + "Crispy/SFX_UI_Click_Organic_Crispy_Negative_Error_1.wav");
        registry.coin = Clip(Ui + "Plastic/SFX_UI_Click_Designed_Plastic_Pop_Coin_Generic_1.wav");
        registry.cannon = Clip("Assets/Sounds/Generated/cannon_boom.wav");
        registry.whoosh = Clip("Assets/Sounds/Generated/magic_whoosh.wav");
        registry.splash = Clip("Assets/Sounds/Generated/splash.wav");
        registry.win = Clip("Assets/Sounds/Generated/win_fanfare.wav");
        registry.boing = Clip("Assets/Sounds/Generated/boing.wav");
        registry.slip = Clip("Assets/Sounds/Generated/slip.wav");
        registry.chips = Clip("Assets/Sounds/Generated/chips.wav");
        registry.siren = Clip("Assets/Sounds/Generated/siren.wav");
        registry.slotSpin = Clip("Assets/Sounds/Generated/slot_tick.wav");

        // Cursors (the same textures the main menu's CursorScript uses)
        registry.cursorDefault = Cursor("8ea795c067613354898068091ffc7130");
        registry.cursorHover = Cursor("6fdfcd4167ed5e7488584241bb671bb2");
        registry.cursorClick = Cursor("44a99ee545fd8ba46a452b12c1f9378b");

        // World
        EnsureFolder("Assets/Materials", "Circus");
        registry.litTemplate = EnsureMaterial("Circus Lit Template", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", .2f); });
        registry.glowTemplate = EnsureMaterial("Circus Glow Template", "Universal Render Pipeline/Lit", m =>
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", Color.white);
            m.SetFloat("_Smoothness", .6f);
        });
        var softDot = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/soft_dot.png");
        registry.particleMaterial = EnsureMaterial("Circus Particles", "Sprites/Default", m => { m.mainTexture = softDot; });
        registry.grassTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game Buffs/Free Stylized Textures/Textures/Grass_37/Grass_37_Albedo.png");
        registry.sandTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game Buffs/Free Stylized Textures/Textures/Rippled_Sand_2/Rippled_Sand_2_Albedo.png");
        registry.checkerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/checker.png");
        registry.stripeTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/tent_stripes.png");
        var water = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/water.png");
        registry.waterMaterial = EnsureMaterial("Circus Water", "Universal Render Pipeline/Lit", m =>
        {
            m.SetTexture("_BaseMap", water);
            m.SetTextureScale("_BaseMap", new Vector2(24, 24));
            m.SetColor("_BaseColor", new Color(.85f, .95f, 1f));
            m.SetFloat("_Smoothness", .85f);
        });
        registry.diceMaterial = EnsureMaterial("Circus Dice", "Universal Render Pipeline/Lit", m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Dice_6/Textures/512/Plastic Glossy Pure write/Dice_d6_Albedo.png"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Dice_6/Textures/512/Plastic Glossy Pure write/Dice_d6_Normal.png");
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", .75f);
        });
        registry.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Customizable Skybox/Stylized Sky/Materials/Day3.mat");
        registry.skyboxSunset = AssetDatabase.LoadAssetAtPath<Material>(SunsetSky);
        // Pictures of each board for the game cards on the character select screen (made from QA screenshots)
        registry.previewCircus = AssetDatabase.LoadAssetAtPath<Sprite>(PreviewFolder + "/circus.png");
        registry.previewLuckyStrip = AssetDatabase.LoadAssetAtPath<Sprite>(PreviewFolder + "/luckystrip.png");
        registry.dicePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Dice_6/Prefabs/Dice_d6_Plastic Glossy Pure write.prefab");
        registry.decorIsland = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Customizable Skybox/Model/Low Poly Island.fbx");
        registry.shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/SugerWorld/Environment/Shadow.png");
        registry.swirlSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TextureFolder + "/swirl.png");
        registry.glowRingSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TextureFolder + "/glow_ring.png");
        registry.cloudSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Cartoon_Clouds_Set_Transparent_PNG_Clip_Art_Image.png").OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();

        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssets();
        return registry;
    }

    static Texture2D Cursor(string guid) => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));

    const string FontFolder = "Assets/Fonts/Baloo 2";
    const int FontAtlasSize = 2048;
    /// <summary>Every letter the game needs, including all Latvian diacritics (garumzīmes un mīkstinājumi).</summary>
    const string FontCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'\"-–−+×/()#%&*<>[]_=·•→←↑↓…"
        + "ĀāČčĒēĢģĪīĶķĻļŅņŠšŪūŽžÕõÄäÖöÜü";

    /// <summary>
    /// Creates (once) a dynamic TextMeshPro font asset for a Baloo 2 weight. Baloo 2 covers the full Latin Extended-A
    /// range, so Latvian names like "Līga" or "Ķēniņš" render in the same style as the rest.
    /// </summary>
    static TMP_FontAsset EnsureFont(string file, string assetName)
    {
        string path = FontFolder + "/" + assetName + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        // One big atlas page: extra pages made in the editor would not be saved into the asset and render as nothing
        if (asset != null && (asset.atlasWidth != FontAtlasSize || asset.isMultiAtlasTexturesEnabled)) { AssetDatabase.DeleteAsset(path); asset = null; }
        if (asset == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + "/" + file) ?? throw new Exception("Missing font " + file);
            asset = TMP_FontAsset.CreateFontAsset(font, 80, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, FontAtlasSize, FontAtlasSize, AtlasPopulationMode.Dynamic, false);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, path);
            asset.atlasTextures[0].name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
        }
        // Baloo 2 has very tall line metrics (1.6 em). The UI was laid out for ~1.15 em lines, so tighten them while
        // keeping room above capitals for Latvian marks (Ā Č Ē …) and below for cedillas (Ģ Ķ Ļ Ņ).
        var face = asset.faceInfo;
        face.ascentLine = face.pointSize * .86f;
        face.descentLine = -face.pointSize * .28f;
        face.lineHeight = face.pointSize * 1.16f;
        asset.faceInfo = face;
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fallback != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        if (!asset.TryAddCharacters(FontCharacters, out string missing) && !string.IsNullOrEmpty(missing)) Debug.LogWarning(assetName + " is missing: " + missing);
        // Outlines are a shader_feature in the SDF shader: keep the variant alive in builds by enabling it on the
        // font's own material (width 0 looks identical); UiKit.ApplyOutline clones this material per outline width.
        asset.material.EnableKeyword("OUTLINE_ON");
        EditorUtility.SetDirty(asset.material);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    /// <summary>
    /// The main menu buttons came with their captions painted into sprites in other fonts. They are replaced by real
    /// text in the game font, so every word on screen uses the same typeface.
    /// </summary>
    static void ReplaceButtonLabelImages(CircusAssets registry)
    {
        var captions = new (string image, string text, Color face, Color outline)[]
        {
            ("StartImage", "START", Color.white, new Color(.13f, .36f, .08f)),
            ("SettingsImage", "SETTINGS", Color.white, new Color(.13f, .36f, .08f)),
            ("LeaderboardImage", "LEADERBOARD", Color.white, new Color(.13f, .36f, .08f)),
            ("ExitImage", "EXIT", new Color(.86f, .12f, .1f), new Color(.35f, .05f, .03f)),
        };
        var all = UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var (imageName, caption, face, outline) in captions)
        {
            var image = all.FirstOrDefault(i => i.name == imageName);
            if (image == null) { Debug.LogWarning("Main menu label image not found: " + imageName); continue; }
            image.enabled = false;
            var labelTransform = image.transform.Find("Label");
            var label = labelTransform != null ? labelTransform.GetComponent<TextMeshProUGUI>() : null;
            if (label == null)
            {
                var go = new GameObject("Label", typeof(RectTransform));
                go.transform.SetParent(image.transform, false);
                label = go.AddComponent<TextMeshProUGUI>();
            }
            var rect = (RectTransform)label.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(-40, -12); rect.offsetMax = new Vector2(40, 12);
            label.text = caption;
            label.font = registry.headingFont;
            label.color = face;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true; label.fontSizeMin = 20; label.fontSizeMax = 64;
            label.raycastTarget = false;
            string materialPath = FontFolder + "/Materials/Menu button " + caption + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(registry.headingFont.material); AssetDatabase.CreateAsset(material, materialPath); }
            material.CopyPropertiesFromMaterial(registry.headingFont.material);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, .32f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            ShaderUtilities.UpdateShaderRatios(material);
            EditorUtility.SetDirty(material);
            label.fontSharedMaterial = material;
            EditorUtility.SetDirty(label);
            EditorUtility.SetDirty(image);
        }
    }

    /// <summary>
    /// Moves every text in the main menu onto the Baloo 2 font. Outline / drop-shadow looks of the old materials are
    /// copied into new materials for the new font, and text gets auto-size so the wider letters still fit.
    /// </summary>
    static void ReplaceMenuFonts(CircusAssets registry)
    {
        var made = new Dictionary<string, Material>();
        string materialFolder = FontFolder + "/Materials";
        if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder(FontFolder, "Materials");
        var props = new[] { "_OutlineWidth", "_OutlineSoftness", "_FaceDilate", "_UnderlayOffsetX", "_UnderlayOffsetY", "_UnderlayDilate", "_UnderlaySoftness" };
        var colors = new[] { "_OutlineColor", "_UnderlayColor", "_FaceColor" };
        foreach (var text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var old = text.fontSharedMaterial;
            bool outline = old != null && old.IsKeywordEnabled("OUTLINE_ON") && old.HasProperty("_OutlineWidth") && old.GetFloat("_OutlineWidth") > 0.001f;
            bool underlay = old != null && old.IsKeywordEnabled("UNDERLAY_ON");
            var font = registry.headingFont;
            Material material = font.material;
            if (outline || underlay)
            {
                string key = string.Join("_", props.Select(p => old.HasProperty(p) ? old.GetFloat(p).ToString("0.###") : "-"))
                    + string.Join("_", colors.Select(c => old.HasProperty(c) ? ColorUtility.ToHtmlStringRGBA(old.GetColor(c)) : "-")) + (outline ? "O" : "") + (underlay ? "U" : "");
                if (!made.TryGetValue(key, out material))
                {
                    string path = materialFolder + "/Menu text " + (made.Count + 1) + ".mat";
                    AssetDatabase.DeleteAsset(path);
                    material = new Material(font.material) { name = "Menu text " + (made.Count + 1) };
                    foreach (var p in props) if (old.HasProperty(p) && material.HasProperty(p)) material.SetFloat(p, old.GetFloat(p));
                    foreach (var c in colors) if (old.HasProperty(c) && material.HasProperty(c)) material.SetColor(c, old.GetColor(c));
                    if (outline) material.EnableKeyword("OUTLINE_ON");
                    if (underlay) material.EnableKeyword("UNDERLAY_ON");
                    // the SDF spread differs between fonts: keep the same look by scaling with the gradient scale ratio
                    ShaderUtilities.UpdateShaderRatios(material);
                    AssetDatabase.CreateAsset(material, path);
                    made[key] = material;
                }
            }
            text.font = font;
            text.fontSharedMaterial = material;
            if (text.GetComponentInParent<TMP_InputField>(true) == null && !text.enableAutoSizing)
            {
                text.enableAutoSizing = true;
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = Mathf.Max(10, text.fontSize * .5f);
            }
            EditorUtility.SetDirty(text);
        }
        foreach (var input in UnityEngine.Object.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            input.fontAsset = registry.headingFont;
            EditorUtility.SetDirty(input);
        }
    }

    static Material EnsureMaterial(string name, string shaderName, Action<Material> configure)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find(shaderName) ?? throw new Exception("Shader missing: " + shaderName);
        if (material == null) { material = new Material(shader) { name = name }; AssetDatabase.CreateAsset(material, path); }
        material.shader = shader;
        configure(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ── Animators ────────────────────────────────────────────────────────────
    static RuntimeAnimatorController BuildAnimator(int index)
    {
        const string folder = "Assets/Animation/Racers";
        EnsureFolder("Assets/Animation", "Racers");
        string key = CharacterKeys[index];
        string root = CharacterRoots[index];
        var idle = MakeClip(root + "/" + AnimationFolders[index][0], folder + "/" + key + "_Idle.anim", .07f, true);
        var walk = MakeClip(root + "/" + AnimationFolders[index][1], folder + "/" + key + "_Walk.anim", .045f, true);
        var emote = MakeClip(root + "/" + AnimationFolders[index][2], folder + "/" + key + "_Emote.anim", .05f, false);
        var hurt = MakeClip(root + "/" + AnimationFolders[index][3], folder + "/" + key + "_Hurt.anim", .05f, false);

        string controllerPath = folder + "/" + key + ".controller";
        AssetDatabase.DeleteAsset(controllerPath);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Cheer", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        var sm = controller.layers[0].stateMachine;
        var idleState = sm.AddState("Idle", new Vector3(260, 60)); idleState.motion = idle;
        var walkState = sm.AddState("Walk", new Vector3(260, 180)); walkState.motion = walk;
        var emoteState = sm.AddState("Emote", new Vector3(520, 0)); emoteState.motion = emote;
        var hurtState = sm.AddState("Hurt", new Vector3(520, 120)); hurtState.motion = hurt;
        sm.defaultState = idleState;
        var toWalk = idleState.AddTransition(walkState); toWalk.AddCondition(AnimatorConditionMode.If, 0, "Walking"); toWalk.hasExitTime = false; toWalk.duration = 0;
        var toIdle = walkState.AddTransition(idleState); toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Walking"); toIdle.hasExitTime = false; toIdle.duration = 0;
        foreach (var (state, trigger) in new[] { (emoteState, "Cheer"), (hurtState, "Hurt") })
        {
            var any = sm.AddAnyStateTransition(state); any.AddCondition(AnimatorConditionMode.If, 0, trigger); any.hasExitTime = false; any.duration = 0; any.canTransitionToSelf = false;
            var back = state.AddTransition(idleState); back.hasExitTime = true; back.exitTime = 1; back.duration = 0;
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimationClip MakeClip(string folder, string path, float frameTime, bool loop, Type rendererType = null, string bindingPath = "")
    {
        var sprites = Frames(folder);
        if (sprites.Length == 0) throw new Exception("No frames in " + folder);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        clip.frameRate = Mathf.Round(1f / frameTime);
        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = sprites[i] };
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length * frameTime, value = sprites[sprites.Length - 1] };
        var binding = new EditorCurveBinding { type = rendererType ?? typeof(SpriteRenderer), path = bindingPath, propertyName = "m_Sprite" };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // ── Scenes ───────────────────────────────────────────────────────────────
    static void BuildRaceScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        var cam = cameraObject.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cameraObject.transform.SetPositionAndRotation(new Vector3(0, 25, -25), Quaternion.Euler(45, 0, 0));
        var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing = true;
        cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cameraObject.AddComponent<CameraRig>();

        var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.25f;
        sun.transform.rotation = Quaternion.Euler(52, -28, 0);

        var volumeObject = new GameObject("Post Processing", typeof(Volume));
        var volume = volumeObject.GetComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = EnsurePostProfile();

        new GameObject("Race Controller").AddComponent<RaceController>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Customizable Skybox/Stylized Sky/Materials/Day3.mat");
        if (skybox != null) RenderSettings.skybox = skybox;
        EditorSceneManager.SaveScene(scene, RaceScenePath);
    }

    static void BuildLuckyStripScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        var cam = cameraObject.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cameraObject.transform.SetPositionAndRotation(new Vector3(0, 17.8f, -15.4f), Quaternion.Euler(48, 0, 0));
        var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing = true;
        cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cameraObject.AddComponent<LuckyStripCamera>();

        var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.05f;
        sun.color = new Color32(255, 200, 220, 255);
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);

        var volume = new GameObject("Post Processing", typeof(Volume)).GetComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);

        new GameObject("Lucky Strip Controller").AddComponent<LuckyStripController>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var skybox = AssetDatabase.LoadAssetAtPath<Material>(SunsetSky);
        if (skybox != null) RenderSettings.skybox = skybox;
        EditorSceneManager.SaveScene(scene, LuckyStripScenePath);
    }

    const string PostProfilePath = "Assets/Settings/Circus Post FX.asset";

    static VolumeProfile EnsurePostProfile()
    {
        const string path = PostProfilePath;
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile != null) AssetDatabase.DeleteAsset(path);
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(.7f); bloom.threshold.Override(1.0f); bloom.scatter.Override(.65f);
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true); color.saturation.Override(14f); color.contrast.Override(8f); color.postExposure.Override(.1f);
        var vignette = profile.Add<Vignette>(true); vignette.intensity.Override(.24f); vignette.smoothness.Override(.45f);
        foreach (var component in profile.components) { component.name = component.GetType().Name; AssetDatabase.AddObjectToAsset(component, profile); }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static void FixMainMenu(CircusAssets registry)
    {
        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        foreach (var qa in UnityEngine.Object.FindObjectsByType<RuntimeScreenshotDriver>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(qa.gameObject); // the QA driver now boots itself only with -circusQA

        var selection = UnityEngine.Object.FindFirstObjectByType<ChooseCharacterScript>(FindObjectsInactive.Include);
        if (selection == null) throw new Exception("ChooseCharacterScript is missing from the main menu");
        selection.menuMusicTracks = registry.musicTracks;
        ReplaceMenuFonts(registry);
        ReplaceButtonLabelImages(registry);
        EditorUtility.SetDirty(selection);

        // Give every menu character an idle animation (the two warriors were static images).
        EnsureFolder("Assets/Animation", "UI");
        for (int i = 0; i < selection.characters.Length && i < CharacterRoots.Length; i++)
        {
            var go = selection.characters[i];
            if (go.GetComponent<Animator>() != null && go.GetComponent<Animator>().runtimeAnimatorController != null) continue;
            var clip = MakeClip(CharacterRoots[i] + "/" + AnimationFolders[i][0], "Assets/Animation/UI/" + CharacterKeys[i] + "_MenuIdle.anim", .07f, true, typeof(Image));
            string controllerPath = "Assets/Animation/UI/" + CharacterKeys[i] + "_Menu.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.layers[0].stateMachine.AddState("Idle").motion = clip;
            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(go);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ── Player settings ──────────────────────────────────────────────────────
    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Edzhons";
        PlayerSettings.productName = "Board Games";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.edzhons.boardgames");
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.visibleInBackground = true;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameIcon/CircusIslandsIcon.png");
        if (icon != null)
        {
            var sizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.Standalone, IconKind.Application);
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Standalone, Enumerable.Repeat(icon, sizes.Length).ToArray(), IconKind.Application);
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }
        EditorBuildSettings.scenes = BuildScenes.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }
}
