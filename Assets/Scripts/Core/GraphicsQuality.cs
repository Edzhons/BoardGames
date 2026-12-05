using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Applies the LOW / MEDIUM / HIGH graphics setting to whatever scene is open:
/// texture resolution, shadows, anti-aliasing, post-processing (bloom, colour grading) and particle amounts.
/// Runs on every scene load and again whenever the setting changes, so the pause-menu settings act immediately.
/// </summary>
public static class GraphicsQuality
{
    public const int Low = 0, Medium = 1, High = 2;

    /// <summary>Multiplier for particle counts and emission rates.</summary>
    public static float ParticleScale => new[] { .3f, .6f, 1f }[GameSettings.GraphicsQuality];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded += (_, __) => Apply();
        GameSettings.Changed += Apply;
    }

    public static void Apply()
    {
        int level = GameSettings.GraphicsQuality;

        // Textures: full, half or quarter resolution (affects mipmapped 3D textures; UI sprites stay crisp).
        QualitySettings.globalTextureMipmapLimit = High - level;

        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.targetTexture != null) continue; // the dice tray camera renders into the HUD texture
            var data = cam.GetUniversalAdditionalCameraData();
            var baseline = Baseline(cam.gameObject, data.renderPostProcessing);
            data.antialiasing = level == High ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                : level == Medium ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderPostProcessing = baseline.enabledByDefault && level != Low;
        }

        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            var baseline = Baseline(light.gameObject, light.shadows != LightShadows.None);
            if (!baseline.enabledByDefault) continue;
            light.shadows = level == High ? LightShadows.Soft : level == Medium ? LightShadows.Hard : LightShadows.None;
        }

        foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
        {
            if (volume.sharedProfile == null) continue;
            // volume.profile gives this scene its own copy, so the project asset is never modified.
            if (volume.profile.TryGet<Bloom>(out var bloom)) bloom.active = level == High;
        }

        foreach (var emitter in Object.FindObjectsByType<QualityScaledEmission>(FindObjectsSortMode.None)) emitter.Refresh();
    }

    static GraphicsBaseline Baseline(GameObject go, bool currentlyEnabled)
    {
        var baseline = go.GetComponent<GraphicsBaseline>();
        if (baseline == null)
        {
            baseline = go.AddComponent<GraphicsBaseline>();
            baseline.enabledByDefault = currentlyEnabled; // remember how the scene was authored before we touch it
        }
        return baseline;
    }
}

/// <summary>Remembers whether a camera's post-processing or a light's shadows were on before quality changes.</summary>
public sealed class GraphicsBaseline : MonoBehaviour
{
    public bool enabledByDefault;
}

/// <summary>Looping particle emitter whose rate follows the graphics quality.</summary>
public sealed class QualityScaledEmission : MonoBehaviour
{
    public float baseRate;
    public int baseMaxParticles;

    public void Refresh()
    {
        var ps = GetComponent<ParticleSystem>();
        if (ps == null) return;
        var emission = ps.emission; emission.rateOverTime = baseRate * GraphicsQuality.ParticleScale;
        var main = ps.main; main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(baseMaxParticles * GraphicsQuality.ParticleScale));
    }
}
