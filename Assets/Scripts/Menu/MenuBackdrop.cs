using UnityEngine;
using UnityEngine.UI;

/// <summary>Animated main menu background: drifting clouds, twinkling stars and a parade of the seven racers.</summary>
public sealed class MenuBackdrop : MonoBehaviour
{
    void Start()
    {
        var A = CircusAssets.Get;
        var background = GameObject.Find("Canvas/Panel");
        if (A == null || background == null) return;

        var layer = UiKit.Rect(background.transform, "Animated backdrop", Vector2.zero, Vector2.zero);
        UiKit.Stretch(layer);
        layer.SetAsFirstSibling();

        if (A.cloudSprite != null)
        {
            var clouds = new[] { new Vector3(-700, 380, 420), new Vector3(520, 430, 330), new Vector3(-80, 470, 260), new Vector3(820, 120, 380), new Vector3(-860, -60, 300) };
            for (int i = 0; i < clouds.Length; i++)
            {
                var cloud = UiKit.Image(layer, "Cloud", A.cloudSprite, new Color(1, 1, 1, .5f), new Vector2(clouds[i].x, clouds[i].y), new Vector2(clouds[i].z, clouds[i].z * .55f));
                var drift = cloud.gameObject.AddComponent<UiDrift>(); drift.speed = 14f + i * 5f; drift.range = 1150f;
            }
        }

        for (int i = 0; i < 16; i++)
        {
            float x = Random.Range(-920f, 920f), y = Random.Range(-300f, 500f);
            if (Mathf.Abs(x) < 560 && y > -380) x = Mathf.Sign(x == 0 ? 1 : x) * Random.Range(620f, 920f); // keep the centre panel clear
            var star = UiKit.Image(layer, "Twinkle", A.iconWhiteStar != null ? A.iconWhiteStar : A.iconStar, new Color(1, .95f, .7f, .55f), new Vector2(x, y), Vector2.one * Random.Range(18f, 38f));
            var wobble = star.gameObject.AddComponent<UiWobble>(); wobble.bob = 4; wobble.rotate = 25; wobble.pulse = .25f; wobble.phase = Random.value * 6f; wobble.speed = Random.Range(1f, 2.2f);
        }

        if (A.characters != null)
        {
            for (int i = 0; i < A.characters.Length; i++)
            {
                var c = A.characters[i];
                if (c == null || c.walkFrames == null || c.walkFrames.Length == 0) continue;
                var walker = UiKit.Image(layer, "Parade " + c.displayName, c.walkFrames[0], Color.white, new Vector2(-1100 - i * 230, -455), new Vector2(170, 170));
                walker.preserveAspect = true;
                var flip = walker.gameObject.AddComponent<UiFlipbook>(); flip.frames = c.walkFrames; flip.fps = 14;
                var drift = walker.gameObject.AddComponent<UiDrift>(); drift.speed = 110f; drift.range = 1150f + 7 * 230 * .5f; drift.bounce = true;
            }
        }
    }
}

/// <summary>Cycles through sprite frames on a UI Image (unscaled time).</summary>
public sealed class UiFlipbook : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 12f;
    Image image;
    void Awake() => image = GetComponent<Image>();
    void Update()
    {
        if (frames == null || frames.Length == 0 || image == null) return;
        image.sprite = frames[(int)(Time.unscaledTime * fps) % frames.Length];
    }
}

/// <summary>Moves a UI element horizontally across the screen and wraps around.</summary>
public sealed class UiDrift : MonoBehaviour
{
    public float speed = 20f, range = 1100f;
    public bool bounce;
    RectTransform rect;
    float baseY;
    void Awake() { rect = (RectTransform)transform; baseY = rect.anchoredPosition.y; }
    void Update()
    {
        var p = rect.anchoredPosition;
        p.x += speed * Time.unscaledDeltaTime;
        if (p.x > range) p.x -= range * 2f;
        p.y = bounce ? baseY + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f + p.x * .01f)) * 10f : baseY;
        rect.anchoredPosition = p;
    }
}
