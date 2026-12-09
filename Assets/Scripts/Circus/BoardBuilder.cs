using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds the 3D race world from a <see cref="BoardLayout"/>: islands, bridges, tile props and the circus backdrop.</summary>
public sealed class BoardBuilder
{
    readonly BoardLayout layout;
    readonly CircusAssets A;
    Transform root;

    /// <summary>Island roots, index = tile number. The racer stands at <see cref="TopOf"/>.</summary>
    public readonly List<Transform> islands = new List<Transform>();
    /// <summary>Floating tile badges by island index (special islands only).</summary>
    public readonly Dictionary<int, Transform> badges = new Dictionary<int, Transform>();
    public Material WaterMaterial { get; private set; }

    public const float TopHeight = .12f;

    static readonly Color Wood = CircusScenery.Wood, DarkWood = new Color32(104, 66, 40, 255), Rope = CircusScenery.Rope;
    static readonly Color Dirt = new Color32(122, 84, 58, 255), Grass = new Color32(150, 214, 96, 255);

    public BoardBuilder(BoardLayout layout)
    {
        this.layout = layout;
        A = CircusAssets.Get;
    }

    public Vector3 TopOf(int tile) => islands[tile].position + Vector3.up * TopHeight;

    public Transform Build()
    {
        root = new GameObject("Race Board").transform;
        for (int i = 0; i < BoardLayout.TileCount; i++) BuildIsland(i);
        for (int i = 0; i < BoardLayout.TileCount - 1; i++) BuildBridge(i);
        for (int i = 0; i < BoardLayout.TileCount; i++)
            if (layout.targets[i] >= 0) BuildArc(i, layout.targets[i], layout.kinds[i] == TileKind.Cannon ? new Color32(120, 205, 255, 255) : new Color32(190, 120, 255, 255));
        BuildEnvironment();
        return root;
    }

    void BuildIsland(int index)
    {
        TileKind kind = layout.kinds[index];
        var island = new GameObject("Island " + index + " (" + kind + ")").transform;
        island.SetParent(root, false);
        island.position = layout.positions[index];
        islands.Add(island);
        var collider = island.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(0, -.1f, 0); collider.size = new Vector3(2.1f, .6f, 2.1f);
        island.gameObject.AddComponent<IslandTag>().index = index;

        float r = BoardLayout.IslandRadius;
        WorldKit.Primitive(PrimitiveType.Cylinder, island, "Grass top", Vector3.zero, new Vector3(r * 2f, .1f, r * 2f), WorldKit.Lit(Grass, A.grassTexture, 1.2f));
        WorldKit.Primitive(PrimitiveType.Cylinder, island, "Soil collar", new Vector3(0, -.14f, 0), new Vector3(r * 2.04f, .08f, r * 2.04f), WorldKit.Lit(Dirt));
        WorldKit.Cone(island, "Rock body", new Vector3(0, -.2f, 0), r * .98f, 1.9f + (index % 3) * .25f, WorldKit.Lit(new Color32(220, 190, 150, 255), A.sandTexture, .8f), true);

        if (kind != TileKind.Normal)
        {
            Texture padTexture = kind == TileKind.Finish ? A.checkerTexture : null;
            WorldKit.Primitive(PrimitiveType.Cylinder, island, "Tile pad", new Vector3(0, .1f, 0), new Vector3(r * 1.62f, .02f, r * 1.62f), WorldKit.Lit(TileCatalog.TopColor(kind), padTexture, 2f, .35f));
            WorldKit.Primitive(PrimitiveType.Cylinder, island, "Pad rim", new Vector3(0, .095f, 0), new Vector3(r * 1.74f, .018f, r * 1.74f), WorldKit.Lit(Color.Lerp(TileCatalog.TopColor(kind), Color.white, .55f)));
        }

        var number = WorldKit.WorldText(island, "Tile number", index == 0 ? "" : index.ToString(), new Vector3(0, .135f, -r * .78f), 2.6f, new Color32(255, 250, 235, 255));
        number.transform.localRotation = Quaternion.Euler(90, 0, 0);
        UiKit.ApplyOutline(number, .3f);

        switch (kind)
        {
            case TileKind.Star: DecorateStar(island); break;
            case TileKind.Trap: DecorateTrap(island); break;
            case TileKind.Cannon: DecorateCannon(island, index); break;
            case TileKind.Whirlpool: DecorateWhirlpool(island); break;
            case TileKind.Encore: DecorateRing(island, new Color32(150, 255, 160, 255)); break;
            case TileKind.Cage: DecorateCage(island); break;
            case TileKind.Mystery: DecorateMystery(island); break;
            case TileKind.Shield: DecorateRing(island, new Color32(140, 255, 250, 255)); break;
            case TileKind.Start: DecorateGate(island, "START", new Color32(255, 214, 92, 255)); break;
            case TileKind.Finish: DecorateGate(island, "FINISH", new Color32(236, 72, 82, 255)); break;
        }
        if (kind != TileKind.Normal && kind != TileKind.Start) AddBadge(island, kind, kind == TileKind.Cage ? 2.45f : kind == TileKind.Finish ? 3.2f : 2.05f);
        else if (kind == TileKind.Normal && index % 4 == 2) AddFlowers(island, index);
    }

