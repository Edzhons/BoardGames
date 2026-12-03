using System.IO;
using System.Linq;
using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Creates the playable 2.5D island race scene and its seven animated racers.</summary>
public static class BuildCircusRaceScene
{
    const string ScenePath = "Assets/Scenes/Circus.unity";
    static readonly string[] IdleFolders = {
        "Assets/Sprites/Characters/EvilMan/Idle Blinking",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_1/Idle Blinking",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_2/Idle Blinking",
        "Assets/Sprites/Characters/Golem/Idle Blinking",
        "Assets/Sprites/Characters/Orc/Idle Blinking",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_1/Idle Blinking",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_2/Idle Blinking"
    };
    static readonly string[] WalkFolders = {
        "Assets/Sprites/Characters/EvilMan/Walking",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_1/Walking",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_2/Walking",
        "Assets/Sprites/Characters/Golem/Walking",
        "Assets/Sprites/Characters/Orc/Walking",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_1/Walk",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_2/Walk"
    };
    static readonly string[] EmoteFolders = {
        "Assets/Sprites/Characters/EvilMan/Kicking",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_1/Slashing",
        "Assets/Sprites/Characters/FallenAngel/Fallen_Angels_2/Throwing",
        "Assets/Sprites/Characters/Golem/Kicking",
        "Assets/Sprites/Characters/Orc/Throwing",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_1/Attack_1",
        "Assets/Sprites/Characters/Warrior/Front/Warrior_clothes_2/Attack_1"
    };
    static readonly string[] Names = { "The Reaper", "Fallen Angel 1", "Fallen Angel 2", "Golem", "Orc", "Warrior 1", "Warrior 2" };

    [MenuItem("Tools/Circus/Build 2.5D Island Race")]
    public static void Build()
    {
        foreach (var folder in IdleFolders.Concat(WalkFolders).Concat(EmoteFolders)) EnsureSprites(folder);
        var sprites = new Sprite[7]; var animators = new RuntimeAnimatorController[7];
        for (int i=0;i<7;i++) { sprites[i]=FirstSprite(IdleFolders[i]); animators[i]=MakeAnimator(i); }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Circus";
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera"; cameraObject.transform.SetPositionAndRotation(new Vector3(8,13,-17),Quaternion.Euler(32,-15,0));
        var cam=cameraObject.GetComponent<Camera>();cam.fieldOfView=48;cam.backgroundColor=new Color32(9,24,49,255);cam.clearFlags=CameraClearFlags.SolidColor;
        var lightObject=new GameObject("Circus Key Light",typeof(Light));var light=lightObject.GetComponent<Light>();light.type=LightType.Directional;light.color=new Color32(255,226,190,255);light.intensity=1.4f;lightObject.transform.rotation=Quaternion.Euler(48,-32,0);
        var systems=new GameObject("Game Systems");systems.AddComponent<CircusGameController>();
        var controller=systems.GetComponent<CircusGameController>();var so=new SerializedObject(controller);
        so.FindProperty("characterSprites").arraySize=7;so.FindProperty("characterAnimations").arraySize=7;
        for(int i=0;i<7;i++){so.FindProperty("characterSprites").GetArrayElementAtIndex(i).objectReferenceValue=sprites[i];so.FindProperty("characterAnimations").GetArrayElementAtIndex(i).objectReferenceValue=animators[i];}
        string[] tracks={"Assets/Sounds/Casual & Relaxing Game Music/Happy.wav","Assets/Sounds/Casual & Relaxing Game Music/Forest.wav","Assets/Sounds/Casual & Relaxing Game Music/Mystery.wav","Assets/Sounds/Casual & Relaxing Game Music/Space Walk.wav","Assets/Sounds/Casual & Relaxing Game Music/Darkness.wav"};
        so.FindProperty("musicTracks").arraySize=tracks.Length;for(int i=0;i<tracks.Length;i++)so.FindProperty("musicTracks").GetArrayElementAtIndex(i).objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>(tracks[i]);
        so.FindProperty("diceSound").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/ShakingDice.mp3");
        so.FindProperty("hopSound").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Free UI Click Sound Effects Pack/AUDIO/Wooden/SFX_UI_Click_Organic_Wooden_Thin_1.wav");
        so.FindProperty("uiSound").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Free UI Click Sound Effects Pack/AUDIO/Wooden/SFX_UI_Click_Organic_Wooden_Select_1.wav");
        so.ApplyModifiedPropertiesWithoutUndo();
        var eventSystem=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Debug.Log("Built 2.5D race scene with separated island platforms, 7 animated characters, HUD, pause, settings and persistent leaderboard.");
    }

