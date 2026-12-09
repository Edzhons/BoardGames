using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// A character on the board (Circus racer or Lucky Strip player): animated billboard sprite, shadow, name tag and
/// status markers, plus the hop / flight / sink animations both games use.
/// </summary>
public sealed class RacerView : MonoBehaviour
{
    float bodyHeight = 1.5f, scale = 1f;

    SpriteRenderer body, activeRing, shieldBubble, lockIcon;
    Transform pivot, bodyTransform;
    Animator animator;
    TextMeshPro nameTag;
    Vector3 bodyBaseScale;
    float facing = 1f;
    bool hovered;

    public Color Color { get; private set; }

    /// <param name="scale">1 for a Circus racer; Lucky Strip players are a little smaller.</param>
    public static RacerView Create(string racerName, int characterIndex, Color color, Transform parent, float scale = 1f)
    {
        var A = CircusAssets.Get;
        var character = A.CharacterAt(characterIndex);
        var go = new GameObject("Racer " + racerName);
        go.transform.SetParent(parent, false);
        var view = go.AddComponent<RacerView>();
        view.scale = scale;
        view.bodyHeight = 1.5f * scale;
        view.Build(racerName, character, color);
        return view;
    }

    void Build(string racerName, CircusAssets.Character character, Color color)
    {
        var A = CircusAssets.Get;
        Color = color;

        var shadow = WorldKit.Sprite(transform, "Shadow", A.shadowSprite, new Vector3(0, .02f, 0), .55f * scale, new Color(0, 0, 0, .45f), 1);
        shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
        shadow.transform.localScale = new Vector3(shadow.transform.localScale.x * 1.6f, shadow.transform.localScale.y, 1);

        activeRing = WorldKit.Sprite(transform, "Active ring", A.glowRingSprite, new Vector3(0, .03f, 0), 1.25f * Mathf.Max(scale, .8f), color, 2);
        activeRing.transform.localRotation = Quaternion.Euler(90, 0, 0);
        activeRing.gameObject.AddComponent<Pulser>().amount = .1f;
        activeRing.enabled = false;

        pivot = new GameObject("Billboard pivot").transform;
        pivot.SetParent(transform, false);
        pivot.gameObject.AddComponent<Billboard>();

        Sprite first = character != null ? (character.portrait != null ? character.portrait : (character.idleFrames != null && character.idleFrames.Length > 0 ? character.idleFrames[0] : null)) : null;
        body = WorldKit.Sprite(pivot, "Body", first, Vector3.zero, bodyHeight, null, 10);
        bodyTransform = body.transform;
        if (first != null) bodyTransform.localPosition = new Vector3(0, -first.bounds.min.y * bodyTransform.localScale.y, 0);
        bodyBaseScale = bodyTransform.localScale;
        if (character != null && character.controller != null)
        {
            animator = body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = character.controller;
        }

        shieldBubble = WorldKit.Sprite(pivot, "Shield bubble", A.glowRingSprite, new Vector3(0, bodyHeight * .5f, -.05f), bodyHeight * 1.25f, new Color32(120, 255, 250, 230), 12);
        shieldBubble.gameObject.AddComponent<Pulser>().amount = .05f;
        shieldBubble.enabled = false;

        nameTag = WorldKit.WorldText(pivot, "Name tag", racerName, new Vector3(0, bodyHeight + .32f, 0), 3.4f * TagScale, color);
        UiKit.ApplyOutline(nameTag, .32f);
        nameTag.sortingOrder = 20;

        lockIcon = WorldKit.Sprite(pivot, "Caged icon", A.iconLock, new Vector3(0, bodyHeight + .85f, 0), .5f * TagScale, null, 21);
        lockIcon.enabled = false;
    }

    /// <summary>Raises the name tag so tags of racers sharing an island don't overlap.</summary>
    public void SetTagLift(float lift)
    {
        var p = nameTag.transform.localPosition;
        p.y = Mathf.MoveTowards(p.y, bodyHeight + .32f + lift, Time.deltaTime * 4f);
        nameTag.transform.localPosition = p;
    }

    public void SetTagVisible(bool visible) { if (nameTag.enabled != visible) nameTag.enabled = visible; }

    float TagScale => Mathf.Max(scale, .75f);

