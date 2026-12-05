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
/// the race scene, main menu fixes, player settings and the Windows build.
/// Menu: Tools → Circus. Command line: -executeMethod CircusProjectSetup.SetupAndBuild
/// </summary>
public static class CircusProjectSetup
{
    const string RegistryPath = "Assets/Resources/CircusAssets.asset";
    const string MaterialFolder = "Assets/Materials/Circus";
    const string RaceScenePath = "Assets/Scenes/Circus.unity";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string BuildPath = "Build/Windows/CircusIslands.exe";
    const string GuiSheet = "Assets/Sprites/2D Casual UI/Sprite/GUI.png";
    const string UiKitFolder = "Assets/Sprites/UI Kit";
    const string TextureFolder = "Assets/Textures/Circus";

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

    [MenuItem("Tools/Circus/Setup Project")]
    public static void Setup()
    {
        ConfigureImports();
        AssetDatabase.Refresh();
        var registry = BuildRegistry();
        BuildRaceScene();
        FixMainMenu(registry);
        ConfigurePlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("Circus setup complete.");
    }

    [MenuItem("Tools/Circus/Setup Project And Build Windows")]
    public static void SetupAndBuild()
    {
        Setup();
        Build();
    }

    [MenuItem("Tools/Circus/Build Windows")]
    public static void Build()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(BuildPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MenuScenePath, RaceScenePath },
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

        registry.headingFont = EnsureHeadingFont();
        // Outlines are a shader_feature in the mobile SDF shader: keep the variant alive in builds by enabling it on the
        // font's own material (width 0 looks identical); UiKit.ApplyOutline clones this material per outline width.
        registry.headingFont.material.EnableKeyword("OUTLINE_ON");
        EditorUtility.SetDirty(registry.headingFont.material);
        registry.bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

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

    static TMP_FontAsset EnsureHeadingFont()
    {
        const string path = "Assets/Fonts/Cooper Black SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Cooper Black Regular.ttf");
        var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        asset.name = "Cooper Black SDF";
        AssetDatabase.CreateAsset(asset, path);
        asset.atlasTextures[0].name = "Cooper Black Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = "Cooper Black Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fallback != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'\"-+×/()#%&*<>ĀāČčĒēĢģĪīĶķĻļŅņŠšŪūŽž");
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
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

    static VolumeProfile EnsurePostProfile()
    {
        const string path = "Assets/Settings/Circus Post FX.asset";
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
        PlayerSettings.productName = "Circus Islands";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.edzhons.circusislands");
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
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuScenePath, true), new EditorBuildSettingsScene(RaceScenePath, true) };
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }
}