    static void EnsureSprites(string folder)
    {
        foreach(var guid in AssetDatabase.FindAssets("",new[]{folder}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))continue;var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer!=null&&(importer.textureType!=TextureImporterType.Sprite||importer.spriteImportMode!=SpriteImportMode.Single))
            {importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.SaveAndReimport();}
        }
    }

    static Sprite FirstSprite(string folder)
    {
        if(!AssetDatabase.IsValidFolder(folder)) { Debug.LogError("Missing animation folder: "+folder);return null; }
        var path=AssetDatabase.FindAssets("t:Sprite",new[]{folder}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p,StringComparer.Ordinal).FirstOrDefault();
        var sprite=path==null?null:AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null)Debug.LogError("Missing sprite in "+folder);return sprite;
    }

    static RuntimeAnimatorController MakeAnimator(int index)
    {
        string folder="Assets/Animation/Racers";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Animation","Racers");
        string idlePath=folder+"/"+Names[index].Replace(" ","")+"_Idle.anim";
        string walkPath=folder+"/"+Names[index].Replace(" ","")+"_Walk.anim";
        var idle=MakeClip(IdleFolders[index],idlePath,.12f);
        var walk=MakeClip(WalkFolders[index],walkPath,.065f);
        var emote=MakeClip(EmoteFolders[index],folder+"/"+Names[index].Replace(" ","")+"_Emote.anim",.08f);
        string controllerPath=folder+"/"+Names[index].Replace(" ","")+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.parameters=System.Array.Empty<AnimatorControllerParameter>();
        controller.AddParameter("Walking",AnimatorControllerParameterType.Bool);controller.AddParameter("Cheer",AnimatorControllerParameterType.Trigger);
        var layer=controller.layers[0];var stateMachine=layer.stateMachine;
        foreach(var state in stateMachine.states.ToArray())stateMachine.RemoveState(state.state);
        foreach(var transition in stateMachine.anyStateTransitions)stateMachine.RemoveAnyStateTransition(transition);
        var idleState=stateMachine.AddState("Idle",new Vector3(240,60));idleState.motion=idle;
        var walkState=stateMachine.AddState("Walk",new Vector3(240,160));walkState.motion=walk;
        var emoteState=stateMachine.AddState("Emote",new Vector3(470,60));emoteState.motion=emote;
        stateMachine.defaultState=idleState;
        var toWalk=idleState.AddTransition(walkState);toWalk.AddCondition(AnimatorConditionMode.If,0,"Walking");toWalk.hasExitTime=false;toWalk.duration=.08f;
        var toIdle=walkState.AddTransition(idleState);toIdle.AddCondition(AnimatorConditionMode.IfNot,0,"Walking");toIdle.hasExitTime=false;toIdle.duration=.08f;
        var cheer=stateMachine.AddAnyStateTransition(emoteState);cheer.AddCondition(AnimatorConditionMode.If,0,"Cheer");cheer.hasExitTime=false;cheer.duration=.06f;cheer.canTransitionToSelf=false;
        var finishEmote=emoteState.AddTransition(idleState);finishEmote.hasExitTime=true;finishEmote.exitTime=1;finishEmote.duration=.08f;
        EditorUtility.SetDirty(controller);return controller;
    }

    static AnimationClip MakeClip(string folder,string path,float sampleRate)
    {
        var guids=AssetDatabase.FindAssets("t:Sprite",new[]{folder});
        var sprites=guids.Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p)).Where(s=>s!=null).ToArray();
        if(sprites.Length==0){Debug.LogError("No animation frames in "+folder);return null;}
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        clip.frameRate=1f/sampleRate;var keys=new ObjectReferenceKeyframe[sprites.Length];for(int i=0;i<keys.Length;i++)keys[i]=new ObjectReferenceKeyframe{time=i*sampleRate,value=sprites[i]};
        AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{type=typeof(SpriteRenderer),path=string.Empty,propertyName="m_Sprite"},keys);
        clip.wrapMode=WrapMode.Loop;EditorUtility.SetDirty(clip);return clip;
    }
}
