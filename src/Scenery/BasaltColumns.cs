using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A cliff of basalt. When a thick layer of lava cools, it shrinks and cracks, and the cracks meet at angles of 120
/// degrees because that takes the least work. What remains is a honeycomb of upright columns, mostly with six sides.
/// So the whole cliff is one shape, a hexagonal pillar, standing at every cell of a honeycomb in its own height.
/// </summary>
/// <param name="spacing">From the middle of a column to the middle of the next, in meters.</param>
/// <param name="top">
/// How high the column at (x, z) reaches, or null where there is none. Asked for the middle of every cell.
/// </param>
/// <param name="foot">Where all of them end below, usually under water.</param>
public sealed class BasaltColumns(float spacing, Func<float, float, float?> top, float foot)
{
    const float DrumHeight = 1.9f;          // columns also crack across, into drums like those of a Greek temple

    static readonly Vector3 Rock = Hex(0x4C4B50);
    static readonly Vector3 Wet = Hex(0x1D1F25);
    static readonly Vector3 Guano = Hex(0xCFCBBE);
    static readonly Vector3 Lichen = Hex(0xB98A3A);
    static readonly Vector3 Moss = Hex(0x5E7440);

    /// <summary>Up to where the waves keep the rock wet and black.</summary>
    public float WetBelow { get; init; } = float.NegativeInfinity;

    /// <summary>What lies on top of a column with its top at this point; bare rock if it answers null.</summary>
    public Func<Vector3, Vector3?> Cover { get; init; } = _ => null;

    /// <summary>How white the birds have made it, 0..1.</summary>
    public float Whitened { get; init; }

    /// <summary>Builds all columns in a rectangle, and returns the middle of every top.</summary>
    public List<Vector3> AddTo(Stage stage, float minX, float maxX, float minZ, float maxZ)
    {
        // In a honeycomb the rows are closer together than the columns, and every second row is shifted by half a cell.
        float rowGap = spacing * MathF.Sqrt(3) / 2;
        var tops = new List<Vector3>();
        for (int row = (int)(maxZ / rowGap); row >= minZ / rowGap; row--)
        {
            float shift = row % 2 == 0 ? 0 : spacing / 2;
            for (int column = (int)(minX / spacing); column <= maxX / spacing; column++)
            {
                var middle = new Vector2(column * spacing + shift, row * rowGap);
                if (top(middle.X, middle.Y) is not { } height || height <= foot) continue;
                AddColumn(stage, middle, height);
                tops.Add(new Vector3(middle.X, height, middle.Y));
            }
        }
        return tops;
    }

    void AddColumn(Stage stage, Vector2 middle, float height)
    {
        var mesh = stage.Solid;
        var rock = Rock.Jitter(stage.Rng, 0.20f);
        float radius = spacing / MathF.Sqrt(3);         // from the middle to a corner
        var surface = new Vector3(middle.X, height, middle.Y);
        var cover = Cover(surface);
        for (int side = 0; side < 6; side++)
        {
            // Corners at 30, 90, 150 ... degrees, so the sides face the six neighbors at 0, 60, 120 ... degrees.
            float angle = side * MathF.Tau / 6;
            var neighbor = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * spacing;
            float hiddenBelow = MathF.Max(top(neighbor.X, neighbor.Y) ?? foot, foot);
            var corner = OnCircle(angle - MathF.Tau / 12, radius);
            var nextCorner = OnCircle(angle + MathF.Tau / 12, radius);
            AddSide(stage, surface, corner, nextCorner, hiddenBelow, rock);
        }
        AddTop(stage, surface, radius, cover ?? TopColor(stage, surface, rock));
    }

    /// <summary>One face, drum by drum, only as far down as the next column does not hide it.</summary>
    void AddSide(Stage stage, Vector3 surface, Vector3 corner, Vector3 nextCorner, float hiddenBelow, Vector3 rock)
    {
        float upper = surface.Y;
        int drum = 0;
        while (upper > hiddenBelow + 0.01f)
        {
            float cracks = DrumHeight * (0.7f + 0.6f * Noise(surface.X * 3.1f + drum * 7, surface.Z * 3.1f));
            float lower = MathF.Max(upper - cracks, hiddenBelow);
            // Each drum is a hair wider or narrower than the one above it, but never so narrow that light gets through.
            float width = 1 + 0.035f * Noise(surface.X * 5 + drum * 3, surface.Z * 5);
            Vector3 Point(Vector3 edge, float y) => new(surface.X + edge.X * width, y, surface.Z + edge.Z * width);

            var shade = rock * (0.86f + 0.28f * Noise(surface.X * 2 + drum * 5, surface.Z * 2 + 40));
            var above = SideColor(surface, upper, shade);
            var below = SideColor(surface, lower, shade * 0.86f);
            var (a, b) = (Point(corner, upper), Point(nextCorner, upper));
            var (c, d) = (Point(nextCorner, lower), Point(corner, lower));
            stage.Solid.Tri(a, b, c, above, above, below);
            stage.Solid.Tri(a, c, d, above, below, below);
            upper = lower;
            drum++;
        }
    }

    Vector3 SideColor(Vector3 surface, float y, Vector3 shade)
    {
        // Birds sit on the top, and what they leave behind runs down the side.
        float streak = Noise(surface.X * 1.7f, surface.Z * 1.7f + 9) * SmoothStep(3.2f, 0, surface.Y - y);
        var color = Mix(shade, Guano, Whitened * 0.75f * SmoothStep(0.35f, 0.8f, streak));
        float mossy = SmoothStep(0.62f, 0.80f, Noise(surface.X * 0.4f + 3, y * 0.5f + surface.Z * 0.4f));
        color = Mix(color, Moss, 0.55f * mossy);
        return Mix(color, Wet, SmoothStep(WetBelow + 1.4f, WetBelow - 0.4f, y));
    }

    Vector3 TopColor(Stage stage, Vector3 surface, Vector3 rock)
    {
        float dirt = Noise(surface.X * 1.3f + 70, surface.Z * 1.3f);
        var color = Mix(rock * 1.15f, Guano, Whitened * SmoothStep(0.30f, 0.75f, dirt));
        if (stage.Rng.NextSingle() < 0.16f) color = Mix(color, Lichen, 0.55f);
        return Mix(color, Wet, SmoothStep(WetBelow + 1.4f, WetBelow - 0.4f, surface.Y));
    }

    static void AddTop(Stage stage, Vector3 surface, float radius, Vector3 color)
    {
        for (int side = 0; side < 6; side++)
        {
            float angle = (side - 0.5f) * MathF.Tau / 6;
            var corner = surface + OnCircle(angle, radius);
            var nextCorner = surface + OnCircle(angle + MathF.Tau / 6, radius);
            stage.Solid.Tri(surface, corner, nextCorner, color);
        }
    }
}
