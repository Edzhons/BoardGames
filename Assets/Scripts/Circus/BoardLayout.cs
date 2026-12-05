using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The 40-island race track: a winding three-lane serpentine over the lagoon.
/// Positions are generated along the path; the special islands are placed by hand for a fair, eventful race.
/// </summary>
public sealed class BoardLayout
{
    public const int TileCount = 40;
    public int Finish => TileCount - 1;

    public readonly Vector3[] positions = new Vector3[TileCount];
    public readonly TileKind[] kinds = new TileKind[TileCount];
    /// <summary>Destination island for cannons and whirlpools (-1 for others).</summary>
    public readonly int[] targets = new int[TileCount];

    public const float IslandRadius = 1.05f;
    const float LaneWidth = 26f, TurnRadius = 3.7f;

    public BoardLayout()
    {
        for (int i = 0; i < TileCount; i++) { kinds[i] = TileKind.Normal; targets[i] = -1; }
        kinds[0] = TileKind.Start;
        kinds[Finish] = TileKind.Finish;

        Place(TileKind.Cannon, 3, 12);
        Place(TileKind.Star, 5);
        Place(TileKind.Encore, 7);
        Place(TileKind.Shield, 8);
        Place(TileKind.Trap, 10);
        Place(TileKind.Cage, 11);
        Place(TileKind.Mystery, 14);
        Place(TileKind.Star, 16);
        Place(TileKind.Trap, 18);
        Place(TileKind.Cannon, 20, 29);
        Place(TileKind.Encore, 22);
        Place(TileKind.Mystery, 23);
        Place(TileKind.Whirlpool, 25, 15);
        Place(TileKind.Shield, 26);
        Place(TileKind.Trap, 27);
        Place(TileKind.Star, 30);
        Place(TileKind.Cage, 31);
        Place(TileKind.Trap, 33);
        Place(TileKind.Mystery, 34);
        Place(TileKind.Whirlpool, 36, 24);
        Place(TileKind.Trap, 38);

        BuildPath();
    }

    void Place(TileKind kind, int index, int target = -1) { kinds[index] = kind; targets[index] = target; }

    /// <summary>Samples evenly spaced islands along: lane → right U-turn → lane → left U-turn → lane.</summary>
    void BuildPath()
    {
        var points = new List<Vector3>();
        float half = LaneWidth * .5f;
        const int laneSamples = 120, turnSamples = 60;
        for (int i = 0; i <= laneSamples; i++) { float t = i / (float)laneSamples; points.Add(new Vector3(Mathf.Lerp(-half, half, t), 0, Mathf.Sin(t * Mathf.PI * 3f) * .9f)); }
        for (int i = 1; i <= turnSamples; i++) { float a = -90f + 180f * i / turnSamples; points.Add(new Vector3(half + Mathf.Cos(a * Mathf.Deg2Rad) * TurnRadius, 0, TurnRadius + Mathf.Sin(a * Mathf.Deg2Rad) * TurnRadius)); }
        for (int i = 1; i <= laneSamples; i++) { float t = i / (float)laneSamples; points.Add(new Vector3(Mathf.Lerp(half, -half, t), 0, TurnRadius * 2f - Mathf.Sin(t * Mathf.PI * 3f) * .9f)); }
        for (int i = 1; i <= turnSamples; i++) { float a = 270f - 180f * i / turnSamples; points.Add(new Vector3(-half + Mathf.Cos(a * Mathf.Deg2Rad) * TurnRadius, 0, TurnRadius * 3f + Mathf.Sin(a * Mathf.Deg2Rad) * TurnRadius)); }
        for (int i = 1; i <= laneSamples; i++) { float t = i / (float)laneSamples; points.Add(new Vector3(Mathf.Lerp(-half, half, t), 0, TurnRadius * 4f + Mathf.Sin(t * Mathf.PI * 3f) * .9f)); }

        var cumulative = new float[points.Count];
        for (int i = 1; i < points.Count; i++) cumulative[i] = cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        float total = cumulative[points.Count - 1];

        int segment = 1;
        for (int tile = 0; tile < TileCount; tile++)
        {
            float distance = total * tile / (TileCount - 1);
            while (segment < points.Count - 1 && cumulative[segment] < distance) segment++;
            float span = cumulative[segment] - cumulative[segment - 1];
            float t = span > 0 ? (distance - cumulative[segment - 1]) / span : 0;
            Vector3 p = Vector3.Lerp(points[segment - 1], points[segment], t);
            p.z -= TurnRadius * 2f; // centre the board on the origin
            p.y = Mathf.Sin(tile * .75f) * .28f + (tile == 0 || tile == Finish ? .15f : 0f);
            positions[tile] = p;
        }
    }

    public Vector3 Center => Vector3.zero;
    public Vector3 Size => new Vector3(LaneWidth + TurnRadius * 2f + IslandRadius * 2f, 0, TurnRadius * 4f + IslandRadius * 2f + 1.8f);
}
