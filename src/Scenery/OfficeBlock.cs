using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>What the outside of an office looks like after dark.</summary>
public sealed record OfficeStyle
{
    public Vector3 Glass { get; init; } = Hex(0x24344F);

    /// <summary>Share of the windows behind which somebody is still working, 0..1.</summary>
    public float Busy { get; init; } = 0.4f;

    /// <summary>Meters from floor to floor, and from window to window.</summary>
    public float Floor { get; init; } = 1.7f;
    public float Column { get; init; } = 1.3f;

    public Vector3[] Lights { get; init; } = [Hex(0xFFE2A8), Hex(0xFFD28C), Hex(0xFFF0CE), Hex(0xF3F4E6)];
    public float Brightness { get; init; } = 1.0f;
}

/// <summary>
/// A block of offices: a floor plan pulled straight up, with a grid of windows of which some are lit. Skyscrapers are
/// stacks of these. Meant for the distance: only the sides that face the viewer get windows.
/// </summary>
public static class OfficeBlock
{
    const float InFrontOfWall = 0.15f;      // meters; closer, and from afar the wall flickers through the window

    /// <summary>A rectangular floor plan around the origin, turned by an angle in degrees.</summary>
    public static Vector2[] Rectangle(float width, float depth, float yaw = 0)
    {
        var half = new Vector2(width, depth) / 2;
        Vector2[] corners = [-half, new(half.X, -half.Y), half, new(-half.X, half.Y)];
        var turn = Matrix3x2.CreateRotation(-yaw * MathF.PI / 180);
        return [.. corners.Select(corner => Vector2.Transform(corner, turn))];
    }

    public static Vector2[] Round(float radius, int sides = 14) =>
        [
            .. Enumerable.Range(0, sides)
                .Select(i => OnCircle(i * MathF.Tau / sides, radius))
                .Select(corner => new Vector2(corner.X, corner.Z)),
        ];

    /// <param name="at">Center of the floor plan; its Y is the height of the lowest floor.</param>
    /// <param name="plan">Corners as (x, z) from the center, in order around the edge.</param>
    public static void Add(Stage stage, Vector3 at, Vector2[] plan, float height, OfficeStyle style)
    {
        Vector3 Corner(int i, float y) => at + new Vector3(plan[i % plan.Length].X, y, plan[i % plan.Length].Y);

        // How busy each floor is. Companies rent whole floors, so lights come in bands rather than like confetti.
        int floors = Math.Max((int)(height / style.Floor), 1);
        float[] busy = [.. Enumerable.Range(0, floors).Select(_ => style.Busy * stage.Between(0.3f, 1.7f))];

        for (int i = 0; i < plan.Length; i++)
        {
            stage.Solid.Quad(Corner(i, 0), Corner(i + 1, 0), Corner(i + 1, height), Corner(i, height), style.Glass);
            stage.Solid.Tri(at + new Vector3(0, height, 0), Corner(i, height), Corner(i + 1, height), style.Glass);
            LightWindows(stage, at, Corner(i, 0), Corner(i + 1, 0), height / floors, busy, style);
        }
    }

    static void LightWindows(Stage stage, Vector3 center, Vector3 from, Vector3 to, float floorHeight, float[] busy,
        OfficeStyle style)
    {
        var along = to - from;
        float width = along.Length();
        along /= width;
        var outward = Vector3.Normalize(new Vector3(along.Z, 0, -along.X));
        var middle = (from + to) / 2;
        if (Vector3.Dot(outward, middle - center) < 0) outward = -outward;
        if (Vector3.Dot(outward, stage.View.Eye - middle) < 0) return;

        var mesh = stage.Solid;
        int columns = Math.Max((int)(width / style.Column), 1);
        float step = width / columns;
        for (int floor = 0; floor < busy.Length; floor++)
        {
            bool isLit = false;
            for (int column = 0; column < columns; column++)
            {
                // The neighbor is probably in the same meeting.
                if (stage.Rng.NextSingle() < 0.5f || column == 0) isLit = stage.Rng.NextSingle() < busy[floor];
                if (!isLit) continue;
                var light = style.Lights[stage.Rng.Next(style.Lights.Length)].Jitter(stage.Rng, 0.25f);
                var left = from + along * ((column + 0.12f) * step) + outward * InFrontOfWall;
                var right = from + along * ((column + 0.88f) * step) + outward * InFrontOfWall;
                var sill = new Vector3(0, (floor + 0.25f) * floorHeight, 0);
                var lintel = new Vector3(0, (floor + 0.80f) * floorHeight, 0);
                mesh.Glow = style.Brightness * stage.Between(0.5f, 1.2f);
                mesh.Quad(left + sill, right + sill, right + lintel, left + lintel, light);
            }
        }
        mesh.Glow = 0;
    }
}