    public void SetActive(bool active)
    {
        activeRing.enabled = active;
        nameTag.fontSize = (active ? 4.2f : 3.4f) * TagScale;
    }

    public void SetTagText(string text) => nameTag.text = text;

    /// <summary>Mouse-over feedback: the character grows a little (eased in Update).</summary>
    public void SetHovered(bool on) => hovered = on;

    public SpriteRenderer Body => body;

    void Update()
    {
        float target = hovered ? 1.18f : 1f;
        float current = pivot.localScale.x;
        if (!Mathf.Approximately(current, target)) pivot.localScale = Vector3.one * Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 2.5f);
    }

    public void SetShield(bool on) => shieldBubble.enabled = on;
    public void SetCaged(bool on) => lockIcon.enabled = on;

    public void Cheer() { if (animator != null) animator.SetTrigger("Cheer"); }
    public void Hurt() { if (animator != null) animator.SetTrigger("Hurt"); StartCoroutine(FlashRed()); }
    void SetWalking(bool walking) { if (animator != null) animator.SetBool("Walking", walking); }

    void Face(Vector3 direction)
    {
        var cam = Camera.main;
        if (cam == null) return;
        float side = Vector3.Dot(direction, cam.transform.right);
        if (Mathf.Abs(side) > .05f) facing = Mathf.Sign(side);
        body.flipX = facing < 0;
    }

    /// <summary>A single hop between islands with squash &amp; stretch. Backwards hops keep facing ahead (a moonwalk).</summary>
    public IEnumerator Hop(Vector3 target, float duration, float height = .9f, bool backwards = false)
    {
        Vector3 start = transform.position;
        Face(backwards ? start - target : target - start);
        SetWalking(true);
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(.01f, duration);
            float k = Mathf.Clamp01(t);
            transform.position = Vector3.Lerp(start, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * height;
            float stretch = 1f + Mathf.Sin(k * Mathf.PI) * .12f;
            bodyTransform.localScale = new Vector3(bodyBaseScale.x / stretch, bodyBaseScale.y * stretch, bodyBaseScale.z);
            yield return null;
        }
        transform.position = target;
        yield return Squash(.07f);
    }

    public void StopWalking() => SetWalking(false);

    /// <summary>Big cannon flight with a spin.</summary>
    public IEnumerator Fly(Vector3 target, float duration, float height)
    {
        Vector3 start = transform.position;
        Face(target - start);
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            transform.position = Vector3.Lerp(start, target, k) + Vector3.up * 4f * height * k * (1 - k);
            bodyTransform.localRotation = Quaternion.Euler(0, 0, -k * 720f * facing);
            yield return null;
        }
        bodyTransform.localRotation = Quaternion.identity;
        transform.position = target;
        yield return Squash(.12f);
    }

    /// <summary>Spin and shrink into a whirlpool.</summary>
    public IEnumerator Sink(float duration)
    {
        float t = 0;
        Vector3 start = transform.position;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            bodyTransform.localRotation = Quaternion.Euler(0, 0, k * 900f);
            bodyTransform.localScale = bodyBaseScale * (1f - k);
            transform.position = start + Vector3.down * k * .6f;
            yield return null;
        }
    }

    /// <summary>Pop back up out of the water at a new spot.</summary>
    public IEnumerator Rise(Vector3 at, float duration)
    {
        transform.position = at;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Clamp01(t);
            float overshoot = 1f + Mathf.Sin(k * Mathf.PI) * .25f;
            bodyTransform.localRotation = Quaternion.Euler(0, 0, (1 - k) * 540f);
            bodyTransform.localScale = bodyBaseScale * k * overshoot;
            yield return null;
        }
        bodyTransform.localRotation = Quaternion.identity;
        bodyTransform.localScale = bodyBaseScale;
    }

    IEnumerator Squash(float amount)
    {
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / .14f;
            float s = 1f - Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * amount;
            bodyTransform.localScale = new Vector3(bodyBaseScale.x / s, bodyBaseScale.y * s, bodyBaseScale.z);
            yield return null;
        }
        bodyTransform.localScale = bodyBaseScale;
    }

    IEnumerator FlashRed()
    {
        for (int i = 0; i < 3; i++)
        {
            body.color = new Color(1f, .45f, .45f);
            yield return new WaitForSeconds(.09f);
            body.color = Color.white;
            yield return new WaitForSeconds(.09f);
        }
    }
}
