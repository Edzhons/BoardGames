using UnityEngine;

/// <summary>Circus set pieces shared by both boards: big-top tents, Ferris wheels and hot air balloons.</summary>
public static class CircusScenery
{
    public static readonly Color Wood = new Color32(158, 104, 62, 255), Rope = new Color32(233, 210, 160, 255);

    public static void BuildTent(Transform parent, Vector3 basePosition, float radius, float wallHeight, float roofHeight)
    {
        var tent = new GameObject("Circus tent").transform; tent.SetParent(parent, false); tent.localPosition = basePosition;
        var stripes = WorldKit.Lit(Color.white, CircusAssets.Get.stripeTexture, 1f);
        stripes = new Material(stripes); stripes.SetTextureScale("_BaseMap", new Vector2(Mathf.Round(radius * 1.2f), 1));
        WorldKit.Primitive(PrimitiveType.Cylinder, tent, "Tent wall", new Vector3(0, wallHeight * .5f, 0), new Vector3(radius * 2, wallHeight * .5f, radius * 2), stripes);
        WorldKit.Cone(tent, "Tent roof", new Vector3(0, wallHeight, 0), radius * 1.1f, roofHeight, stripes);
        WorldKit.Primitive(PrimitiveType.Cylinder, tent, "Tent trim", new Vector3(0, wallHeight, 0), new Vector3(radius * 2.22f, .12f, radius * 2.22f), WorldKit.Lit(new Color32(255, 205, 70, 255)));
        WorldKit.Primitive(PrimitiveType.Cylinder, tent, "Flag pole", new Vector3(0, wallHeight + roofHeight + .6f, 0), new Vector3(.08f, .8f, .08f), WorldKit.Lit(new Color32(250, 240, 220, 255)));
        var flag = WorldKit.Pennant(tent, "Top flag", new Vector3(.45f, wallHeight + roofHeight + 1.3f, 0), Quaternion.Euler(0, 0, 90), .8f, WorldKit.Lit(new Color32(255, 214, 70, 255)));
        flag.AddComponent<Bobber>().amplitude = .05f;
        var door = WorldKit.Primitive(PrimitiveType.Cube, tent, "Tent entrance", new Vector3(0, wallHeight * .32f, -radius * .98f), new Vector3(radius * .5f, wallHeight * .64f, .2f), WorldKit.Lit(new Color32(52, 26, 40, 255)));
        door.transform.localRotation = Quaternion.identity;
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            WorldKit.Primitive(PrimitiveType.Sphere, tent, "Tent bulb", new Vector3(Mathf.Cos(a) * radius * 1.11f, wallHeight - .1f, Mathf.Sin(a) * radius * 1.11f), Vector3.one * .3f, WorldKit.Glow(i % 2 == 0 ? new Color32(255, 220, 120, 255) : new Color32(255, 120, 140, 255), 2.2f), false, false);
        }
    }

    public static void BuildFerrisWheel(Transform parent, Vector3 basePosition)
    {
        var wheelRoot = new GameObject("Ferris wheel").transform; wheelRoot.SetParent(parent, false); wheelRoot.localPosition = basePosition;
        wheelRoot.localRotation = Quaternion.Euler(0, basePosition.x > 0 ? -55 : 55, 0);
        const float radius = 5.5f, hub = 7.4f;
        var frame = WorldKit.Lit(new Color32(250, 244, 230, 255), null, 1, .5f);
        WorldKit.Beam(wheelRoot, "Leg", new Vector3(-3, 0, .6f), new Vector3(0, hub, .6f), .3f, frame);
        WorldKit.Beam(wheelRoot, "Leg", new Vector3(3, 0, .6f), new Vector3(0, hub, .6f), .3f, frame);
        WorldKit.Beam(wheelRoot, "Leg", new Vector3(-3, 0, -.6f), new Vector3(0, hub, -.6f), .3f, frame);
        WorldKit.Beam(wheelRoot, "Leg", new Vector3(3, 0, -.6f), new Vector3(0, hub, -.6f), .3f, frame);
        var wheel = new GameObject("Wheel").transform; wheel.SetParent(wheelRoot, false); wheel.localPosition = new Vector3(0, hub, 0);
        var spinner = wheel.gameObject.AddComponent<Bobber>(); spinner.amplitude = 0; spinner.spin = 12; spinner.spinAxis = Vector3.forward;
        var gondolaColors = new[] { new Color32(255, 96, 96, 255), new Color32(90, 190, 255, 255), new Color32(255, 210, 80, 255), new Color32(120, 220, 120, 255) };
        const int segments = 16;
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * Mathf.PI * 2 / segments, a1 = (i + 1) * Mathf.PI * 2 / segments;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * radius, p1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius;
            WorldKit.Beam(wheel, "Rim", p0, p1, .16f, WorldKit.Lit(new Color32(236, 80, 96, 255)));
            if (i % 2 == 0)
            {
                WorldKit.Beam(wheel, "Spoke", Vector3.zero, p0, .08f, frame);
                WorldKit.Primitive(PrimitiveType.Sphere, wheel, "Wheel bulb", p0, Vector3.one * .28f, WorldKit.Glow(new Color32(255, 226, 140, 255), 2.4f), false, false);
                var gondola = WorldKit.Primitive(PrimitiveType.Cube, wheel, "Gondola", p0 + Vector3.down * .45f, new Vector3(.7f, .55f, .6f), WorldKit.Lit(gondolaColors[(i / 2) % gondolaColors.Length]));
                gondola.AddComponent<KeepUpright>();
            }
        }
    }

    public static void BuildBalloon(Transform parent, Vector3 position, Color color)
    {
        var balloon = new GameObject("Hot air balloon").transform; balloon.SetParent(parent, false); balloon.localPosition = position;
        var bob = balloon.gameObject.AddComponent<Bobber>(); bob.amplitude = .8f; bob.speed = .4f;
        var envelope = WorldKit.Lit(color, CircusAssets.Get.stripeTexture, 1f);
        envelope = new Material(envelope); envelope.SetColor("_BaseColor", Color.Lerp(color, Color.white, .25f));
        WorldKit.Primitive(PrimitiveType.Sphere, balloon, "Envelope", Vector3.zero, new Vector3(3.2f, 3.6f, 3.2f), envelope);
        WorldKit.Cone(balloon, "Envelope neck", new Vector3(0, -1.2f, 0), 1.1f, 1.1f, WorldKit.Lit(color), true);
        WorldKit.Primitive(PrimitiveType.Cube, balloon, "Basket", new Vector3(0, -2.8f, 0), new Vector3(.8f, .6f, .8f), WorldKit.Lit(Wood));
        foreach (var x in new[] { -.3f, .3f })
            WorldKit.Beam(balloon, "Basket rope", new Vector3(x, -2.5f, 0), new Vector3(x * 2f, -1.6f, 0), .03f, WorldKit.Lit(Rope));
    }

    public static void FitToWidth(GameObject go, float width)
    {
        var bounds = RendererBounds(go);
        float current = Mathf.Max(bounds.size.x, bounds.size.z);
        if (current > .001f) go.transform.localScale *= width / current;
    }

    public static Bounds RendererBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
