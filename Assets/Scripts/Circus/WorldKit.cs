using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Helpers for building the 3D board out of primitives and generated meshes.</summary>
public static class WorldKit
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static Mesh coneMesh, flagMesh;

    public static void ClearCache() => cache.Clear();

    /// <summary>A lit material with the given colour (and optional tiled texture), shared between identical requests.</summary>
    public static Material Lit(Color color, Texture texture = null, float tiling = 1f, float smoothness = .2f)
    {
        string key = "L" + color + (texture != null ? texture.name : "") + tiling + smoothness;
        if (cache.TryGetValue(key, out var existing) && existing != null) return existing;
        var template = CircusAssets.Get.litTemplate;
        var m = new Material(template) { name = "Lit " + key };
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", texture);
        m.SetTextureScale("_BaseMap", Vector2.one * tiling);
        m.SetFloat("_Smoothness", smoothness);
        cache[key] = m;
        return m;
    }

    /// <summary>A lit material that also glows (lamps, star jewels, arcs).</summary>
    public static Material Glow(Color color, float intensity = 1.6f)
    {
        string key = "G" + color + intensity;
        if (cache.TryGetValue(key, out var existing) && existing != null) return existing;
        var m = new Material(CircusAssets.Get.glowTemplate) { name = "Glow " + key };
        m.SetColor("_BaseColor", color);
        m.SetColor("_EmissionColor", color * intensity);
        cache[key] = m;
        return m;
    }

    public static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material, bool collider = false, bool shadows = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!collider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>Cylinder between two local points.</summary>
    public static GameObject Beam(Transform parent, string name, Vector3 from, Vector3 to, float thickness, Material material)
    {
        var delta = to - from;
        var go = Primitive(PrimitiveType.Cylinder, parent, name, (from + to) * .5f, new Vector3(thickness, delta.magnitude * .5f, thickness), material);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
        return go;
    }

    public static GameObject Cone(Transform parent, string name, Vector3 localPosition, float radius, float height, Material material, bool pointDown = false)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = new Vector3(radius, height, radius);
        if (pointDown) go.transform.localRotation = Quaternion.Euler(180, 0, 0);
        go.GetComponent<MeshFilter>().sharedMesh = ConeMesh();
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    /// <summary>Unit cone (radius 1, height 1, base at y=0) with flat-shaded low-poly sides.</summary>
    static Mesh ConeMesh()
    {
        if (coneMesh != null) return coneMesh;
        const int sides = 14;
        var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)), tip = Vector3.up;
            Vector3 n = Vector3.Cross(tip - p0, p1 - p0).normalized; if (n.y < 0) n = -n;
            int b = vertices.Count;
            vertices.AddRange(new[] { p0, tip, p1 }); normals.AddRange(new[] { n, n, n });
            uvs.AddRange(new[] { new Vector2(i / (float)sides, 0), new Vector2((i + .5f) / sides, 1), new Vector2((i + 1f) / sides, 0) });
            tris.AddRange(new[] { b, b + 1, b + 2 });
            b = vertices.Count;
            vertices.AddRange(new[] { Vector3.zero, p1, p0 }); normals.AddRange(new[] { Vector3.down, Vector3.down, Vector3.down });
            uvs.AddRange(new[] { new Vector2(.5f, .5f), new Vector2(p1.x * .5f + .5f, p1.z * .5f + .5f), new Vector2(p0.x * .5f + .5f, p0.z * .5f + .5f) });
            tris.AddRange(new[] { b, b + 1, b + 2 });
        }
        coneMesh = new Mesh { name = "Circus cone" };
        coneMesh.SetVertices(vertices); coneMesh.SetNormals(normals); coneMesh.SetUVs(0, uvs); coneMesh.SetTriangles(tris, 0);
        coneMesh.RecalculateBounds();
        return coneMesh;
    }

    /// <summary>Double-sided triangular pennant (width 1 along X, hangs down 1 along -Y).</summary>
    public static GameObject Pennant(Transform parent, string name, Vector3 localPosition, Quaternion rotation, float size, Material material)
    {
        if (flagMesh == null)
        {
            flagMesh = new Mesh { name = "Pennant" };
            flagMesh.vertices = new[] { new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(0, -1, 0), new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(0, -1, 0) };
            flagMesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.forward, Vector3.forward, Vector3.forward };
            flagMesh.triangles = new[] { 0, 1, 2, 3, 5, 4 };
            flagMesh.RecalculateBounds();
        }
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition; go.transform.localRotation = rotation; go.transform.localScale = Vector3.one * size;
        go.GetComponent<MeshFilter>().sharedMesh = flagMesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    public static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector3 localPosition, float worldHeight, Color? color = null, int order = 0)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color ?? Color.white;
        sr.sortingOrder = order;
        if (sprite != null) go.transform.localScale = Vector3.one * (worldHeight / Mathf.Max(.01f, sprite.bounds.size.y));
        return sr;
    }

    public static TextMeshPro WorldText(Transform parent, string name, string text, Vector3 localPosition, float fontSize, Color color, bool heading = true)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var tmp = go.GetComponent<TextMeshPro>();
        var font = heading ? CircusAssets.Get.headingFont : CircusAssets.Get.bodyFont;
        if (font != null) tmp.font = font;
        tmp.text = text; tmp.fontSize = fontSize; tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(6, 2);
        UiKit.ApplyOutline(tmp, .25f);
        return tmp;
    }

    public static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }
}

/// <summary>Keeps a sprite/text facing the camera.</summary>
public sealed class Billboard : MonoBehaviour
{
    public bool yawOnly;
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (yawOnly) { var f = cam.transform.forward; f.y = 0; if (f.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(f); }
        else transform.rotation = cam.transform.rotation;
    }
}

/// <summary>Bobs an object up and down and optionally spins it.</summary>
public sealed class Bobber : MonoBehaviour
{
    public float amplitude = .12f, speed = 1.6f, spin = 0f, phase;
    public Vector3 spinAxis = Vector3.up;
    Vector3 basePosition;
    void Start() { basePosition = transform.localPosition; if (phase == 0) phase = Random.value * 6.28f; }
    void Update()
    {
        transform.localPosition = basePosition + Vector3.up * Mathf.Sin(Time.time * speed + phase) * amplitude;
        if (spin != 0) transform.Rotate(spinAxis, spin * Time.deltaTime, Space.Self);
    }
}

/// <summary>Pulses an object's scale.</summary>
public sealed class Pulser : MonoBehaviour
{
    public float amount = .08f, speed = 3f;
    Vector3 baseScale;
    void Start() => baseScale = transform.localScale;
    void Update() => transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * speed) * amount);
}
