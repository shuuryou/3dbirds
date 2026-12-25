using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Motel;

/// <summary>
/// The one loud thing for fifty miles: a cactus, a star, and an arrow that says "here" in every language. The arrow
/// runs, the star has a bad contact.
/// </summary>
static class NeonSign
{
    const int ArrowGroups = 3;
    const float RoofSheet = 0.1f;           // the posts end inside the roof, or their feet would show below it

    static readonly Vector3 Red = Hex(0xFF3A22);
    static readonly Vector3 Green = Hex(0x2DFF7E);
    static readonly Vector3 Blue = Hex(0x38B6FF);
    static readonly Vector3 Gold = Hex(0xFFC22E);
    static readonly Vector3 Board = Hex(0x24405A);
    static readonly Vector3 ArrowPaint = Hex(0x7A2A2A);
    static readonly Vector3 Steel = Hex(0x5A5358);

    /// <summary>The middle of the arrow, from its tail over the top to its head. X to the right, Y up, in
    /// meters.</summary>
    static readonly Vector3[] ArrowPath =
    [
        new(-3.0f, 3.7f, 0), new(-2.5f, 5.5f, 0), new(-0.4f, 6.5f, 0), new(1.9f, 5.9f, 0), new(3.0f, 4.2f, 0),
        new(3.1f, 2.6f, 0),
    ];

