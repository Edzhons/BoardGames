using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Functional settings page opened from the retained main menu.</summary>
public sealed class MainMenuSettingsController : MonoBehaviour
{
    GameObject page;
    Slider musicSlider, effectsSlider;
    TMP_Dropdown resolutionDropdown;
    Button qualityButton;
    AudioSource musicSource, effectsSource;

    void Awake()
    {
        var sound = FindFirstObjectByType<SoundEffectsScript>();
        effectsSource = sound != null ? sound.effectsSource : null;
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (source != effectsSource && source.clip != null) { musicSource = source; break; }
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        if (effectsSource == null) effectsSource = gameObject.AddComponent<AudioSource>();
        musicSource.volume=PlayerPrefs.GetFloat("MusicVolume",.35f);
        effectsSource.volume=PlayerPrefs.GetFloat("EffectsVolume",.8f);
        QualitySettings.globalTextureMipmapLimit=Mathf.Clamp(PlayerPrefs.GetInt("TextureQuality",0),0,2);

        var buttonObject = GameObject.Find("SettingsButton");
        var settingsButton = buttonObject != null ? buttonObject.GetComponent<Button>() : null;
        if (settingsButton == null) { Debug.LogWarning("Main menu Settings button was not found."); return; }
        BuildPage();
        settingsButton.onClick.AddListener(Open);
    }

    void Update() { if (page != null && page.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close(); }

    void BuildPage()
    {
        var root = new GameObject("Main Menu Settings", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
        page = new GameObject("Settings page", typeof(RectTransform), typeof(Image)); page.transform.SetParent(root.transform,false);
        var pageRect=page.GetComponent<RectTransform>();pageRect.anchorMin=Vector2.zero;pageRect.anchorMax=Vector2.one;pageRect.offsetMin=pageRect.offsetMax=Vector2.zero;page.GetComponent<Image>().color=new Color(0.035f,0.06f,0.1f,.96f);
        Panel(page.transform,"Settings card",Vector2.zero,new Vector2(740,680),new Color32(239,217,143,255));
        Label(page.transform,"SETTINGS",new Vector2(0,275),new Vector2(560,70),34,new Color32(55,46,34,255),FontStyles.Bold);
        Label(page.transform,"MUSIC VOLUME",new Vector2(-190,170),new Vector2(270,42),20,new Color32(55,46,34,255),FontStyles.Bold);
        musicSlider=AddSlider(page.transform,"Music volume",new Vector2(165,170),PlayerPrefs.GetFloat("MusicVolume",.35f),v=>{musicSource.volume=v;PlayerPrefs.SetFloat("MusicVolume",v);});
        Label(page.transform,"SOUND EFFECTS",new Vector2(-190,80),new Vector2(270,42),20,new Color32(55,46,34,255),FontStyles.Bold);
        effectsSlider=AddSlider(page.transform,"Effects volume",new Vector2(165,80),PlayerPrefs.GetFloat("EffectsVolume",.8f),v=>{effectsSource.volume=v;PlayerPrefs.SetFloat("EffectsVolume",v);});
        Label(page.transform,"SCREEN RESOLUTION",new Vector2(-150,-20),new Vector2(300,42),20,new Color32(55,46,34,255),FontStyles.Bold);
        var dropdown=TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());dropdown.name="Screen resolution";dropdown.transform.SetParent(page.transform,false);var dr=dropdown.GetComponent<RectTransform>();dr.anchorMin=dr.anchorMax=new Vector2(.5f,.5f);dr.anchoredPosition=new Vector2(190,-20);dr.sizeDelta=new Vector2(260,48);
        resolutionDropdown=dropdown.GetComponent<TMP_Dropdown>();resolutionDropdown.ClearOptions();resolutionDropdown.AddOptions(new List<string>{"1280 x 720","1600 x 900","1920 x 1080"});resolutionDropdown.value=Mathf.Clamp(PlayerPrefs.GetInt("Resolution",2),0,2);resolutionDropdown.onValueChanged.AddListener(ApplyResolution);
        qualityButton=AddButton(page.transform,"QUALITY",new Vector2(0,-110),new Vector2(390,58),new Color32(68,130,91,255),CycleQuality);UpdateQuality();
        AddButton(page.transform,"RETURN TO MENU",new Vector2(0,-220),new Vector2(390,64),new Color32(214,139,61,255),Close);
        page.SetActive(false);
    }

    void ApplyResolution(int index){int[,] sizes={{1280,720},{1600,900},{1920,1080}};Screen.SetResolution(sizes[index,0],sizes[index,1],Screen.fullScreen);PlayerPrefs.SetInt("Resolution",index);}
    void CycleQuality(){QualitySettings.globalTextureMipmapLimit=(QualitySettings.globalTextureMipmapLimit+1)%3;PlayerPrefs.SetInt("TextureQuality",QualitySettings.globalTextureMipmapLimit);UpdateQuality();}
    void UpdateQuality(){if(qualityButton!=null){var label=qualityButton.GetComponentInChildren<TextMeshProUGUI>();if(label!=null)label.text="TEXTURE QUALITY: "+new[]{"FULL","HALF","QUARTER"}[Mathf.Clamp(QualitySettings.globalTextureMipmapLimit,0,2)];}}
    void Open(){if(page!=null)page.SetActive(true);}
    void Close(){if(page!=null)page.SetActive(false);}
    Slider AddSlider(Transform parent,string name,Vector2 position,float initial,UnityEngine.Events.UnityAction<float> changed){var go=DefaultControls.CreateSlider(new DefaultControls.Resources());go.name=name;go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=new Vector2(300,30);var slider=go.GetComponent<Slider>();slider.value=initial;slider.onValueChanged.AddListener(changed);return slider;}
    void Panel(Transform parent,string name,Vector2 position,Vector2 size,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;go.GetComponent<Image>().color=color;}
    TextMeshProUGUI Label(Transform parent,string value,Vector2 position,Vector2 size,float fontSize,Color color,FontStyles style=FontStyles.Normal){var go=new GameObject(value,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;var text=go.GetComponent<TextMeshProUGUI>();text.font=TMP_Settings.defaultFontAsset;text.text=value;text.fontSize=fontSize;text.color=color;text.fontStyle=style;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;}
    Button AddButton(Transform parent,string caption,Vector2 position,Vector2 size,Color color,UnityEngine.Events.UnityAction click){var go=new GameObject(caption+" button",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;var image=go.GetComponent<Image>();image.color=color;var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(click);var label=Label(rect,caption,Vector2.zero,size-Vector2.one*12,18,Color.white,FontStyles.Bold);label.raycastTarget=false;return button;}
}
