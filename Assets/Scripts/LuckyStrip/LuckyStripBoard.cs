using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the 3D Lucky Strip: a neon-lit loop of 32 casino fields around a green felt table with a spinning
/// roulette wheel, chip stacks and playing cards, set in a night-time city of glowing casino towers.
/// </summary>
public sealed class LuckyStripBoard
{
    public const float FieldTop = .16f;

    readonly CircusAssets A;
    Transform root;

    /// <summary>Floating badges above the special fields, by field index.</summary>
    public readonly Dictionary<int, Transform> badges = new Dictionary<int, Transform>();
    /// <summary>Glowing rings on the fields a HIGH or LOW bet could reach.</summary>
    readonly List<Transform> rangeMarkers = new List<Transform>();
    Transform hoverMarker;

    static readonly Color Gold = new Color32(245, 196, 72, 255), Felt = new Color32(26, 112, 70, 255), DarkWood = new Color32(70, 34, 30, 255);
    static readonly Color[] Neon = { new Color32(255, 70, 170, 255), new Color32(70, 220, 255, 255), new Color32(255, 214, 70, 255), new Color32(140, 255, 120, 255) };

    public LuckyStripBoard() { A = CircusAssets.Get; }

    public static Vector3 Top(int index) => LuckyStripLayout.World(index) + Vector3.up * FieldTop;

    public Transform Build()
    {
        root = new GameObject("Lucky Strip Board").transform;
        BuildTable();
        for (int i = 0; i < LuckyStripLayout.FieldCount; i++) BuildField(i);
        BuildCentre();
        BuildCity();

        for (int i = 0; i < 6; i++)
        {
            var marker = WorldKit.Sprite(root, "Range marker " + (i + 1), A.glowRingSprite, Vector3.zero, LuckyStripLayout.Cell * .95f, new Color32(255, 230, 120, 230), 3);
            marker.transform.rotation = Quaternion.Euler(90, 0, 0);
            marker.gameObject.AddComponent<Pulser>().Let(p => { p.amount = .1f; p.speed = 6f; });
            marker.gameObject.SetActive(false);
            rangeMarkers.Add(marker.transform);
        }
        var hover = WorldKit.Sprite(root, "Hover marker", A.glowRingSprite, Vector3.zero, LuckyStripLayout.Cell * 1.05f, new Color32(255, 255, 255, 200), 3);
        hover.transform.rotation = Quaternion.Euler(90, 0, 0);
        hoverMarker = hover.transform;
        hoverMarker.gameObject.SetActive(false);
        return root;
    }

    /// <summary>Lights up the fields a bet could land on (the cursor is over HIGH or LOW).</summary>
    public void ShowRange(IList<int> fields)
    {
        for (int i = 0; i < rangeMarkers.Count; i++)
        {
            bool on = fields != null && i < fields.Count;
            rangeMarkers[i].gameObject.SetActive(on);
            if (on) rangeMarkers[i].position = Top(fields[i]) + Vector3.up * .03f;
        }
    }

    public void ShowHover(int field)
    {
        hoverMarker.gameObject.SetActive(field >= 0);
        if (field >= 0) hoverMarker.position = Top(field) + Vector3.up * .025f;
    }

    // ── Table and frame ──────────────────────────────────────────────────────
    void BuildTable()
    {
        float size = LuckyStripLayout.BoardSize;
        var table = new GameObject("Casino table").transform; table.SetParent(root, false);
        WorldKit.Primitive(PrimitiveType.Cube, table, "Table body", new Vector3(0, -.45f, 0), new Vector3(size + 1.6f, .7f, size + 1.6f), WorldKit.Lit(DarkWood, null, 1, .15f));
        WorldKit.Primitive(PrimitiveType.Cube, table, "Table top", new Vector3(0, -.06f, 0), new Vector3(size + .2f, .1f, size + .2f), WorldKit.Lit(new Color32(30, 24, 40, 255), null, 1, .15f));
        var trim = WorldKit.Lit(Gold, null, 1, .4f);
        foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            bool alongX = side.z != 0;
            var pos = side * (size * .5f + .55f) + Vector3.up * -.02f;
            WorldKit.Primitive(PrimitiveType.Cube, table, "Rail", pos, alongX ? new Vector3(size + 1.7f, .32f, .5f) : new Vector3(.5f, .32f, size + 1.7f), WorldKit.Lit(new Color32(120, 26, 46, 255), null, 1, .2f));
            WorldKit.Primitive(PrimitiveType.Cube, table, "Rail trim", pos + Vector3.up * .17f, alongX ? new Vector3(size + 1.75f, .04f, .56f) : new Vector3(.56f, .04f, size + 1.75f), trim);
        }

