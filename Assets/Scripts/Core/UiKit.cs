using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Small builder for the cartoon UI used everywhere in the game (panels, ribbons, chunky buttons,
/// sliders and selectors) so the race HUD, pause menu, settings and leaderboard share one look.
/// All positions are in a 1920×1080 reference canvas, anchored to the parent's centre unless stated.
/// </summary>
public static class UiKit
{
    public static readonly Color Ink = new Color32(72, 44, 26, 255);
    public static readonly Color SoftInk = new Color32(120, 84, 48, 255);
    public static readonly Color Cream = new Color32(255, 248, 230, 255);
    public static readonly Color Outline = new Color32(52, 30, 18, 255);

    static CircusAssets A => CircusAssets.Get;

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    /// <summary>Anchors a rect to a screen corner/edge. anchor (0..1, 0..1), position relative to that anchor.</summary>
    public static RectTransform Anchor(RectTransform rect, Vector2 anchor, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        return rect;
    }

    public static Image Image(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size, bool sliced = false, float pixelsPerUnitMultiplier = 1f)
    {
        var rect = Rect(parent, name, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        if (sliced && sprite != null && sprite.border != Vector4.zero) { image.type = UnityEngine.UI.Image.Type.Sliced; image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier; }
        else image.preserveAspect = sprite != null && !sliced;
        return image;
    }

    /// <summary>Full-screen dimmer that also blocks clicks to whatever is behind it.</summary>
    public static Image Overlay(Transform parent, string name, Color color)
    {
        var rect = Rect(parent, name, Vector2.zero, Vector2.zero);
        Stretch(rect);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return image;
    }

    public static Image Panel(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, float multiplier = 1.4f)
    {
        var shadow = Image(parent, name + " shadow", sprite, new Color(0, 0, 0, .28f), position + new Vector2(0, -10), size, true, multiplier);
        var image = Image(parent, name, sprite, Color.white, position, size, true, multiplier);
        image.raycastTarget = true;
        return image;
    }

    public static TextMeshProUGUI Text(Transform parent, string value, float fontSize, Color color, Vector2 position, Vector2 size,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool heading = false, string name = null)
    {
        var rect = Rect(parent, name ?? ("Text " + Shorten(value)), position, size);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        var font = heading ? A?.headingFont : A?.bodyFont;
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    /// <summary>Baloo 2's heavy face makes the same outline width look thinner than in the old font.</summary>
    const float OutlineBoost = 1.35f;

    static readonly Dictionary<string, Material> outlineMaterials = new Dictionary<string, Material>();

    /// <summary>
    /// Gives text an outline through a shared material. Unlike TMP_Text.outlineWidth this also works on text created
    /// under an inactive parent (TMP has not initialised its material yet there) and keeps draw calls batched.
    /// </summary>
    public static void ApplyOutline(TMP_Text text, float width, Color32? color = null)
    {
        var font = text.font != null ? text.font : TMP_Settings.defaultFontAsset;
        if (font == null || font.material == null) return;
        Color32 c = color ?? (Color32)Outline;
        string key = font.GetInstanceID() + "/" + Mathf.RoundToInt(width * 1000) + "/" + c.r + "," + c.g + "," + c.b + "," + c.a;
        if (!outlineMaterials.TryGetValue(key, out var material) || material == null)
        {
            material = new Material(font.material) { name = font.name + " Outline " + width };
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, Mathf.Min(1f, width * OutlineBoost));
            material.SetColor(ShaderUtilities.ID_OutlineColor, c);
            ShaderUtilities.UpdateShaderRatios(material);
            outlineMaterials[key] = material;
        }
        text.fontSharedMaterial = material;
    }

    /// <summary>Heading text with a chunky dark outline, like the main menu logo.</summary>
    public static TextMeshProUGUI OutlinedText(Transform parent, string value, float fontSize, Color color, Vector2 position, Vector2 size,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center, float outline = .22f, string name = null)
    {
        var text = Text(parent, value, fontSize, color, position, size, alignment, true, name);
        ApplyOutline(text, outline);
        return text;
    }

    public static Button Button(Transform parent, string caption, UiColor color, Vector2 position, Vector2 size, Action onClick,
        float fontSize = 30f, string name = null)
    {
        var image = Image(parent, name ?? (caption + " button"), A?.Button(color), Color.white, position, size, true, 2.0f);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(.82f, .82f, .82f, 1f);
        colors.disabledColor = new Color(.55f, .55f, .55f, .75f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(() => onClick());
        image.gameObject.AddComponent<ButtonFx>();
        if (!string.IsNullOrEmpty(caption))
        {
            var label = OutlinedText(image.transform, caption, fontSize, Color.white, new Vector2(0, 3), size - new Vector2(30, 8), TextAlignmentOptions.Center, .26f, "Caption");
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = fontSize;
        }
        return button;
    }

    public static Button IconButton(Transform parent, Sprite icon, UiColor color, Vector2 position, float size, Action onClick, string name = null)
    {
        var image = Image(parent, name ?? "Icon button", A?.Circle(color), Color.white, position, new Vector2(size, size));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors; colors.pressedColor = new Color(.8f, .8f, .8f); colors.disabledColor = new Color(.55f, .55f, .55f, .75f); button.colors = colors;
        if (onClick != null) button.onClick.AddListener(() => onClick());
        image.gameObject.AddComponent<ButtonFx>();
        if (icon != null)
        {
            var glyph = Image(image.transform, "Icon", icon, Color.white, new Vector2(0, 2), new Vector2(size * .5f, size * .5f));
            glyph.preserveAspect = true;
            var shadow = glyph.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, .35f); shadow.effectDistance = new Vector2(0, -3);
        }
        return button;
    }

    /// <summary>Round coloured badge with an icon inside, used for tile types and statuses.</summary>
    public static Image Badge(Transform parent, Sprite icon, UiColor color, Vector2 position, float size, Color? iconTint = null)
    {
        var circle = Image(parent, "Badge", A?.Circle(color), Color.white, position, new Vector2(size, size));
        if (icon != null) Image(circle.transform, "Badge icon", icon, iconTint ?? Color.white, new Vector2(0, 1), new Vector2(size * .56f, size * .56f));
        return circle;
    }

    public static RectTransform Ribbon(Transform parent, string title, Vector2 position, float width, float fontSize = 52f)
    {
        float height = width * (165f / 673f);
        var ribbon = Image(parent, "Ribbon " + title, A?.ribbon, Color.white, position, new Vector2(width, height), true, 1.6f);
        ribbon.type = UnityEngine.UI.Image.Type.Sliced;
        var text = OutlinedText(ribbon.transform, title, fontSize, new Color32(255, 236, 120, 255), new Vector2(0, height * .06f), new Vector2(width * .7f, height * .7f), TextAlignmentOptions.Center, .28f, "Ribbon title");
        text.textWrappingMode = TextWrappingModes.NoWrap; text.enableAutoSizing = true; text.fontSizeMin = 18; text.fontSizeMax = fontSize;
        return (RectTransform)ribbon.transform;
    }

    public static Slider Slider(Transform parent, Vector2 position, Vector2 size, float value, Action<float> onChanged, string name = "Slider")
    {
        var root = Rect(parent, name, position, size);
        var slider = root.gameObject.AddComponent<Slider>();
        var back = Image(root, "Background", A?.sliderBack, Color.white, Vector2.zero, size, true, 2.2f);
        Stretch((RectTransform)back.transform);
        back.raycastTarget = true;
        var fillArea = Rect(root, "Fill Area", Vector2.zero, Vector2.zero); Stretch(fillArea); fillArea.offsetMin = new Vector2(6, 5); fillArea.offsetMax = new Vector2(-6, -5);
        var fill = Image(fillArea, "Fill", A?.sliderFill, Color.white, Vector2.zero, Vector2.zero, true, 2.2f);
        var fillRect = (RectTransform)fill.transform; fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = new Vector2(0, 1); fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        var handleArea = Rect(root, "Handle Slide Area", Vector2.zero, Vector2.zero); Stretch(handleArea); handleArea.offsetMin = new Vector2(size.y * .5f, 0); handleArea.offsetMax = new Vector2(-size.y * .5f, 0);
        var handle = Image(handleArea, "Handle", A?.circleYellow, Color.white, Vector2.zero, new Vector2(size.y * 1.55f, size.y * 1.55f));
        handle.raycastTarget = true;
        var handleRect = (RectTransform)handle.transform; handleRect.anchorMin = new Vector2(0, .5f); handleRect.anchorMax = new Vector2(0, .5f);
        slider.fillRect = fillRect; slider.handleRect = handleRect; slider.targetGraphic = handle;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = 0; slider.maxValue = 1; slider.SetValueWithoutNotify(value);
        if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
        return slider;
    }

    /// <summary>"&lt; VALUE &gt;" stepper. Returns the label so callers can refresh it.</summary>
    public static TextMeshProUGUI Selector(Transform parent, Vector2 position, float width, Action previous, Action next, string name = "Selector")
    {
        var root = Rect(parent, name, position, new Vector2(width, 64));
        var back = Image(root, "Value plate", A?.sliderBack, Color.white, Vector2.zero, new Vector2(width - 110, 54), true, 2.0f);
        IconButton(root, A?.iconArrow, UiColor.Orange, new Vector2(-width * .5f + 32, 0), 62, previous, name + " previous").transform.Find("Icon").localScale = new Vector3(-1, 1, 1);
        IconButton(root, A?.iconArrow, UiColor.Orange, new Vector2(width * .5f - 32, 0), 62, next, name + " next");
        var label = OutlinedText(root, "", 26, Color.white, new Vector2(0, 2), new Vector2(width - 140, 50), TextAlignmentOptions.Center, .2f, "Value");
        label.textWrappingMode = TextWrappingModes.NoWrap; label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = 26;
        return label;
    }

    public static string Shorten(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Length > 24 ? value.Substring(0, 24) : value;
    }

    public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
}

public static class FluentExtensions
{
    /// <summary>Tiny helper to configure an object inline.</summary>
    public static T Let<T>(this T value, Action<T> configure) { configure(value); return value; }
}

/// <summary>Hover/click juice for runtime-built buttons: a little scale bounce plus UI sounds.</summary>
public sealed class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    Vector3 baseScale = Vector3.one;
    float target = 1f, current = 1f;
    Selectable selectable;

    void Awake() { baseScale = transform.localScale; selectable = GetComponent<Selectable>(); }
    bool Interactable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e) { if (!Interactable) return; target = 1.06f; GameAudio.Hover(); CircusAssets.SetCursor(CircusAssets.Get?.cursorHover); }
    public void OnPointerExit(PointerEventData e) { target = 1f; CircusAssets.SetCursor(CircusAssets.Get?.cursorDefault); }
    public void OnPointerDown(PointerEventData e) { if (!Interactable) return; target = .94f; GameAudio.Click(); CircusAssets.SetCursor(CircusAssets.Get?.cursorClick); }
    public void OnPointerUp(PointerEventData e) { target = 1.06f; CircusAssets.SetCursor(CircusAssets.Get?.cursorHover); }
    void OnDisable() { target = current = 1f; transform.localScale = baseScale; CircusAssets.SetCursor(CircusAssets.Get?.cursorDefault); }

    void Update()
    {
        if (!Interactable) target = 1f;
        current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 1.6f);
        transform.localScale = baseScale * current;
    }
}

/// <summary>Gently bobs and rotates a UI element (unscaled time so it keeps moving while paused).</summary>
public sealed class UiWobble : MonoBehaviour
{
    public float bob = 6f, speed = 1.6f, rotate = 0f, pulse = 0f, phase;
    RectTransform rect; Vector2 basePosition; Vector3 baseScale;
    void Start() { rect = (RectTransform)transform; basePosition = rect.anchoredPosition; baseScale = rect.localScale; }
    void Update()
    {
        float t = Time.unscaledTime * speed + phase;
        rect.anchoredPosition = basePosition + new Vector2(0, Mathf.Sin(t) * bob);
        if (rotate != 0f) rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .8f) * rotate);
        if (pulse != 0f) rect.localScale = baseScale * (1f + Mathf.Sin(t * 1.3f) * pulse);
    }
}