    void AddBadge(Transform island, TileKind kind, float height)
    {
        var badge = new GameObject("Tile badge").transform;
        badge.SetParent(island, false);
        badge.localPosition = new Vector3(0, height, 0);
        badges[islands.IndexOf(island)] = badge;
        badge.gameObject.AddComponent<Billboard>();
        var bob = badge.gameObject.AddComponent<Bobber>(); bob.amplitude = .1f; bob.speed = 2f;
        WorldKit.Sprite(badge, "Badge circle", A.Circle(TileCatalog.BadgeColor(kind)), Vector3.zero, .78f, null, 5);
        var icon = WorldKit.Sprite(badge, "Badge icon", TileCatalog.Icon(kind), new Vector3(0, .01f, -.01f), .42f, null, 6);
        if (kind == TileKind.Whirlpool) icon.transform.localScale *= 1.25f;
    }

    void AddFlowers(Transform island, int index)
    {
        var colors = new Color[] { new Color32(255, 120, 150, 255), new Color32(255, 220, 90, 255), new Color32(170, 140, 255, 255) };
        for (int i = 0; i < 3; i++)
        {
            float a = (index * 47 + i * 120) * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Cos(a) * .78f, .13f, Mathf.Sin(a) * .78f);
            if (p.z < -.4f) p.z = -p.z; // keep the front edge (tile number) clear
            WorldKit.Primitive(PrimitiveType.Sphere, island, "Flower", p + Vector3.up * .06f, Vector3.one * .16f, WorldKit.Lit(colors[i]), false, false);
            WorldKit.Primitive(PrimitiveType.Sphere, island, "Flower centre", p + Vector3.up * .12f, Vector3.one * .07f, WorldKit.Lit(new Color32(255, 240, 190, 255)), false, false);
        }
    }

    void DecorateStar(Transform island)
    {
        for (int i = 0; i < 4; i++)
        {
            float a = (45 + i * 90) * Mathf.Deg2Rad;
            var gem = WorldKit.Primitive(PrimitiveType.Cube, island, "Star gem", new Vector3(Mathf.Cos(a) * .72f, .32f, Mathf.Sin(a) * .72f), Vector3.one * .16f, WorldKit.Glow(new Color32(255, 214, 80, 255), 1.2f), false, false);
            gem.transform.localRotation = Quaternion.Euler(45, 0, 45);
            var bob = gem.AddComponent<Bobber>(); bob.amplitude = .06f; bob.spin = 90; bob.speed = 2.5f;
        }
        RaceFx.AmbientSparkles(island, new Color32(255, 226, 110, 255));
    }

    void DecorateTrap(Transform island)
    {
        var metal = WorldKit.Lit(new Color32(190, 196, 210, 255), null, 1, .75f);
        for (int i = 0; i < 7; i++)
        {
            float a = (i * 360f / 7 + 10) * Mathf.Deg2Rad;
            WorldKit.Cone(island, "Spike", new Vector3(Mathf.Cos(a) * .62f, .11f, Mathf.Sin(a) * .62f), .11f, .42f, metal);
        }
    }

    void DecorateCannon(Transform island, int index)
    {
        Vector3 toTarget = layout.positions[layout.targets[index]] - layout.positions[index]; toTarget.y = 0; toTarget.Normalize();
        var cannon = new GameObject("Cannon").transform;
        cannon.SetParent(island, false);
        cannon.localPosition = new Vector3(0, .12f, 0) - toTarget * .45f;
        cannon.localRotation = Quaternion.LookRotation(toTarget);
        var iron = WorldKit.Lit(new Color32(46, 52, 78, 255), null, 1, .7f);
        var gold = WorldKit.Lit(new Color32(245, 190, 70, 255), null, 1, .6f);
        var barrel = new GameObject("Barrel pivot").transform; barrel.SetParent(cannon, false); barrel.localPosition = new Vector3(0, .32f, 0); barrel.localRotation = Quaternion.Euler(-35, 0, 0);
        WorldKit.Primitive(PrimitiveType.Cylinder, barrel, "Barrel", new Vector3(0, 0, .25f), new Vector3(.36f, .48f, .36f), iron).transform.localRotation = Quaternion.Euler(90, 0, 0);
        WorldKit.Primitive(PrimitiveType.Cylinder, barrel, "Muzzle ring", new Vector3(0, 0, .72f), new Vector3(.44f, .05f, .44f), gold).transform.localRotation = Quaternion.Euler(90, 0, 0);
        WorldKit.Primitive(PrimitiveType.Sphere, barrel, "Breech", new Vector3(0, 0, -.22f), Vector3.one * .38f, iron);
        foreach (float side in new[] { -.26f, .26f })
            WorldKit.Primitive(PrimitiveType.Cylinder, cannon, "Wheel", new Vector3(side, .2f, 0), new Vector3(.4f, .04f, .4f), WorldKit.Lit(new Color32(200, 60, 60, 255))).transform.localRotation = Quaternion.Euler(0, 0, 90);
    }

    void DecorateWhirlpool(Transform island)
    {
        var spinner = new GameObject("Whirlpool swirl").transform;
        spinner.SetParent(island, false); spinner.localPosition = new Vector3(0, .125f, 0);
        var bob = spinner.gameObject.AddComponent<Bobber>(); bob.amplitude = 0; bob.spin = -160;
        var sr = WorldKit.Sprite(spinner, "Swirl", A.swirlSprite, Vector3.zero, 1.55f);
        sr.transform.localRotation = Quaternion.Euler(90, 0, 0);
    }

    void DecorateRing(Transform island, Color color)
    {
        var ring = WorldKit.Sprite(island, "Glow ring", A.glowRingSprite, new Vector3(0, .13f, 0), 1.75f, color);
        ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var pulse = ring.gameObject.AddComponent<Pulser>(); pulse.amount = .07f; pulse.speed = 3.5f;
    }

    void DecorateCage(Transform island)
    {
        var bars = WorldKit.Lit(new Color32(70, 64, 80, 255), null, 1, .6f);
        var gold = WorldKit.Lit(new Color32(240, 184, 66, 255), null, 1, .6f);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            WorldKit.Primitive(PrimitiveType.Cylinder, island, "Cage bar", new Vector3(Mathf.Cos(a) * .82f, .82f, Mathf.Sin(a) * .82f), new Vector3(.06f, .7f, .06f), bars);
        }
        WorldKit.Primitive(PrimitiveType.Cylinder, island, "Cage roof", new Vector3(0, 1.55f, 0), new Vector3(1.82f, .05f, 1.82f), gold);
        WorldKit.Cone(island, "Cage dome", new Vector3(0, 1.58f, 0), .92f, .45f, WorldKit.Lit(new Color32(214, 66, 72, 255)));
    }

    void DecorateMystery(Transform island)
    {
        var box = new GameObject("Mystery gift").transform;
        box.SetParent(island, false); box.localPosition = new Vector3(.58f, .45f, .42f);
        var bob = box.gameObject.AddComponent<Bobber>(); bob.amplitude = .1f; bob.spin = 70; bob.speed = 2.2f;
        WorldKit.Primitive(PrimitiveType.Cube, box, "Gift box", Vector3.zero, Vector3.one * .42f, WorldKit.Lit(new Color32(170, 90, 230, 255)));
        var ribbon = WorldKit.Lit(new Color32(255, 220, 80, 255));
        WorldKit.Primitive(PrimitiveType.Cube, box, "Ribbon A", Vector3.zero, new Vector3(.44f, .44f, .1f), ribbon);
        WorldKit.Primitive(PrimitiveType.Cube, box, "Ribbon B", Vector3.zero, new Vector3(.1f, .44f, .44f), ribbon);
        WorldKit.Primitive(PrimitiveType.Sphere, box, "Bow", new Vector3(0, .25f, 0), new Vector3(.22f, .12f, .22f), ribbon);
    }

    void DecorateGate(Transform island, string title, Color color)
    {
        var gate = new GameObject(title + " gate").transform; // banners face the camera side (-Z) for readability
        gate.SetParent(island, false);
        var stripes = WorldKit.Lit(Color.white, A.stripeTexture, 1f);
        foreach (float side in new[] { -1.02f, 1.02f })
        {
            WorldKit.Primitive(PrimitiveType.Cylinder, gate, "Gate post", new Vector3(side, 1.1f, .2f), new Vector3(.16f, 1.1f, .16f), stripes);
            WorldKit.Primitive(PrimitiveType.Sphere, gate, "Gate lamp", new Vector3(side, 2.28f, .2f), Vector3.one * .26f, WorldKit.Glow(new Color32(255, 230, 140, 255), 2f));
        }
        WorldKit.Primitive(PrimitiveType.Cube, gate, "Gate banner", new Vector3(0, 2.0f, .2f), new Vector3(2.0f, .5f, .08f), WorldKit.Lit(color));
        var text = WorldKit.WorldText(gate, "Gate title", title, new Vector3(0, 2.0f, .14f), 4.2f, Color.white);
        text.transform.localRotation = Quaternion.identity;
        var pennants = new[] { new Color32(255, 90, 90, 255), new Color32(255, 220, 80, 255), new Color32(90, 180, 255, 255), new Color32(120, 220, 120, 255) };
        for (int i = 0; i < 6; i++)
            WorldKit.Pennant(gate, "Pennant", new Vector3(-.85f + i * .34f, 1.72f, .2f), Quaternion.identity, .26f, WorldKit.Lit(pennants[i % pennants.Length]));
    }

    void BuildBridge(int index)
    {
        Vector3 a = layout.positions[index], b = layout.positions[index + 1];
        Vector3 delta = b - a; Vector3 flat = new Vector3(delta.x, 0, delta.z);
        float length = flat.magnitude - BoardLayout.IslandRadius * 1.7f;
        if (length <= .05f) return;
        var bridge = new GameObject("Bridge " + index + "-" + (index + 1)).transform;
        bridge.SetParent(root, false);
        bridge.position = (a + b) * .5f + Vector3.up * .06f;
        bridge.rotation = Quaternion.LookRotation(delta.normalized);
        var wood = WorldKit.Lit(Wood); var dark = WorldKit.Lit(DarkWood); var rope = WorldKit.Lit(Rope);
        int slats = Mathf.Max(2, Mathf.RoundToInt(length / .2f));
        for (int i = 0; i < slats; i++)
        {
            float z = -length * .5f + (i + .5f) * length / slats;
            WorldKit.Primitive(PrimitiveType.Cube, bridge, "Slat", new Vector3(0, 0, z), new Vector3(.62f, .06f, length / slats * .78f), i % 2 == 0 ? wood : dark, false, true);
        }
        foreach (float side in new[] { -.33f, .33f })
            WorldKit.Primitive(PrimitiveType.Cube, bridge, "Rope rail", new Vector3(side, .16f, 0), new Vector3(.035f, .035f, length + .3f), rope, false, false);
    }

    void BuildArc(int from, int to, Color color)
    {
        Vector3 a = layout.positions[from] + Vector3.up * .4f, b = layout.positions[to] + Vector3.up * .4f;
        float height = Mathf.Max(3f, Vector3.Distance(a, b) * .32f);
        var arc = new GameObject("Arc " + from + "→" + to).transform; arc.SetParent(root, false);
        var material = WorldKit.Glow(color, 1.4f);
        int dots = Mathf.CeilToInt(Vector3.Distance(a, b) / .55f);
        for (int i = 1; i < dots; i++)
        {
            float t = i / (float)dots;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.up * (4f * height * t * (1 - t));
            var dot = WorldKit.Primitive(PrimitiveType.Sphere, arc, "Arc dot", p, Vector3.one * (i % 3 == 0 ? .2f : .12f), material, false, false);
            var bob = dot.AddComponent<Bobber>(); bob.amplitude = .05f; bob.speed = 3f; bob.phase = i * .5f;
        }
    }

    void BuildEnvironment()
    {
        var env = new GameObject("Circus Environment").transform;
        env.SetParent(root, false);

        WaterMaterial = new Material(A.waterMaterial) { name = "Lagoon water (runtime)" };
        var water = WorldKit.Primitive(PrimitiveType.Plane, env, "Lagoon", new Vector3(0, -1.6f, 0), new Vector3(40, 1, 40), WaterMaterial, false, false);
        water.GetComponent<Renderer>().receiveShadows = true;

        // Big top tent and side tents behind the track
        CircusScenery.BuildTent(env, new Vector3(0, -1.6f, 20f), 7.5f, 6f, 6.5f);
        CircusScenery.BuildTent(env, new Vector3(-21f, -1.6f, 17f), 4.2f, 3.6f, 4.2f);
        CircusScenery.BuildTent(env, new Vector3(21f, -1.6f, 16.5f), 4.2f, 3.6f, 4.2f);
        CircusScenery.BuildFerrisWheel(env, new Vector3(31f, -1.6f, 6f));
        CircusScenery.BuildFerrisWheel(env, new Vector3(-31f, -1.6f, 7f));

        if (A.decorIsland != null)
        {
            var spots = new[] { new Vector4(-34, -1.4f, -10, 9), new Vector4(36, -1.4f, -14, 10), new Vector4(-12, -1.4f, 34, 12), new Vector4(18, -1.4f, 36, 11), new Vector4(-40, -1.4f, 22, 10), new Vector4(42, -1.4f, 24, 9) };
            foreach (var s in spots)
            {
                var deco = Object.Instantiate(A.decorIsland, env);
                deco.name = "Palm island";
                CircusScenery.FitToWidth(deco, s.w);
                deco.transform.position = new Vector3(s.x, s.y, s.z);
                deco.transform.rotation = Quaternion.Euler(0, s.x * 7f, 0);
                var bounds = CircusScenery.RendererBounds(deco);
                deco.transform.position += Vector3.up * (s.y - bounds.min.y - bounds.size.y * .25f);
            }
        }

        var balloonColors = new[] { new Color32(255, 96, 96, 255), new Color32(90, 190, 255, 255), new Color32(255, 210, 80, 255), new Color32(170, 120, 255, 255) };
        var balloonSpots = new[] { new Vector3(-16, 11, 26), new Vector3(14, 13, 30), new Vector3(-36, 9, 4), new Vector3(38, 12, 12) };
        for (int i = 0; i < balloonSpots.Length; i++) CircusScenery.BuildBalloon(env, balloonSpots[i], balloonColors[i]);

        if (A.cloudSprite != null)
        {
            var cloudSpots = new[] { new Vector3(-30, 22, 55), new Vector3(10, 26, 62), new Vector3(42, 20, 50), new Vector3(-55, 18, 40), new Vector3(60, 24, 35) };
            foreach (var p in cloudSpots)
            {
                var cloud = WorldKit.Sprite(env, "Cloud", A.cloudSprite, p, 9f + Mathf.Abs(p.x) * .05f, new Color(1, 1, 1, .95f), -10);
                cloud.gameObject.AddComponent<Billboard>().yawOnly = true;
                var drift = cloud.gameObject.AddComponent<Bobber>(); drift.amplitude = .6f; drift.speed = .25f;
            }
        }
    }
}

/// <summary>Marks an island so mouse hover can show its tile info.</summary>
public sealed class IslandTag : MonoBehaviour { public int index; }

/// <summary>Keeps Ferris wheel gondolas hanging upright while the wheel turns.</summary>
public sealed class KeepUpright : MonoBehaviour { void LateUpdate() => transform.rotation = Quaternion.identity; }
