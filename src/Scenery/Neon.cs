using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Builds a bright tube and colored halo. Place a Lamp near the sign to illuminate adjacent surfaces.
/// </summary>
public static class Neon
{
    const float TubeRadius = 0.055f;        // meters
    const int TubeSides = 6;
    const int HaloSides = 12;
    const float HaloOpacity = 0.50f;

    /// <param name="line">The way of the tube, in the flat plane of the sign: X to the right, Y up.</param>
    /// <param name="place">Where the sign is, and which way it faces.</param>
    /// <param name="brightness">0..1 at a time in seconds, such as <see cref="Steady"/>.</param>
    /// <param name="halo">Radius of the light around the tube, in meters.</param>
    public static void Add(Stage stage, IReadOnlyList<Vector2> line, bool isClosed, Vector3 color, Matrix4x4 place,
        Func<float, float> brightness, float halo = 0.42f)
    {
        var tube = new MeshBuilder { Glow = 1.5f };
        AddTube(tube, line, isClosed, TubeRadius, TubeSides, Mix(color, Vector3.One, 0.45f));
        // Gas that does not glow is clear, and what is left is a gray glass tube.
        stage.Props.Add(new Prop(tube, _ => place, Tint: time =>
        {
            float light = brightness(time);
            return new Vector4(new Vector3(0.22f + 0.78f * light), 1);
        }));

        var glow = new MeshBuilder();
        AddTube(glow, line, isClosed, halo, HaloSides, color);
        stage.Props.Add(new Prop(glow, _ => place, SurfaceKind.Halo,
            time => new Vector4(1, 1, 1, HaloOpacity * brightness(time))));
    }

    // ---- Good and bad contacts ----------------------------------------------------------------------------

    public static float Steady(float time) => 1;

    /// <summary>
    /// A tube that has had enough. Most of the time it burns; then comes a bad spell, in which it goes on and off many
    /// times a second. Both are read from the same smooth noise, once slowly and once fast, so nothing has to be
    /// remembered and the lamp in front of the sign agrees with the tube without asking it.
    /// </summary>
    /// <param name="character">Any number; two signs with different ones do not fail together.</param>
    public static Func<float, float> Failing(float character) => time =>
    {
        bool isBadSpell = Noise(time * 0.30f, character) > 0.70f;
        if (!isBadSpell) return 1;
        return Noise(time * 19, character + 50) > 0.47f ? 1 : 0.06f;
    };

    /// <summary>One of several groups that take turns, so that a light seems to run along the sign.</summary>
    public static Func<float, float> TakingTurns(int group, int groups, float perSecond) => time =>
        (int)(time * perSecond) % groups == group ? 1 : 0.12f;

    // ---- Shapes -------------------------------------------------------------------------------------------

    /// <summary>
    /// A ring of points around every corner of the line, joined to the next ring. At a corner the ring stands halfway
    /// between the two directions, like the joint in a picture frame, so there is no gap and no overlap. That matters
    /// for the halo: where two see-through things overlap, one would see a bright spot.
    /// </summary>
    static void AddTube(MeshBuilder mesh, IReadOnlyList<Vector2> line, bool isClosed, float radius, int sides,
        Vector3 color)
    {
        int count = line.Count;
        Vector2 PointAt(int i) => isClosed ? line[(i % count + count) % count] : line[Math.Clamp(i, 0, count - 1)];

        void AddCorner(int ring, int side)
        {
            var before = PointAt(ring) - PointAt(ring - 1);
            var after = PointAt(ring + 1) - PointAt(ring);
            if (before == Vector2.Zero) before = after;
            if (after == Vector2.Zero) after = before;
            var along = Vector2.Normalize(Vector2.Normalize(before) + Vector2.Normalize(after));
            // In a sharp corner the joint has to be wider than the tube, but not without end.
            float widen = 1 / MathF.Max(Vector2.Dot(along, Vector2.Normalize(after)), 0.6f);
            var across = new Vector3(-along.Y, along.X, 0);
            float angle = side * MathF.Tau / sides;
            var outward = across * MathF.Cos(angle) + Vector3.UnitZ * MathF.Sin(angle);
            var offset = across * (MathF.Cos(angle) * widen) + Vector3.UnitZ * MathF.Sin(angle);
            var middle = new Vector3(PointAt(ring), 0);
            mesh.Raw(middle + offset * radius, outward, color, new Vector2(0, mesh.Glow));
        }

        int pieces = isClosed ? count : count - 1;
        for (int ring = 0; ring < pieces; ring++)
        {
            for (int side = 0; side < sides; side++)
            {
                AddCorner(ring, side);
                AddCorner(ring + 1, side);
                AddCorner(ring + 1, side + 1);
                AddCorner(ring, side);
                AddCorner(ring + 1, side + 1);
                AddCorner(ring, side + 1);
            }
        }
        if (isClosed) return;
        AddEnd(mesh, line[0], line[1], radius, sides, color);
        AddEnd(mesh, line[^1], line[^2], radius, sides, color);
    }

    /// <summary>Half a ball. A halo with a flat end would stop like a cut sausage.</summary>
    static void AddEnd(MeshBuilder mesh, Vector2 end, Vector2 inside, float radius, int sides, Vector3 color)
    {
        const int rings = 4;
        var outward = new Vector3(Vector2.Normalize(end - inside), 0);
        var across = new Vector3(-outward.Y, outward.X, 0);

        void AddCorner(int ring, int side)
        {
            float up = ring * MathF.Tau / 4 / rings;
            float angle = side * MathF.Tau / sides;
            var rim = across * MathF.Cos(angle) + Vector3.UnitZ * MathF.Sin(angle);
            var direction = rim * MathF.Cos(up) + outward * MathF.Sin(up);
            mesh.Raw(new Vector3(end, 0) + direction * radius, direction, color, new Vector2(0, mesh.Glow));
        }

        for (int ring = 0; ring < rings; ring++)
        {
            for (int side = 0; side < sides; side++)
            {
                AddCorner(ring, side);
                AddCorner(ring + 1, side);
                AddCorner(ring + 1, side + 1);
                AddCorner(ring, side);
                AddCorner(ring + 1, side + 1);
                AddCorner(ring, side + 1);
            }
        }
    }
}