        // Chasing marquee bulbs all around the rail
        int bulbs = 64;
        float half = size * .5f + .55f;
        for (int i = 0; i < bulbs; i++)
        {
            float t = i / (float)bulbs * 4f;
            int side = Mathf.FloorToInt(t); float f = t - side;
            Vector3 p;
            switch (side)
            {
                case 0: p = new Vector3(-half + f * 2 * half, 0, -half); break;
                case 1: p = new Vector3(half, 0, -half + f * 2 * half); break;
                case 2: p = new Vector3(half - f * 2 * half, 0, half); break;
                default: p = new Vector3(-half, 0, half - f * 2 * half); break;
            }
            var bulb = WorldKit.Primitive(PrimitiveType.Sphere, table, "Marquee bulb", p + Vector3.up * .26f, Vector3.one * .18f, WorldKit.Glow(i % 2 == 0 ? Gold : new Color32(255, 90, 160, 255), 2.6f), false, false);
            bulb.AddComponent<Blinker>().Let(b => { b.phase = i * .25f; b.speed = 4f; });
        }
    }

    // ── Fields ───────────────────────────────────────────────────────────────
    void BuildField(int i)
    {
        var kind = LuckyStripLayout.FieldAt(i);
        var field = new GameObject("Field " + i + " (" + kind + ")").transform;
        field.SetParent(root, false);
        field.position = LuckyStripLayout.World(i);
        float s = LuckyStripLayout.Cell * .92f;
        Color color = LuckyStripLayout.TileColor(kind);
        WorldKit.Primitive(PrimitiveType.Cube, field, "Tile", new Vector3(0, FieldTop * .5f, 0), new Vector3(s, FieldTop, s), WorldKit.Lit(color, null, 1, .45f));
        WorldKit.Primitive(PrimitiveType.Cube, field, "Tile edge", new Vector3(0, FieldTop * .5f - .02f, 0), new Vector3(s + .08f, FieldTop - .02f, s + .08f), WorldKit.Lit(Gold, null, 1, .7f));
        var collider = field.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(0, FieldTop * .5f, 0); collider.size = new Vector3(LuckyStripLayout.Cell, FieldTop + .1f, LuckyStripLayout.Cell);
        field.gameObject.AddComponent<StripFieldTag>().index = i;

        Vector3 forward = (LuckyStripLayout.World(i + 1) - LuckyStripLayout.World(i)).normalized;
        switch (kind)
        {
            case StripField.Start:
                FlatText(field, "START", new Color32(255, 250, 230, 255), 2.6f, Quaternion.LookRotation(Vector3.forward));
                break;
            case StripField.Lucky7:
                FlatText(field, "7", new Color32(255, 250, 230, 255), 6f, Quaternion.LookRotation(Vector3.forward));
                break;
            case StripField.Slot: DecorateSlotMachine(field, forward); break;
            case StripField.Police: DecoratePolice(field); break;
            case StripField.Jackpot: DecorateCoins(field, 3); break;
            case StripField.Cash: DecorateCoins(field, 1); break;
            default:
                if (LuckyStripLayout.Icon(kind) != null) FlatIcon(field, LuckyStripLayout.Icon(kind), .8f);
                else FlatIcon(field, A.iconWhiteStar != null ? A.iconWhiteStar : A.iconStar, .38f, new Color(1, 1, 1, .18f));
                break;
        }
        if (LuckyStripLayout.IsSpecial(kind) && kind != StripField.Start) AddBadge(field, i, kind);
    }

    void FlatIcon(Transform field, Sprite sprite, float size, Color? color = null)
    {
        if (sprite == null) return;
        var icon = WorldKit.Sprite(field, "Field icon", sprite, new Vector3(0, FieldTop + .006f, 0), size, color ?? Color.white, 2);
        icon.transform.rotation = Quaternion.Euler(90, 0, 0);
    }

    void FlatText(Transform field, string text, Color color, float fontSize, Quaternion facing)
    {
        var label = WorldKit.WorldText(field, "Field text", text, new Vector3(0, FieldTop + .01f, 0), fontSize, color);
        label.transform.rotation = facing * Quaternion.Euler(90, 0, 0);
        label.rectTransform.sizeDelta = new Vector2(LuckyStripLayout.Cell * .9f, LuckyStripLayout.Cell * .8f);
        label.enableAutoSizing = true; label.fontSizeMin = 1f; label.fontSizeMax = fontSize;
        UiKit.ApplyOutline(label, .3f);
    }

    void AddBadge(Transform field, int index, StripField kind)
    {
        var badge = new GameObject("Field badge").transform;
        badge.SetParent(field, false);
        badge.localPosition = new Vector3(0, kind == StripField.Slot ? 2.05f : 1.5f, 0);
        badges[index] = badge;
        badge.gameObject.AddComponent<Billboard>();
        var bob = badge.gameObject.AddComponent<Bobber>(); bob.amplitude = .08f; bob.speed = 2f + index % 3 * .3f;
        WorldKit.Sprite(badge, "Badge circle", A.Circle(LuckyStripLayout.BadgeColor(kind)), Vector3.zero, .62f, null, 5);
        WorldKit.Sprite(badge, "Badge icon", LuckyStripLayout.Icon(kind), new Vector3(0, .01f, -.01f), .34f, null, 6);
    }

    void DecorateSlotMachine(Transform field, Vector3 forward)
    {
        var machine = new GameObject("Slot machine").transform;
        machine.SetParent(field, false);
        var grid = LuckyStripLayout.Grid(field.GetComponent<StripFieldTag>().index);
        Vector3 outward = new Vector3(Mathf.Abs(grid.x) == 4 ? Mathf.Sign(grid.x) : 0, 0, Mathf.Abs(grid.y) == 4 ? Mathf.Sign(grid.y) : 0);
        machine.localPosition = new Vector3(0, FieldTop, 0) + outward.normalized * .42f;
        machine.rotation = Quaternion.LookRotation(-outward.normalized);
        var body = WorldKit.Lit(new Color32(180, 40, 70, 255), null, 1, .6f);
        WorldKit.Primitive(PrimitiveType.Cube, machine, "Cabinet", new Vector3(0, .45f, 0), new Vector3(.7f, .9f, .4f), body);
        WorldKit.Primitive(PrimitiveType.Cube, machine, "Cabinet top", new Vector3(0, .95f, 0), new Vector3(.74f, .12f, .44f), WorldKit.Lit(Gold, null, 1, .7f));
        WorldKit.Primitive(PrimitiveType.Cube, machine, "Screen", new Vector3(0, .58f, .205f), new Vector3(.54f, .26f, .02f), WorldKit.Glow(new Color32(255, 240, 200, 255), 1.4f), false, false);
        for (int r = 0; r < 3; r++)
            WorldKit.Primitive(PrimitiveType.Cube, machine, "Reel", new Vector3(-.17f + r * .17f, .58f, .22f), new Vector3(.13f, .2f, .02f), WorldKit.Lit(r == 1 ? new Color32(230, 40, 50, 255) : new Color32(255, 200, 40, 255)), false, false);
        var lever = new GameObject("Lever").transform; lever.SetParent(machine, false); lever.localPosition = new Vector3(.42f, .55f, 0);
        WorldKit.Primitive(PrimitiveType.Cylinder, lever, "Lever arm", new Vector3(0, .18f, 0), new Vector3(.05f, .2f, .05f), WorldKit.Lit(new Color32(200, 200, 210, 255), null, 1, .8f));
        WorldKit.Primitive(PrimitiveType.Sphere, lever, "Lever knob", new Vector3(0, .4f, 0), Vector3.one * .14f, WorldKit.Glow(new Color32(255, 60, 60, 255), 1.6f), false, false);
        var top = WorldKit.Primitive(PrimitiveType.Sphere, machine, "Top light", new Vector3(0, 1.1f, 0), Vector3.one * .18f, WorldKit.Glow(new Color32(255, 220, 90, 255), 2.4f), false, false);
        top.AddComponent<Blinker>().Let(b => b.speed = 5f);
    }

    void DecoratePolice(Transform field)
    {
        var post = new GameObject("Police lights").transform; post.SetParent(field, false); post.localPosition = new Vector3(.45f, FieldTop, .45f);
        WorldKit.Primitive(PrimitiveType.Cylinder, post, "Light pole", new Vector3(0, .35f, 0), new Vector3(.06f, .35f, .06f), WorldKit.Lit(new Color32(60, 60, 70, 255), null, 1, .6f));
        WorldKit.Primitive(PrimitiveType.Cube, post, "Light bar", new Vector3(0, .74f, 0), new Vector3(.5f, .1f, .14f), WorldKit.Lit(new Color32(30, 30, 40, 255)));
        var red = WorldKit.Primitive(PrimitiveType.Cube, post, "Siren red", new Vector3(-.13f, .8f, 0), new Vector3(.2f, .1f, .14f), WorldKit.Glow(new Color32(255, 50, 60, 255), 3f), false, false);
        var blue = WorldKit.Primitive(PrimitiveType.Cube, post, "Siren blue", new Vector3(.13f, .8f, 0), new Vector3(.2f, .1f, .14f), WorldKit.Glow(new Color32(60, 110, 255, 255), 3f), false, false);
        red.AddComponent<Blinker>().Let(b => { b.speed = 7f; b.phase = 0; });
        blue.AddComponent<Blinker>().Let(b => { b.speed = 7f; b.phase = Mathf.PI; });
        // Barrier tape posts
        foreach (var p in new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f) })
            WorldKit.Primitive(PrimitiveType.Cylinder, field, "Barrier post", p + new Vector3(0, FieldTop + .18f, 0), new Vector3(.06f, .18f, .06f), WorldKit.Lit(new Color32(250, 210, 60, 255)));
        WorldKit.Primitive(PrimitiveType.Cube, field, "Barrier tape", new Vector3(0, FieldTop + .32f, -.5f), new Vector3(1f, .06f, .02f), WorldKit.Lit(new Color32(250, 210, 60, 255)), false, false);
    }

    void DecorateCoins(Transform field, int stacks)
    {
        var gold = WorldKit.Lit(Gold, null, 1, .85f);
        for (int s = 0; s < stacks; s++)
        {
            Vector3 basePos = new Vector3(-.42f + s * .22f, FieldTop, .42f - (s % 2) * .12f);
            int height = 3 + s * 2;
            for (int c = 0; c < height; c++)
                WorldKit.Primitive(PrimitiveType.Cylinder, field, "Coin", basePos + new Vector3(0, .025f + c * .05f, 0), new Vector3(.22f, .022f, .22f), gold, false, c == 0);
        }
        FlatIcon(field, A.iconCoin, .6f);
    }

    // ── Centre: felt, roulette, chips, cards, neon sign ───────────────────────
    void BuildCentre()
    {
        var centre = new GameObject("Casino centre").transform; centre.SetParent(root, false);
        float inner = LuckyStripLayout.Cell * 7f;
        WorldKit.Primitive(PrimitiveType.Cube, centre, "Felt", new Vector3(0, .04f, 0), new Vector3(inner, .08f, inner), WorldKit.Lit(Felt, null, 1, .1f));
        WorldKit.Primitive(PrimitiveType.Cube, centre, "Felt line", new Vector3(0, .02f, 0), new Vector3(inner + .2f, .05f, inner + .2f), WorldKit.Lit(Gold, null, 1, .7f));

        // Roulette wheel
        var wheel = new GameObject("Roulette wheel").transform; wheel.SetParent(centre, false); wheel.localPosition = new Vector3(0, .08f, .6f);
        WorldKit.Primitive(PrimitiveType.Cylinder, wheel, "Wheel bowl", new Vector3(0, .12f, 0), new Vector3(4.6f, .12f, 4.6f), WorldKit.Lit(DarkWood, null, 1, .2f));
        // the rim is a gold disc just below the top of the bowl, so only its outer edge shows
        WorldKit.Primitive(PrimitiveType.Cylinder, wheel, "Wheel rim", new Vector3(0, .17f, 0), new Vector3(4.8f, .05f, 4.8f), WorldKit.Lit(Gold, null, 1, .4f));
        var spinning = new GameObject("Wheel spinner").transform; spinning.SetParent(wheel, false); spinning.localPosition = new Vector3(0, .25f, 0);
        spinning.gameObject.AddComponent<Spinner>().speed = 28f;
        int pockets = 18;
        for (int p = 0; p < pockets; p++)
        {
            float a0 = p * Mathf.PI * 2 / pockets, a1 = (p + 1) * Mathf.PI * 2 / pockets;
            Color c = p == 0 ? new Color32(30, 150, 70, 255) : p % 2 == 0 ? new Color32(200, 30, 40, 255) : new Color32(25, 22, 28, 255);
            Wedge(spinning, "Pocket " + p, a0, a1, .9f, 2.1f, .02f, c);
        }
        WorldKit.Primitive(PrimitiveType.Cylinder, spinning, "Wheel hub", new Vector3(0, .05f, 0), new Vector3(1.7f, .06f, 1.7f), WorldKit.Lit(new Color32(120, 60, 40, 255), null, 1, .7f));
        WorldKit.Primitive(PrimitiveType.Cylinder, spinning, "Hub top", new Vector3(0, .2f, 0), new Vector3(.4f, .14f, .4f), WorldKit.Lit(Gold, null, 1, .85f));
        for (int s = 0; s < 4; s++)
        {
            var spoke = WorldKit.Primitive(PrimitiveType.Cube, spinning, "Hub spoke", new Vector3(0, .32f, 0), new Vector3(1.4f, .06f, .08f), WorldKit.Lit(Gold, null, 1, .85f));
            spoke.transform.localRotation = Quaternion.Euler(0, s * 45f, 0);
        }
        var ball = new GameObject("Ball orbit").transform; ball.SetParent(wheel, false); ball.localPosition = new Vector3(0, .32f, 0);
        ball.gameObject.AddComponent<Spinner>().speed = -110f;
        WorldKit.Primitive(PrimitiveType.Sphere, ball, "Roulette ball", new Vector3(2.0f, 0, 0), Vector3.one * .18f, WorldKit.Lit(Color.white, null, 1, .9f));

        // Chip stacks, cards and dice on the felt
        var chipColors = new[] { new Color32(220, 40, 50, 255), new Color32(40, 90, 220, 255), new Color32(30, 30, 36, 255), new Color32(240, 240, 240, 255), new Color32(40, 170, 80, 255) };
        var stacks = new[] { new Vector3(-4.1f, 0, -3.2f), new Vector3(-3.4f, 0, -3.6f), new Vector3(3.8f, 0, -3.4f), new Vector3(4.2f, 0, -2.6f), new Vector3(-4.2f, 0, 3.6f), new Vector3(4.1f, 0, 3.9f), new Vector3(3.3f, 0, 4.2f) };
        for (int s = 0; s < stacks.Length; s++)
        {
            int height = 4 + (s * 3) % 7;
            var mat = WorldKit.Lit(chipColors[s % chipColors.Length], null, 1, .5f);
            var edge = WorldKit.Lit(Color.white, null, 1, .5f);
            for (int c = 0; c < height; c++)
                WorldKit.Primitive(PrimitiveType.Cylinder, centre, "Chip", stacks[s] + new Vector3(0, .1f + c * .075f, 0), new Vector3(.62f, .034f, .62f), c % 2 == 0 ? mat : edge, false, c == 0);
        }
        Card(centre, new Vector3(-2.2f, .09f, -3.9f), -14f, "A", new Color32(200, 30, 40, 255));
        Card(centre, new Vector3(-1.3f, .095f, -4.0f), 6f, "K", new Color32(25, 22, 28, 255));
        Card(centre, new Vector3(2.0f, .09f, -4.0f), 18f, "7", new Color32(200, 30, 40, 255));

        // Big neon sign on posts behind the table, so it never hides a field
        var sign = new GameObject("Neon sign").transform; sign.SetParent(root, false);
        sign.localPosition = new Vector3(0, -.75f, LuckyStripLayout.BoardSize * .5f + 2.6f);
        WorldKit.Primitive(PrimitiveType.Cube, sign, "Sign board", new Vector3(0, 3.6f, 0), new Vector3(10.4f, 2.3f, .25f), WorldKit.Lit(new Color32(30, 18, 46, 255), null, 1, .15f));
        WorldKit.Primitive(PrimitiveType.Cube, sign, "Sign frame", new Vector3(0, 3.6f, .04f), new Vector3(10.65f, 2.55f, .18f), WorldKit.Glow(new Color32(255, 70, 170, 255), 2.2f), false, false);
        foreach (float x in new[] { -4.2f, 4.2f })
            WorldKit.Primitive(PrimitiveType.Cylinder, sign, "Sign post", new Vector3(x, 1.25f, .1f), new Vector3(.22f, 1.25f, .22f), WorldKit.Lit(Gold, null, 1, .4f));
        var title = WorldKit.WorldText(sign, "Sign title", "LUCKY STRIP", new Vector3(0, 3.62f, -.16f), 13f, new Color32(255, 236, 120, 255));
        title.rectTransform.sizeDelta = new Vector2(9.8f, 2f);
        title.enableAutoSizing = true; title.fontSizeMin = 5f; title.fontSizeMax = 13f;
        UiKit.ApplyOutline(title, .35f, new Color32(255, 60, 150, 255));
        for (int i = 0; i < 28; i++)
        {
            float x = -5.1f + i * (10.2f / 27f);
            foreach (float y in new[] { 2.5f, 4.7f })
                WorldKit.Primitive(PrimitiveType.Sphere, sign, "Sign bulb", new Vector3(x, y, -.16f), Vector3.one * .16f, WorldKit.Glow(Gold, 2.8f), false, false)
                    .AddComponent<Blinker>().Let(b => { b.phase = i * .5f; b.speed = 5f; });
        }
        RaceFx.AmbientSparkles(centre, new Color32(255, 220, 120, 255));
    }

    void Card(Transform parent, Vector3 position, float yaw, string rank, Color ink)
    {
        var card = new GameObject("Playing card " + rank).transform; card.SetParent(parent, false);
        card.localPosition = position; card.localRotation = Quaternion.Euler(0, yaw, 0);
        WorldKit.Primitive(PrimitiveType.Cube, card, "Card", Vector3.zero, new Vector3(.9f, .02f, 1.3f), WorldKit.Lit(new Color32(252, 250, 244, 255), null, 1, .3f));
        var label = WorldKit.WorldText(card, "Card rank", rank, new Vector3(0, .015f, 0), 7f, ink);
        label.transform.localRotation = Quaternion.Euler(90, 0, 0);
        label.rectTransform.sizeDelta = new Vector2(.8f, 1f);
        UiKit.ApplyOutline(label, 0f);
    }

    static void Wedge(Transform parent, string name, float a0, float a1, float r0, float r1, float y, Color color)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        Vector3 P(float a, float r) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        var mesh = new Mesh { name = name };
        mesh.vertices = new[] { P(a0, r0), P(a0, r1), P(a1, r1), P(a1, r0) };
        // angles grow counter-clockwise seen from above: wind 0-2-1 so the faces point up
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        mesh.RecalculateBounds();
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = WorldKit.Lit(color, null, 1, .6f);
    }

    // ── Night city around the table ───────────────────────────────────────────
    void BuildCity()
    {
        var city = new GameObject("Night city").transform; city.SetParent(root, false);
        WorldKit.Primitive(PrimitiveType.Cube, city, "Street", new Vector3(0, -.85f, 0), new Vector3(120, .2f, 120), WorldKit.Lit(new Color32(36, 30, 48, 255), null, 1, .2f));
        // Red carpet towards the camera
        WorldKit.Primitive(PrimitiveType.Cube, city, "Red carpet", new Vector3(0, -.74f, -14f), new Vector3(4.5f, .04f, 12f), WorldKit.Lit(new Color32(170, 24, 40, 255), null, 1, .2f));

        var towers = new[]
        {
            (new Vector3(-22, 0, 22), new Vector3(8, 22, 8), "CASINO", 0),
            (new Vector3(-8, 0, 30), new Vector3(9, 30, 7), "HOTEL", 1),
            (new Vector3(9, 0, 29), new Vector3(8, 26, 8), "777", 2),
            (new Vector3(23, 0, 21), new Vector3(8, 19, 8), "POKER", 3),
            (new Vector3(-31, 0, 4), new Vector3(7, 15, 9), "BAR", 1),
            (new Vector3(31, 0, 3), new Vector3(7, 17, 9), "BINGO", 0),
        };
        foreach (var (pos, size, label, neon) in towers) Tower(city, pos, size, label, Neon[neon]);

        // Street lamps along the carpet
        for (int i = 0; i < 4; i++)
            foreach (float side in new[] { -1f, 1f })
            {
                var lamp = new GameObject("Street lamp").transform; lamp.SetParent(city, false);
                lamp.localPosition = new Vector3(side * 3.6f, -.75f, -10f - i * 3.2f);
                WorldKit.Primitive(PrimitiveType.Cylinder, lamp, "Lamp post", new Vector3(0, 1.4f, 0), new Vector3(.14f, 1.4f, .14f), WorldKit.Lit(new Color32(40, 36, 50, 255), null, 1, .6f));
                WorldKit.Primitive(PrimitiveType.Sphere, lamp, "Lamp", new Vector3(0, 2.95f, 0), Vector3.one * .45f, WorldKit.Glow(new Color32(255, 220, 150, 255), 2.4f), false, false);
            }

        foreach (var p in new[] { new Vector3(-14, 2, 10), new Vector3(14, 2, 10), new Vector3(0, 3, 16) })
        {
            var spot = new GameObject("Neon sparkles").transform; spot.SetParent(city, false); spot.position = p;
            RaceFx.AmbientSparkles(spot, new Color32(255, 140, 220, 255));
        }
    }

    void Tower(Transform city, Vector3 pos, Vector3 size, string label, Color neon)
    {
        var tower = new GameObject("Tower " + label).transform; tower.SetParent(city, false); tower.localPosition = pos + new Vector3(0, -.75f, 0);
        WorldKit.Primitive(PrimitiveType.Cube, tower, "Tower body", new Vector3(0, size.y * .5f, 0), size, WorldKit.Lit(new Color32(44, 36, 70, 255), null, 1, .15f));
        // Rows of lit windows on the front face
        var window = WorldKit.Glow(new Color32(255, 220, 140, 255), 1.2f);
        var windowOff = WorldKit.Lit(new Color32(30, 26, 44, 255));
        int rows = Mathf.FloorToInt(size.y / 2.2f) - 1, cols = Mathf.FloorToInt(size.x / 1.6f);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                bool on = ((r * 7 + c * 3 + (int)pos.x) % 5) != 0;
                WorldKit.Primitive(PrimitiveType.Cube, tower, "Window", new Vector3(-size.x * .5f + (c + .5f) * size.x / cols, 1.6f + r * 2.2f, -size.z * .5f - .02f), new Vector3(.7f, 1f, .04f), on ? window : windowOff, false, false);
            }
        // Neon edges and a sign on top
        var neonMat = WorldKit.Glow(neon, 2.6f);
        foreach (float x in new[] { -.5f, .5f })
            WorldKit.Primitive(PrimitiveType.Cube, tower, "Neon edge", new Vector3(x * size.x, size.y * .5f, -size.z * .5f), new Vector3(.18f, size.y, .18f), neonMat, false, false);
        WorldKit.Primitive(PrimitiveType.Cube, tower, "Neon roof", new Vector3(0, size.y, -size.z * .5f), new Vector3(size.x, .18f, .18f), neonMat, false, false);
        var sign = WorldKit.WorldText(tower, "Tower sign", label, new Vector3(0, size.y + 1.8f, -size.z * .5f), 26f, neon);
        sign.rectTransform.sizeDelta = new Vector2(size.x * 1.3f, 3f);
        sign.enableAutoSizing = true; sign.fontSizeMin = 8; sign.fontSizeMax = 26;
        UiKit.ApplyOutline(sign, .3f, new Color32(255, 255, 255, 255));
    }
}

/// <summary>Marks a board field so mouse hover can show what it does.</summary>
public sealed class StripFieldTag : MonoBehaviour { public int index; }

/// <summary>Rotates an object around its up axis (roulette wheel and ball).</summary>
public sealed class Spinner : MonoBehaviour
{
    public float speed = 30f;
    void Update() => transform.Rotate(0, speed * Time.deltaTime, 0, Space.Self);
}

/// <summary>Makes a light bulb blink by pulsing its scale (marquee chase lights and sirens).</summary>
public sealed class Blinker : MonoBehaviour
{
    public float speed = 4f, phase, minScale = .45f;
    Vector3 baseScale;
    void Start() => baseScale = transform.localScale;
    void Update()
    {
        float on = Mathf.Sin(Time.time * speed + phase) > 0 ? 1f : minScale;
        transform.localScale = baseScale * on;
    }
}
