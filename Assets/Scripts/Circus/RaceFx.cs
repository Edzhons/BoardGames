using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Runtime particle effects and floating text for the race.</summary>
public static class RaceFx
{
    static ParticleSystem Create(string name, Transform parent, Vector3 position)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = CircusAssets.Get.particleMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    /// <summary>Gentle looping sparkles rising from a tile.</summary>
    public static void AmbientSparkles(Transform parent, Color color)
    {
        var ps = Create("Sparkles", parent, parent.position + Vector3.up * .2f);
        var main = ps.main;
        main.loop = true; main.duration = 2f; main.startLifetime = 1.6f; main.startSpeed = .35f;
        main.startSize = new ParticleSystem.MinMaxCurve(.06f, .16f); main.startColor = color; main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -.05f;
        var scaled = ps.gameObject.AddComponent<QualityScaledEmission>(); scaled.baseRate = 7; scaled.baseMaxParticles = 40; scaled.Refresh();
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .75f; shape.rotation = new Vector3(90, 0, 0);
        var fade = ps.colorOverLifetime; fade.enabled = true; fade.color = FadeGradient(Color.white);
        ps.Play();
    }

    /// <summary>One-shot burst (stars, confetti, sparks). Destroys itself afterwards.</summary>
    public static void Burst(Vector3 position, Color a, Color b, int count = 40, float speed = 4f, float size = .22f, float gravity = .6f, float lifetime = 1.2f)
    {
        count = Mathf.Max(4, Mathf.RoundToInt(count * GraphicsQuality.ParticleScale));
        var ps = Create("Burst", null, position);
        var main = ps.main;
        main.loop = false; main.duration = .2f; main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed); main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b); main.gravityModifier = gravity; main.maxParticles = count;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = ps.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .25f;
        var fade = ps.colorOverLifetime; fade.enabled = true; fade.color = FadeGradient(Color.white);
        ps.Play();
    }

    public static void Confetti(Vector3 position)
    {
        Burst(position, new Color32(255, 90, 110, 255), new Color32(255, 220, 80, 255), 70, 7f, .3f, .9f, 2.2f);
        Burst(position, new Color32(90, 200, 255, 255), new Color32(140, 255, 140, 255), 70, 7f, .3f, .9f, 2.2f);
    }

    public static void Smoke(Vector3 position)
    {
        Burst(position, new Color(.85f, .85f, .9f, .9f), new Color(.6f, .6f, .65f, .8f), 24, 2.2f, .9f, -.15f, 1.3f);
        Burst(position, new Color32(255, 200, 80, 255), new Color32(255, 120, 60, 255), 18, 5f, .25f, .3f, .5f);
    }

    public static void Splash(Vector3 position)
    {
        Burst(position, new Color32(160, 230, 255, 255), new Color32(255, 255, 255, 255), 45, 5f, .2f, 1.6f, 1.1f);
    }

    /// <summary>Text that pops up above a point, floats upward and fades.</summary>
    public static void Popup(MonoBehaviour host, Vector3 position, string text, Color color)
    {
        var tmp = WorldKit.WorldText(null, "Popup " + text, text, position, 7f, color);
        tmp.gameObject.AddComponent<Billboard>();
        UiKit.ApplyOutline(tmp, .3f);
        host.StartCoroutine(Float(tmp));
    }

    static IEnumerator Float(TextMeshPro tmp)
    {
        Vector3 start = tmp.transform.position;
        float t = 0;
        while (t < 1.4f && tmp != null)
        {
            t += Time.deltaTime;
            float pop = t < .15f ? Mathf.Lerp(.3f, 1.15f, t / .15f) : Mathf.Lerp(1.15f, 1f, (t - .15f) / .2f);
            tmp.transform.localScale = Vector3.one * Mathf.Max(.3f, pop);
            tmp.transform.position = start + Vector3.up * t * .9f;
            tmp.alpha = Mathf.Clamp01((1.4f - t) / .4f);
            yield return null;
        }
        if (tmp != null) Object.Destroy(tmp.gameObject);
    }

    static Gradient FadeGradient(Color color)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) });
        return g;
    }
}
