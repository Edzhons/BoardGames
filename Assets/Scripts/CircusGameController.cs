using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Turn based 2.5D race across separated circus platforms.</summary>
public sealed class CircusGameController : MonoBehaviour
{
    [Serializable] sealed class Result { public string name; public int score; public int seconds; public string date; }
    [Serializable] sealed class Results { public List<Result> entries = new List<Result>(); }
    sealed class Racer { public string name; public int character; public int space; public Color color; public Transform visual; public Animator animator; }

    [Header("Characters")]
    [SerializeField] Sprite[] characterSprites = new Sprite[7];
    [SerializeField] RuntimeAnimatorController[] characterAnimations = new RuntimeAnimatorController[7];
    [SerializeField] AudioClip[] musicTracks = new AudioClip[5];
    [SerializeField] AudioClip diceSound, hopSound, uiSound;
    [Header("Board")]
    [SerializeField, Min(12)] int finishSpace = 20;

    static readonly Color[] Colors = { new Color32(255,104,97,255), new Color32(83,198,231,255), new Color32(255,204,82,255), new Color32(185,126,255,255), new Color32(105,220,157,255), new Color32(255,151,87,255), new Color32(255,133,190,255) };
    readonly List<Racer> racers = new List<Racer>();
    readonly List<Vector3> spaces = new List<Vector3>();
    readonly List<Transform> tokens = new List<Transform>();
    readonly List<TextMeshProUGUI> roster = new List<TextMeshProUGUI>();
    readonly List<Image> rosterHighlights = new List<Image>();
    readonly List<GameObject> worldPieces = new List<GameObject>();
    Canvas canvas; TextMeshProUGUI turnLabel, diceLabel, statusLabel, timerLabel, leaderboardText;
    TextMeshProUGUI victoryWinnerLabel, victoryScoreLabel, victoryTimeLabel;
    Button rollButton, qualityButton, musicButton; GameObject modal, leaderboardPage, victoryOverlay; Slider musicSlider, effectsSlider, moveSpeedSlider; TMP_Dropdown resolutionDropdown;
    int active, musicIndex; bool busy, paused, winner; float startedAt, moveDuration=.22f; Camera gameCamera; AudioSource musicAudio, effectsAudio;
    readonly Dictionary<int,Material> materials = new Dictionary<int,Material>();
    Texture2D roundedUiTexture; Sprite roundedUiSprite;
    public int PlayerCount => racers.Count;

    void Start()
    {
        Application.targetFrameRate = 60;
        QualitySettings.globalTextureMipmapLimit=Mathf.Clamp(PlayerPrefs.GetInt("TextureQuality",0),0,2);
        musicAudio=gameObject.AddComponent<AudioSource>();musicAudio.loop=true;musicAudio.playOnAwake=false;
        effectsAudio=gameObject.AddComponent<AudioSource>();effectsAudio.playOnAwake=false;
        musicIndex=musicTracks!=null&&musicTracks.Length>0?Mathf.Clamp(PlayerPrefs.GetInt("MusicTrack",0),0,musicTracks.Length-1):0;
        if(musicTracks!=null&&musicTracks.Length>0){musicAudio.clip=musicTracks[musicIndex];musicAudio.volume=PlayerPrefs.GetFloat("MusicVolume",.35f);musicAudio.Play();}
        effectsAudio.volume=PlayerPrefs.GetFloat("EffectsVolume",.8f);moveDuration=PlayerPrefs.GetFloat("MoveDuration",.22f);
        gameCamera = Camera.main;
        if (gameCamera == null) { var cameraObject = new GameObject("Main Camera"); gameCamera = cameraObject.AddComponent<Camera>(); cameraObject.tag = "MainCamera"; cameraObject.AddComponent<AudioListener>(); }
        ConfigureCamera();
        ConfigureLighting();
        BuildPlatforms();
        BuildRacers();
        BuildInterface();
        startedAt = Time.time;
        Refresh();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
        if (timerLabel != null && !winner) timerLabel.text = TimeSpan.FromSeconds(Time.time - startedAt).ToString(@"mm\:ss");
    }

    void ConfigureCamera()
    {
        gameCamera.orthographic = false; gameCamera.fieldOfView = 40f; gameCamera.nearClipPlane = 0.1f; gameCamera.farClipPlane = 250f;
        gameCamera.clearFlags = CameraClearFlags.Skybox; gameCamera.backgroundColor = new Color32(38,34,72,255);
        Vector3 lookAt = new Vector3(0f,1f,0f);
        gameCamera.transform.SetPositionAndRotation(lookAt + new Vector3(0f,18f,-26f), Quaternion.LookRotation(lookAt-(lookAt+new Vector3(0f,18f,-26f)),Vector3.up));
    }

