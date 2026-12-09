using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Central asset registry shared by the menu and both board games. It lives in Resources so runtime-built UI and
/// board pieces can find sprites, sounds and materials without hard scene wiring.
/// Filled by Tools → Circus → Setup Project (see Editor/CircusProjectSetup.cs).
/// </summary>
[CreateAssetMenu(menuName = "Circus/Asset Registry", fileName = "CircusAssets")]
public sealed class CircusAssets : ScriptableObject
{
    static CircusAssets instance;
    public static CircusAssets Get
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<CircusAssets>("CircusAssets");
                if (instance == null) Debug.LogError("Resources/CircusAssets is missing. Run Tools → Circus → Setup Project.");
            }
            return instance;
        }
    }

    [Serializable]
    public sealed class Character
    {
        public string displayName;
        public Sprite portrait;
        public RuntimeAnimatorController controller;
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
    }

    [Header("Characters (same order as the menu selection)")]
    public Character[] characters = new Character[0];

    [Header("Fonts")]
    public TMP_FontAsset headingFont;
    public TMP_FontAsset bodyFont;

    [Header("Panels & buttons")]
    public Sprite panelYellow;
    public Sprite panelCream, panelBlue, panelPurple, panelPink;
    public Sprite buttonGreen, buttonOrange, buttonRed, buttonBlue, buttonPurple, buttonTeal, buttonYellow;
    public Sprite circleGreen, circleOrange, circleRed, circleBlue, circlePurple, circleTeal, circleYellow;
    public Sprite ribbon, sliderBack, sliderFill;
    public Sprite medalGold, medalSilver, medalBronze;

    [Header("Icons")]
    public Sprite iconStar;
    public Sprite iconLightning, iconHeart, iconCoin, iconDiamond, iconLock, iconPerson, iconFlag, iconClock,
        iconPlay, iconPause, iconRestart, iconList, iconInfo, iconGear, iconQuestion, iconMusic, iconSound,
        iconGamepad, iconArrow, iconPlus, iconMinus, iconTrophy, iconExclamation, iconPeople, iconCheck,
        iconCross, iconFastForward, iconWhiteStar;

    [Header("Game previews (character select)")]
    public Sprite previewCircus;
    public Sprite previewLuckyStrip;

    [Header("Cursors")]
    public Texture2D cursorDefault;
    public Texture2D cursorHover, cursorClick;

    [Header("Audio")]
    public AudioClip[] musicTracks = new AudioClip[0];
    public AudioClip click, hover, back, toggle, diceShake, diceHit, hop, good, bad, cannon, whoosh, splash, win, coin;
    [Tooltip("Lucky Strip: jackpot, bust, chips, police siren and slot machine sounds")]
    public AudioClip boing, slip, chips, siren, slotSpin;

    [Header("World")]
    public Material litTemplate;
    public Material glowTemplate;
    public Material particleMaterial;
    public Material waterMaterial;
    public Material skybox;
    public Material skyboxSunset;
    public Material diceMaterial;
    public GameObject dicePrefab;
    public GameObject decorIsland;
    public Texture2D grassTexture, sandTexture, checkerTexture, stripeTexture;
    public Sprite shadowSprite, swirlSprite, glowRingSprite, cloudSprite;

    public Sprite Preview(BoardGame game) => game == BoardGame.LuckyStrip ? previewLuckyStrip : previewCircus;

    public static void SetCursor(Texture2D texture)
    {
        if (texture != null) Cursor.SetCursor(texture, Vector2.zero, CursorMode.ForceSoftware);
    }

    public Sprite Button(UiColor color)
    {
        switch (color)
        {
            case UiColor.Orange: return buttonOrange;
            case UiColor.Red: return buttonRed;
            case UiColor.Blue: return buttonBlue;
            case UiColor.Purple: return buttonPurple;
            case UiColor.Teal: return buttonTeal;
            case UiColor.Yellow: return buttonYellow;
            default: return buttonGreen;
        }
    }

    public Sprite Circle(UiColor color)
    {
        switch (color)
        {
            case UiColor.Orange: return circleOrange;
            case UiColor.Red: return circleRed;
            case UiColor.Blue: return circleBlue;
            case UiColor.Purple: return circlePurple;
            case UiColor.Teal: return circleTeal;
            case UiColor.Yellow: return circleYellow;
            default: return circleGreen;
        }
    }

    public Character CharacterAt(int index)
    {
        if (characters == null || characters.Length == 0) return null;
        return characters[Mathf.Clamp(index, 0, characters.Length - 1)];
    }
}

public enum UiColor { Green, Orange, Red, Blue, Purple, Teal, Yellow }