    /// <param name="at">Between the feet of the two posts.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch> perches)
    {
        var place = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        var mesh = stage.Solid;
        mesh.At(place, () =>
        {
            foreach (int side in new[] { -1, 1 })
                mesh.Tube(new(side * 1.0f, RoofSheet, -0.15f), new(side * 1.0f, 6.3f, -0.15f), 0.10f, 0.08f, 8, Steel);
            mesh.Box(new(0, 3.35f, 0), new(3.3f, 3.5f, 0.28f), Board);
            AddArrowBoard(mesh);
            foreach (float x in new[] { -1.3f, -0.45f, 0.45f, 1.3f })
                perches.Add(new Perch(mesh.ToWorld(new(x, 5.10f, 0)), Vector3.UnitY));
        });
        // The tubes hang just in front of the boards.
        var front = Matrix4x4.CreateTranslation(0, 0, 0.24f) * place;
        AddCactus(stage, front);
        AddArrow(stage, Matrix4x4.CreateTranslation(0, 0, 0.12f) * front);
        AddStar(stage, front, perches);
        AddLamps(stage, place);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 4.2f, 0), new(3.2f, 3.6f, 0.8f)));
    }

    static void AddCactus(Stage stage, Matrix4x4 place)
    {
        // The left half of the trunk with its arm, then over the top, and down the right half.
        Vector2[] line =
        [
            new(-0.32f, 1.85f), new(-0.32f, 2.45f), new(-0.92f, 2.45f), new(-1.08f, 2.62f), new(-1.08f, 3.45f),
            new(-0.92f, 3.62f), new(-0.76f, 3.45f), new(-0.76f, 2.82f), new(-0.32f, 2.82f), new(-0.32f, 4.35f),
            new(-0.20f, 4.62f), new(0, 4.72f), new(0.20f, 4.62f), new(0.32f, 4.35f), new(0.32f, 3.25f),
            new(0.76f, 3.25f), new(0.76f, 3.85f), new(0.92f, 4.02f), new(1.08f, 3.85f), new(1.08f, 3.05f),
            new(0.92f, 2.88f), new(0.32f, 2.88f), new(0.32f, 1.85f),
        ];
        Neon.Add(stage, line, isClosed: false, Green, place, Neon.Steady, halo: 0.30f);
        Neon.Add(stage, [new(-1.3f, 1.80f), new(0, 1.80f), new(1.3f, 1.80f)], isClosed: false, Blue, place,
            Neon.Steady);
    }

    static void AddStar(Stage stage, Matrix4x4 place, List<Perch> perches)
    {
        var middle = new Vector2(-1.55f, 7.15f);
        var line = new Vector2[10];
        for (int i = 0; i < line.Length; i++)
        {
            float angle = MathF.Tau * (0.25f + i / 10f);
            float radius = i % 2 == 0 ? 0.95f : 0.40f;
            line[i] = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
        }
        Neon.Add(stage, line, isClosed: true, Gold, place, Neon.Failing(character: 3));
        // A rod of its own rises from the arrow and holds the glass from behind, in the lowest notch and at the top.
        const float behindTheGlass = -0.09f;
        stage.Solid.Tube(Vector3.Transform(new(middle.X, middle.Y - 1.1f, behindTheGlass), place),
            Vector3.Transform(new(middle.X, middle.Y + 0.93f, behindTheGlass), place),
            0.045f, 0.035f, 6, Steel);
        perches.Add(new Perch(Vector3.Transform(new(middle.X, middle.Y + 1.02f, 0), place), Vector3.UnitY));
    }

    // ---- The arrow ----------------------------------------------------------------------------------------

    static Vector2 OnArrow(float share)
    {
        var point = Mathematics.PointOnCurve(ArrowPath, share * (ArrowPath.Length - 1));
        return new Vector2(point.X, point.Y);
    }

    /// <summary>The direction across the arrow, of length 1, pointing to its outer side.</summary>
    static Vector2 AcrossArrow(float share)
    {
        var along = Vector2.Normalize(OnArrow(MathF.Min(share + 0.01f, 1)) - OnArrow(MathF.Max(share - 0.01f, 0)));
        return new Vector2(-along.Y, along.X);
    }

    /// <summary>The tail is narrow, and it widens toward the head.</summary>
    static float HalfWidth(float share) => 0.16f + 0.24f * share;

    static void AddArrowBoard(MeshBuilder mesh)
    {
        const int steps = 26;
        const float front = 0.26f;
        const float back = 0.02f;

        Vector3 Edge(float share, int side, float z) =>
            new(OnArrow(share) + AcrossArrow(share) * HalfWidth(share) * side, z);

        for (int i = 0; i < steps; i++)
        {
            float from = i / (float)steps;
            float to = (i + 1f) / steps;
            mesh.Quad(Edge(from, -1, front), Edge(to, -1, front), Edge(to, 1, front), Edge(from, 1, front), ArrowPaint);
            foreach (int side in new[] { -1, 1 })
                mesh.Quad(Edge(from, side, front), Edge(to, side, front), Edge(to, side, back), Edge(from, side, back),
                    ArrowPaint * 0.7f);
        }
        var (left, right, tip) = Head();
        mesh.Tri(new(left, front), new(right, front), new(tip, front), ArrowPaint);
        mesh.Tri(new(left, back), new(right, back), new(tip, back), ArrowPaint * 0.7f);
    }

    static (Vector2 Left, Vector2 Right, Vector2 Tip) Head()
    {
        var end = OnArrow(1);
        var along = Vector2.Normalize(end - OnArrow(0.97f));
        var across = new Vector2(-along.Y, along.X);
        return (end + across * 0.95f, end - across * 0.95f, end + along * 1.35f);
    }

    static void AddArrow(Stage stage, Matrix4x4 place)
    {
        const int steps = 22;
        var (left, right, tip) = Head();
        Vector2 Edge(int step, int side)
        {
            float share = step / (float)steps;
            return OnArrow(share) + AcrossArrow(share) * HalfWidth(share) * side;
        }

        var outerEdge = Enumerable.Range(0, steps + 1).Select(step => Edge(step, 1));
        var innerEdge = Enumerable.Range(0, steps + 1).Reverse().Select(step => Edge(step, -1));
        Neon.Add(stage, [.. outerEdge, left, tip, right, .. innerEdge], isClosed: true, Red, place, Neon.Steady,
            halo: 0.36f);

        // Rows of bulbs in three groups. Each group lights up in turn, and the eye makes a movement of it, although
        // nothing moves at all: the same trick as in a film.
        const int bulbs = 21;
        for (int group = 0; group < ArrowGroups; group++)
        {
            var mesh = new MeshBuilder { Glow = 1.9f };
            for (int bulb = group; bulb < bulbs; bulb += ArrowGroups)
                mesh.Ball(new(OnArrow((bulb + 0.5f) / bulbs), 0), new(0.10f), detail: 1, Hex(0xFFE3A0));
            var brightness = Neon.TakingTurns(group, ArrowGroups, perSecond: 4.5f);
            stage.Props.Add(new Prop(mesh, _ => place, Tint: time =>
                new Vector4(new Vector3(0.35f + 0.65f * brightness(time)), 1)));
        }
    }

    /// <summary>What the sign does to the roof, the truck and the birds.</summary>
    static void AddLamps(Stage stage, Matrix4x4 place)
    {
        var star = Neon.Failing(character: 3);
        stage.Lamps.Add(new Lamp(Vector3.Transform(new(1.6f, 4.8f, 2.6f), place), Red, 22, Reach: 13));
        stage.Lamps.Add(new Lamp(Vector3.Transform(new(-1.6f, 4.0f, 2.4f), place), Mix(Green, Gold, 0.35f), 14,
            Reach: 12,
            Dimmer: time => 0.65f + 0.35f * star(time)));
    }
}