    void ConfigureLighting()
    {
        RenderSettings.ambientLight = new Color32(118,145,183,255); RenderSettings.ambientIntensity = 1.05f;
        var skyShader=Shader.Find("Skybox/Procedural");
        if(skyShader!=null){var sky=new Material(skyShader);sky.SetFloat("_SunDisk",0f);sky.SetFloat("_AtmosphereThickness",.75f);sky.SetFloat("_Exposure",.65f);sky.SetColor("_SkyTint",new Color32(123,102,173,255));sky.SetColor("_GroundColor",new Color32(24,29,55,255));RenderSettings.skybox=sky;}
        var light = FindFirstObjectByType<Light>();
        if (light == null) light = new GameObject("Circus Key Light").AddComponent<Light>();
        light.type = LightType.Directional; light.color = new Color32(255,226,190,255); light.intensity = 1.4f;
        light.transform.rotation = Quaternion.Euler(48f,-32f,0f);
    }

    void BuildPlatforms()
    {
        var ground = Create("Midnight lagoon", PrimitiveType.Plane, new Vector3(0,-6,0), new Vector3(4.8f,1,4.8f), new Color32(20,35,67,255));
        ground.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color32(20,35,67,255));
        for (int i=0;i<=finishSpace;i++)
        {
            int row=i/7,col=i%7;if(row%2==1)col=6-col;
            float x=(col-3)*2.65f;
            float z=(row-1)*3.05f;
            float y=.22f+Mathf.Sin(i*.53f)*.16f;
            Vector3 p = new Vector3(x,y,z); spaces.Add(p);
            var island=Create("Platform " + (i+1),PrimitiveType.Cube,p,new Vector3(2.42f,.42f,2.36f),new Color32(53,45,68,255));
            var top=Create("Platform top " + (i+1),PrimitiveType.Cube,p+Vector3.up*.235f,new Vector3(2.28f,.08f,2.22f),SpaceColor(i));
            string effect=IsLucky(i)?"+2":IsTrap(i)?"-2":(i+1).ToString("00");
            Color ink=IsLucky(i)?new Color32(58,91,45,255):IsTrap(i)?new Color32(255,244,226,255):new Color32(247,238,218,255);
            CreateTileLabel(i,effect,ink);
        }
        for(int i=0;i<finishSpace;i++)
        {
            Vector3 a=spaces[i],b=spaces[i+1],flat=new Vector3(b.x-a.x,0f,b.z-a.z);
            var path=Create("Island path " +(i+1),PrimitiveType.Cube,(a+b)*.5f+Vector3.up*.08f,new Vector3(flat.magnitude+.18f,.12f,.34f),new Color32(117,94,133,255));
            path.transform.rotation=Quaternion.FromToRotation(Vector3.right,flat.normalized);
        }
        BuildCarnivalBackdrop();
        BuildGate(0,"START",new Color32(255,209,111,255));
        BuildGate(finishSpace,"FINISH",new Color32(255,137,123,255));
    }

    void CreateTileLabel(int index,string value,Color color)
    {
        Vector3 position=spaces[index]+Vector3.up*.34f;
        if(IsLucky(index)||IsTrap(index))
            Create("Tile effect marker "+(index+1),PrimitiveType.Cylinder,position-Vector3.up*.14f,new Vector3(.68f,.04f,.68f),IsLucky(index)?new Color32(255,210,91,255):new Color32(195,68,82,255));
        var label=new GameObject(IsLucky(index)||IsTrap(index)?"Tile effect label "+(index+1):"Tile number "+(index+1),typeof(TextMeshPro));
        label.transform.position=position;label.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
        var rect=label.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(1.5f,.8f);
        var tmp=label.GetComponent<TextMeshPro>();tmp.font=TMP_Settings.defaultFontAsset;tmp.text=value;tmp.fontSize=IsLucky(index)||IsTrap(index)?18:12;tmp.fontStyle=FontStyles.Bold;tmp.alignment=TextAlignmentOptions.Center;tmp.textWrappingMode=TextWrappingModes.NoWrap;tmp.color=color;tmp.outlineWidth=.12f;tmp.outlineColor=new Color32(36,31,49,255);
    }

    void BuildCarnivalBackdrop()
    {
        BuildFerrisWheel(0f,12f,new Color32(103,87,135,255),new Color32(238,175,89,255));
        for(int i=0;i<13;i++)
        {
            float x=-8f+i*(16f/12f);Vector3 bulb=new Vector3(x,7.8f+Mathf.Sin(i*Mathf.PI/12f)*.9f,10.5f);
            Color color=i%3==0?new Color32(255,193,111,255):i%3==1?new Color32(245,124,132,255):new Color32(105,208,204,255);
            Create("Carnival light "+i,PrimitiveType.Sphere,bulb,Vector3.one*.17f,color);
        }
    }

    void BuildFerrisWheel(float x,float z,Color rimColor,Color cabinColor)
    {
        const int segments=24;const float radius=3.35f;const float centerY=4.2f;Vector3 center=new Vector3(x,centerY,z);
        for(int i=0;i<segments;i++)
        {
            float a=i*Mathf.PI*2f/segments,b=(i+1)*Mathf.PI*2f/segments;
            Vector3 p1=center+new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0f),p2=center+new Vector3(Mathf.Cos(b)*radius,Mathf.Sin(b)*radius,0f);
            CreateBeam("Ferris wheel rim",p1,p2,.075f,rimColor);
            if(i%4==0){CreateBeam("Ferris wheel spoke",center,p1,.045f,new Color32(229,192,145,255));Create("Ferris wheel gondola",PrimitiveType.Sphere,p1+Vector3.down*.18f,Vector3.one*.34f,cabinColor);}
        }
        CreateBeam("Ferris wheel support A",new Vector3(x-1.6f,-5.8f,z),center,.14f,new Color32(71,61,97,255));
        CreateBeam("Ferris wheel support B",new Vector3(x+1.6f,-5.8f,z),center,.14f,new Color32(71,61,97,255));
        CreateBeam("Ferris wheel base",new Vector3(x-2.2f,-5.8f,z),new Vector3(x+2.2f,-5.8f,z),.22f,new Color32(222,164,92,255));
    }

    void BuildGate(int index,string title,Color color)
    {
        Vector3 p=spaces[index];
        Create("Gate post left "+title,PrimitiveType.Cube,p+new Vector3(-.9f,.9f,0f),new Vector3(.16f,1.8f,.2f),color);
        Create("Gate post right "+title,PrimitiveType.Cube,p+new Vector3(.9f,.9f,0f),new Vector3(.16f,1.8f,.2f),color);
        Create("Gate crossbar "+title,PrimitiveType.Cube,p+Vector3.up*1.8f,new Vector3(2f,.22f,.24f),color);
    }

    void CreateBeam(string name,Vector3 start,Vector3 end,float radius,Color color)
    {
        Vector3 delta=end-start;var beam=Create(name,PrimitiveType.Cylinder,(start+end)*.5f,new Vector3(radius,delta.magnitude*.5f,radius),color);beam.transform.rotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);
    }

    Color SpaceColor(int i) { if(i==0)return new Color32(84,181,117,255); if(i==finishSpace)return new Color32(231,174,80,255); if(IsLucky(i))return new Color32(153,190,91,255); if(IsTrap(i))return new Color32(190,91,101,255); return i%2==0?new Color32(102,91,131,255):new Color32(77,114,128,255); }
    GameObject Create(string name,PrimitiveType type,Vector3 position,Vector3 scale,Color color) { var o=GameObject.CreatePrimitive(type); o.name=name;o.transform.position=position;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=MakeMaterial(color); worldPieces.Add(o);return o; }
    Material MakeMaterial(Color color) { int key=color.GetHashCode();if(materials.TryGetValue(key,out var existing))return existing;var shader=Shader.Find("Universal Render Pipeline/Lit"); if(shader==null)shader=Shader.Find("Standard"); var m=new Material(shader);m.color=color;materials[key]=m;return m; }

    void BuildRacers()
    {
        int count=Mathf.Clamp(PlayerPrefs.GetInt("PlayerCount",3),1,7), first=Mathf.Clamp(PlayerPrefs.GetInt("SelectedCharacter",0),0,6);
        string firstName=PlayerPrefs.GetString("PlayerName","Player 1");
        for(int i=0;i<count;i++) {
            int character=(first+i)%7; var root=new GameObject("Racer " +(i+1)+" - "+(i==0?firstName:"Player "+(i+1)));
            var sprite=root.AddComponent<SpriteRenderer>(); if(characterSprites!=null && characterSprites.Length>character)sprite.sprite=characterSprites[character];
            if(sprite.sprite==null) { sprite.sprite=CreateFallbackSprite(Colors[i]); }
            sprite.sortingOrder=10; root.transform.localScale=Vector3.one*.52f;
            Animator animator=null;
            if(characterAnimations!=null&&characterAnimations.Length>character&&characterAnimations[character]!=null) { animator=root.AddComponent<Animator>();animator.runtimeAnimatorController=characterAnimations[character]; }
            root.transform.position=spaces[0]+(i==0?new Vector3(-.78f,.8f,-.58f):new Vector3((i%3-1)*.52f,.8f,Mathf.Floor(i/3)*.65f));
            racers.Add(new Racer{name=i==0?firstName:"Player "+(i+1),character=character,space=0,color=Colors[i],visual=root.transform,animator=animator});tokens.Add(root.transform);
        }
    }
    Sprite CreateFallbackSprite(Color color) { var t=Texture2D.whiteTexture; return Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f)); }

    void BuildInterface()
    {
        roundedUiSprite=CreateRoundedUiSprite();
        var go=new GameObject("Race HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        var root=go.GetComponent<RectTransform>();
        Panel(root,"Top banner",new Vector2(0,472),new Vector2(1920,136),new Color32(8,18,34,238));
        Panel(root,"Header gold rule",new Vector2(0,403),new Vector2(1920,3),new Color32(224,169,88,220));
        Text(root,"Title","CIRCUS ISLANDS",38,new Color32(255,226,174,255),new Vector2(0,493),new Vector2(700,54),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(root,"How to play","GOLD STAR  +2 SPACES     •     RED TRAP  -2 SPACES     •     REACH THE FINISH",20,new Color32(255,221,159,255),new Vector2(0,448),new Vector2(1360,36),TextAlignmentOptions.Center,FontStyles.Bold);
        var rosterCard=Panel(root,"Racers card",new Vector2(-750,26),new Vector2(350,500),new Color32(9,22,39,255));StyleCard(rosterCard);
        Text(root,"Racers eyebrow","THE LINEUP",17,new Color32(232,180,99,255),new Vector2(-750,225),new Vector2(290,28),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(root,"Racers heading","RACERS",34,new Color32(255,239,213,255),new Vector2(-750,187),new Vector2(290,42),TextAlignmentOptions.Center,FontStyles.Bold);
        Panel(root,"Roster divider",new Vector2(-750,158),new Vector2(260,2),new Color32(210,160,91,150));
        for(int i=0;i<racers.Count;i++){
            var row=Panel(root,"Racer row background "+i,new Vector2(-750,119-i*52),new Vector2(296,44),new Color32(255,255,255,12));
            rosterHighlights.Add(row.GetComponent<Image>());
            roster.Add(Text(root,"Racer row "+i,"",21,new Color32(239,242,247,255),new Vector2(-750,119-i*52),new Vector2(286,48),TextAlignmentOptions.Left));
        }
        var turnCard=Panel(root,"Turn card",new Vector2(750,-25),new Vector2(370,600),new Color32(9,22,39,255));StyleCard(turnCard);
        Text(root,"Turn eyebrow","RACE CLOCK",17,new Color32(178,194,214,255),new Vector2(750,239),new Vector2(300,24),TextAlignmentOptions.Center,FontStyles.Bold);
        timerLabel=Text(root,"Race timer","00:00",32,new Color32(255,231,187,255),new Vector2(750,204),new Vector2(300,42),TextAlignmentOptions.Center,FontStyles.Bold);
        Panel(root,"Turn divider",new Vector2(750,174),new Vector2(280,2),new Color32(210,160,91,150));
        Text(root,"Turn eyebrow active","NOW PLAYING",17,new Color32(178,194,214,255),new Vector2(750,143),new Vector2(300,24),TextAlignmentOptions.Center,FontStyles.Bold);
        turnLabel=Text(root,"Active racer","",31,Color.white,new Vector2(750,108),new Vector2(310,44),TextAlignmentOptions.Center,FontStyles.Bold);
        var diceCard=Panel(root,"Dice display card",new Vector2(750,14),new Vector2(180,112),new Color32(27,37,55,255));StyleCard(diceCard);
        Text(root,"Dice label","DICE",16,new Color32(185,197,215,255),new Vector2(750,48),new Vector2(140,20),TextAlignmentOptions.Center,FontStyles.Bold);
        diceLabel=Text(root,"Dice value","?",78,new Color32(255,222,155,255),new Vector2(750,-2),new Vector2(150,82),TextAlignmentOptions.Center,FontStyles.Bold);
        statusLabel=Text(root,"Race update","Ready when you are.",18,new Color32(220,227,237,255),new Vector2(750,-76),new Vector2(312,58),TextAlignmentOptions.Center);
        rollButton=Button(root,"Roll dice","ROLL DICE",new Vector2(750,-147),new Vector2(280,64),new Color32(234,177,83,255),Roll);
        Button(root,"Open game menu","GAME MENU",new Vector2(750,-225),new Vector2(280,52),new Color32(55,83,118,255),TogglePause);
        Button(root,"Race reset","NEW RACE",new Vector2(-750,-440),new Vector2(230,52),new Color32(40,105,87,255),Restart);
        Text(root,"Footer hint","ESC  /  P  OPENS THE GAME MENU",17,new Color32(190,201,216,210),new Vector2(0,-441),new Vector2(500,30),TextAlignmentOptions.Center,FontStyles.Bold);
        CreateModal(root);
        CreateVictoryOverlay(root);
    }
    TextMeshProUGUI Text(Transform parent,string name,string value,float size,Color color,Vector2 pos,Vector2 dims,TextAlignmentOptions align,FontStyles style=FontStyles.Normal) { var o=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=dims;var t=o.GetComponent<TextMeshProUGUI>();t.text=value;t.font=TMP_Settings.defaultFontAsset;t.fontSize=size;t.color=color;t.alignment=align;t.fontStyle=style;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;return t; }
    GameObject Panel(Transform parent,string name,Vector2 pos,Vector2 size,Color color) { var o=new GameObject(name,typeof(RectTransform),typeof(Image));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var im=o.GetComponent<Image>();im.color=color;im.raycastTarget=false;if(size.x>40&&size.y>24){im.sprite=roundedUiSprite;im.type=Image.Type.Sliced;}return o; }
    Sprite CreateRoundedUiSprite() { const int size=64;const float radius=13f;roundedUiTexture=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="Circus rounded UI",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var pixels=new Color32[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++){float cx=Mathf.Clamp(x,radius,size-1-radius),cy=Mathf.Clamp(y,radius,size-1-radius);float distance=Vector2.Distance(new Vector2(x,y),new Vector2(cx,cy));byte alpha=(byte)Mathf.RoundToInt(Mathf.Clamp01(radius+.5f-distance)*255f);pixels[y*size+x]=new Color32(255,255,255,alpha);}roundedUiTexture.SetPixels32(pixels);roundedUiTexture.Apply(false,true);return Sprite.Create(roundedUiTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(18,18,18,18)); }
    void StyleCard(GameObject card) { var outline=card.AddComponent<Outline>();outline.effectColor=new Color32(205,158,91,115);outline.effectDistance=new Vector2(1.5f,1.5f);var shadow=card.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.3f);shadow.effectDistance=new Vector2(0,-5); }
    Button Button(Transform parent,string name,string caption,Vector2 pos,Vector2 size,Color color,UnityEngine.Events.UnityAction action) { var o=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var im=o.GetComponent<Image>();im.color=color;im.sprite=roundedUiSprite;im.type=Image.Type.Sliced;var outline=o.AddComponent<Outline>();outline.effectColor=new Color32(255,224,170,75);outline.effectDistance=new Vector2(1.25f,1.25f);var b=o.GetComponent<Button>();b.targetGraphic=im;b.onClick.AddListener(action);b.onClick.AddListener(PlayUi);var cb=b.colors;cb.highlightedColor=Color.Lerp(color,Color.white,.2f);cb.pressedColor=Color.Lerp(color,Color.black,.2f);cb.fadeDuration=.12f;b.colors=cb;Color labelColor=color.r>.72f&&color.g>.48f?new Color32(40,31,34,255):Color.white;Text(r,"Caption",caption,20,labelColor,Vector2.zero,size-Vector2.one*12,TextAlignmentOptions.Center,FontStyles.Bold);return b; }
    void PlayUi(){if(uiSound!=null&&effectsAudio!=null)effectsAudio.PlayOneShot(uiSound);}

    void CreateModal(Transform root) { modal=new GameObject("Pause and settings overlay",typeof(RectTransform),typeof(Image));modal.transform.SetParent(root,false);var rt=modal.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;modal.GetComponent<Image>().color=new Color(5/255f,12/255f,25/255f,.88f);modal.SetActive(false);
        var pauseCard=Panel(modal.transform,"Game menu card",Vector2.zero,new Vector2(640,690),new Color32(16,28,45,255));StyleCard(pauseCard);Text(modal.transform,"Game menu title","GAME MENU",38,new Color32(255,222,155,255),new Vector2(0,275),new Vector2(500,60),TextAlignmentOptions.Center,FontStyles.Bold);
        Button(modal.transform,"Resume","CONTINUE",new Vector2(0,195),new Vector2(340,58),new Color32(75,156,111,255),TogglePause);
        Button(modal.transform,"Leaderboard","LEADERBOARD",new Vector2(0,120),new Vector2(340,58),new Color32(75,125,166,255),ShowLeaderboard);
        musicSlider=SettingsSlider(modal.transform,"MUSIC VOLUME",new Vector2(0,45),PlayerPrefs.GetFloat("MusicVolume",.35f),v=>{musicAudio.volume=v;PlayerPrefs.SetFloat("MusicVolume",v);});
        effectsSlider=SettingsSlider(modal.transform,"SOUND EFFECTS",new Vector2(0,-15),PlayerPrefs.GetFloat("EffectsVolume",.8f),v=>{effectsAudio.volume=v;PlayerPrefs.SetFloat("EffectsVolume",v);});
        Text(modal.transform,"Resolution label","RESOLUTION",16,Color.white,new Vector2(-110,-75),new Vector2(200,40),TextAlignmentOptions.Center,FontStyles.Bold);
        var dgo=TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());dgo.name="Resolution";dgo.transform.SetParent(modal.transform,false);var dr=dgo.GetComponent<RectTransform>();dr.anchorMin=dr.anchorMax=new Vector2(.5f,.5f);dr.anchoredPosition=new Vector2(140,-75);dr.sizeDelta=new Vector2(250,44);resolutionDropdown=dgo.GetComponent<TMP_Dropdown>();resolutionDropdown.ClearOptions();resolutionDropdown.AddOptions(new List<string>{"1280 x 720","1600 x 900","1920 x 1080"});resolutionDropdown.value=Mathf.Clamp(PlayerPrefs.GetInt("Resolution",2),0,2);resolutionDropdown.onValueChanged.AddListener(ApplyResolution);
        musicButton=Button(modal.transform,"Music selection","",new Vector2(0,-132),new Vector2(340,48),new Color32(80,113,151,255),CycleMusic);UpdateMusicLabel();
        qualityButton=Button(modal.transform,"Quality","",new Vector2(0,-190),new Vector2(340,48),new Color32(92,112,139,255),CycleQuality);UpdateQualityLabel();
        Text(modal.transform,"Move duration label","PLAYER MOVE SPEED",15,Color.white,new Vector2(-105,-247),new Vector2(215,38),TextAlignmentOptions.Center,FontStyles.Bold);
        const float fastestDuration=.12f, slowestDuration=.42f;
        float savedDuration=Mathf.Clamp(PlayerPrefs.GetFloat("MoveDuration",.22f),fastestDuration,slowestDuration);
        moveSpeedSlider=CreateSlider(modal.transform,"Player move speed",new Vector2(130,-247),fastestDuration,slowestDuration,fastestDuration+slowestDuration-savedDuration,v=>{moveDuration=fastestDuration+slowestDuration-v;PlayerPrefs.SetFloat("MoveDuration",moveDuration);});
        Button(modal.transform,"Pause main menu","MAIN MENU",new Vector2(-92,-305),new Vector2(210,46),new Color32(171,93,76,255),ReturnToMenu);
        Button(modal.transform,"Close overlay","CONTINUE",new Vector2(137,-305),new Vector2(240,46),new Color32(75,156,111,255),TogglePause);
        leaderboardPage=new GameObject("Leaderboard page",typeof(RectTransform),typeof(Image));leaderboardPage.transform.SetParent(modal.transform,false);var pageRect=leaderboardPage.GetComponent<RectTransform>();pageRect.anchorMin=Vector2.zero;pageRect.anchorMax=Vector2.one;pageRect.offsetMin=pageRect.offsetMax=Vector2.zero;leaderboardPage.GetComponent<Image>().color=new Color32(12,21,36,255);
        var leaderboardCard=Panel(leaderboardPage.transform,"Leaderboard card",Vector2.zero,new Vector2(570,550),new Color32(16,28,45,255));StyleCard(leaderboardCard);
        Text(leaderboardPage.transform,"Leaderboard heading","RACE HALL OF FAME",30,new Color32(255,222,155,255),new Vector2(0,210),new Vector2(490,52),TextAlignmentOptions.Center,FontStyles.Bold);
        leaderboardText=Text(leaderboardPage.transform,"Leaderboard results","",17,Color.white,new Vector2(0,15),new Vector2(480,330),TextAlignmentOptions.TopLeft);
        Button(leaderboardPage.transform,"Leaderboard back","BACK TO GAME MENU",new Vector2(0,-225),new Vector2(300,50),new Color32(75,125,166,255),HideLeaderboard);
        leaderboardPage.SetActive(false);
    }
    void CreateVictoryOverlay(Transform root)
    {
        victoryOverlay=new GameObject("Race Victory Overlay",typeof(RectTransform),typeof(Image));
        victoryOverlay.transform.SetParent(root,false);
        var overlayRect=victoryOverlay.GetComponent<RectTransform>();
        overlayRect.anchorMin=Vector2.zero;overlayRect.anchorMax=Vector2.one;overlayRect.offsetMin=overlayRect.offsetMax=Vector2.zero;
        var backdrop=victoryOverlay.GetComponent<Image>();backdrop.color=new Color32(4,10,23,232);backdrop.raycastTarget=true;

        var card=Panel(victoryOverlay.transform,"Victory card",Vector2.zero,new Vector2(720,650),new Color32(12,25,43,255));StyleCard(card);
        Text(victoryOverlay.transform,"Victory eyebrow","THE FINISH LINE",16,new Color32(232,180,99,255),new Vector2(0,244),new Vector2(500,28),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(victoryOverlay.transform,"Victory title","RACE COMPLETE",42,new Color32(255,232,193,255),new Vector2(0,197),new Vector2(600,58),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(victoryOverlay.transform,"Victory subtitle","THE ISLANDS HAVE A CHAMPION",16,new Color32(181,199,220,255),new Vector2(0,153),new Vector2(560,30),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(victoryOverlay.transform,"Victory winner label","CHAMPION",15,new Color32(232,180,99,255),new Vector2(0,99),new Vector2(450,28),TextAlignmentOptions.Center,FontStyles.Bold);
        victoryWinnerLabel=Text(victoryOverlay.transform,"Victory winner","",38,Color.white,new Vector2(0,54),new Vector2(600,52),TextAlignmentOptions.Center,FontStyles.Bold);

        var scoreCard=Panel(victoryOverlay.transform,"Victory score card",new Vector2(-150,-35),new Vector2(250,122),new Color32(26,42,61,255));StyleCard(scoreCard);
        var timeCard=Panel(victoryOverlay.transform,"Victory time card",new Vector2(150,-35),new Vector2(250,122),new Color32(26,42,61,255));StyleCard(timeCard);
        Text(victoryOverlay.transform,"Victory score label","FINAL SCORE",14,new Color32(181,199,220,255),new Vector2(-150,-10),new Vector2(220,26),TextAlignmentOptions.Center,FontStyles.Bold);
        victoryScoreLabel=Text(victoryOverlay.transform,"Victory score","0 POINTS",30,new Color32(255,218,143,255),new Vector2(-150,-55),new Vector2(220,42),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(victoryOverlay.transform,"Victory time label","RACE TIME",14,new Color32(181,199,220,255),new Vector2(150,-10),new Vector2(220,26),TextAlignmentOptions.Center,FontStyles.Bold);
        victoryTimeLabel=Text(victoryOverlay.transform,"Victory time","00:00",30,new Color32(255,232,193,255),new Vector2(150,-55),new Vector2(220,42),TextAlignmentOptions.Center,FontStyles.Bold);
        Text(victoryOverlay.transform,"Victory message","A brilliant run. Ready for another?",17,new Color32(213,223,236,255),new Vector2(0,-128),new Vector2(560,32),TextAlignmentOptions.Center);
        Button(victoryOverlay.transform,"Victory race again","RACE AGAIN",new Vector2(0,-190),new Vector2(360,62),new Color32(234,177,83,255),Restart);
        Button(victoryOverlay.transform,"Victory main menu","MAIN MENU",new Vector2(0,-265),new Vector2(360,56),new Color32(55,83,118,255),ReturnToMenu);
        victoryOverlay.SetActive(false);
    }
    Slider SettingsSlider(Transform parent,string label,Vector2 position,float initial,UnityEngine.Events.UnityAction<float> changed) { Text(parent,label,label,15,Color.white,position+new Vector2(-105,0),new Vector2(210,36),TextAlignmentOptions.Center,FontStyles.Bold);return CreateSlider(parent,label+" slider",position+new Vector2(135,0),0,1,initial,changed); }
    Slider CreateSlider(Transform parent,string name,Vector2 position,float min,float max,float initial,UnityEngine.Events.UnityAction<float> changed) { var go=DefaultControls.CreateSlider(new DefaultControls.Resources());go.name=name;go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=new Vector2(220,25);var slider=go.GetComponent<Slider>();slider.minValue=min;slider.maxValue=max;slider.value=initial;slider.onValueChanged.AddListener(changed);return slider; }
    void ApplyResolution(int index) { int[,] sizes={{1280,720},{1600,900},{1920,1080}};Screen.SetResolution(sizes[index,0],sizes[index,1],Screen.fullScreen);PlayerPrefs.SetInt("Resolution",index); }
    void CycleQuality() { QualitySettings.globalTextureMipmapLimit=(QualitySettings.globalTextureMipmapLimit+1)%3;PlayerPrefs.SetInt("TextureQuality",QualitySettings.globalTextureMipmapLimit);UpdateQualityLabel(); }
    void UpdateQualityLabel() { if(qualityButton!=null){var t=qualityButton.GetComponentInChildren<TextMeshProUGUI>();if(t!=null)t.text="TEXTURE QUALITY: "+new[]{"FULL","HALF","QUARTER"}[Mathf.Clamp(QualitySettings.globalTextureMipmapLimit,0,2)];} }
    void CycleMusic() {if(musicTracks==null||musicTracks.Length==0)return;musicIndex=(musicIndex+1)%musicTracks.Length;musicAudio.Stop();musicAudio.clip=musicTracks[musicIndex];musicAudio.Play();PlayerPrefs.SetInt("MusicTrack",musicIndex);UpdateMusicLabel();}
    void UpdateMusicLabel() {if(musicButton!=null){var t=musicButton.GetComponentInChildren<TextMeshProUGUI>();if(t!=null)t.text="MUSIC: "+(musicTracks!=null&&musicTracks.Length>musicIndex?musicTracks[musicIndex].name:"OFF")+"  >";}}
    void TogglePause() { if(winner)return; paused=!paused;Time.timeScale=paused?0:1;modal.SetActive(paused); }
    void ShowLeaderboard() { var results=LoadResults();var lines="RANK     RACER                         SCORE       TIME\n\n";for(int i=0;i<Mathf.Min(8,results.entries.Count);i++){var e=results.entries[i];lines+=(i+1).ToString("00")+"      "+e.name+"      "+e.score+" pts      "+TimeSpan.FromSeconds(e.seconds).ToString(@"mm\:ss")+"\n\n";}if(results.entries.Count==0)lines+="No completed races yet. Play a race to earn a place here.";leaderboardText.text=lines;leaderboardPage.SetActive(true); }
    void HideLeaderboard(){leaderboardPage.SetActive(false);}
    void Roll() { if(!busy&&!winner&&!paused)StartCoroutine(RollRoutine()); }
    IEnumerator RollRoutine() { busy=true;Refresh();if(diceSound!=null)effectsAudio.PlayOneShot(diceSound);int value=1;for(int i=0;i<14;i++){value=UnityEngine.Random.Range(1,7);diceLabel.text=value.ToString();yield return new WaitForSeconds(.055f+i*.006f);}var r=racers[active];int old=r.space;int target=Mathf.Min(finishSpace,old+value);statusLabel.text=r.name+" rolled "+value+".";yield return MoveRacer(r,target);
        if(target<finishSpace&&IsLucky(target)){target=Mathf.Min(finishSpace,target+2);statusLabel.text+=" Lucky star! Jump ahead two islands.";yield return MoveRacer(r,target);}else if(target<finishSpace&&IsTrap(target)){target=Mathf.Max(0,target-2);statusLabel.text+=" Trap! Fall back two islands.";yield return MoveRacer(r,target);}
        if(target>=finishSpace){winner=true;int secs=Mathf.CeilToInt(Mathf.Max(0,Time.time-startedAt));int score=Mathf.Max(10,1000-secs*2-TotalSpacesMoved);SaveResult(r.name,score,secs);statusLabel.text=r.name+" wins! "+score+" points";turnLabel.text="RACE WINNER";ShowVictory(r.name,r.color,score,secs);}else active=(active+1)%racers.Count;
        busy=false;Refresh(); }
    int TotalSpacesMoved;
    IEnumerator MoveRacer(Racer r,int target) {int direction=target>=r.space?1:-1;if(r.animator!=null)r.animator.SetBool("Walking",true);while(r.space!=target){r.space+=direction;Vector3 start=r.visual.position;Vector3 end=TokenPosition(r);float elapsed=0;while(elapsed<moveDuration){elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/moveDuration);r.visual.position=Vector3.Lerp(start,end,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*1.45f);yield return null;}r.visual.position=end;TotalSpacesMoved++;if(hopSound!=null)effectsAudio.PlayOneShot(hopSound,.45f);}if(r.animator!=null){r.animator.SetBool("Walking",false);if(target!=0)r.animator.SetTrigger("Cheer");} }
    Vector3 TokenPosition(Racer r) { int onSpace=0;for(int i=0;i<racers.IndexOf(r);i++)if(racers[i].space==r.space)onSpace++;return spaces[r.space]+new Vector3((onSpace%3-1)*.45f,.8f,Mathf.Floor(onSpace/3)*.45f); }
    void Refresh()
    {
        for(int i=0;i<racers.Count;i++)
        {
            var racer=racers[i];
            roster[i].text="<color=#"+ColorUtility.ToHtmlStringRGB(racer.color)+">●</color>  "+racer.name+"\n<size=16><color=#D0D9E7>ISLAND "+(racer.space+1)+" / "+(finishSpace+1)+"</color></size>";
            rosterHighlights[i].color=i==active?new Color32(143,102,47,105):new Color32(255,255,255,12);
            racer.visual.position=TokenPosition(racer);
        }

        if(!winner)
        {
            turnLabel.text=racers[active].name+"'s turn";
            turnLabel.color=racers[active].color;
        }

        rollButton.interactable=!busy&&!winner&&!paused;
    }
    void ShowVictory(string winnerName,Color winnerColor,int score,int seconds)
    {
        victoryWinnerLabel.text=winnerName;
        victoryWinnerLabel.color=winnerColor;
        victoryScoreLabel.text=score.ToString("N0")+" POINTS";
        victoryTimeLabel.text=TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
        modal.SetActive(false);
        victoryOverlay.SetActive(true);
        Time.timeScale=0f;
    }
    void Restart() { StopAllCoroutines();Time.timeScale=1f;paused=false;winner=busy=false;if(modal!=null)modal.SetActive(false);if(leaderboardPage!=null)leaderboardPage.SetActive(false);if(victoryOverlay!=null)victoryOverlay.SetActive(false);active=0;TotalSpacesMoved=0;startedAt=Time.time;diceLabel.text="?";statusLabel.text="Ready when you are.";for(int i=0;i<racers.Count;i++)racers[i].space=0;Refresh(); }
    void ReturnToMenu() { Time.timeScale=1;SceneManager.LoadScene("MainMenu"); }
    bool IsLucky(int i)=>i==4||i==9||i==14; bool IsTrap(int i)=>i==7||i==12||i==17;
    string ResultsPath=>Path.Combine(Application.persistentDataPath,"circusResults.json");
    Results LoadResults() { try { return File.Exists(ResultsPath)?JsonUtility.FromJson<Results>(File.ReadAllText(ResultsPath))??new Results():new Results(); }catch{return new Results();} }
    void SaveResult(string name,int score,int seconds) { try {var r=LoadResults();r.entries.Add(new Result{name=name,score=score,seconds=seconds,date=DateTime.Now.ToString("yyyy-MM-dd")});r.entries.Sort((a,b)=>b.score.CompareTo(a.score));if(r.entries.Count>20)r.entries.RemoveRange(20,r.entries.Count-20);File.WriteAllText(ResultsPath,JsonUtility.ToJson(r,true));}catch(Exception e){Debug.LogError("Could not save race result: "+e.Message);} }
}
