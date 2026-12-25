using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Bare rock that frost has split into slabs. It is a heap of blocks, each turned a little differently, with a rough
/// skin around all of them together (see <see cref="Sculpture"/>). Where a <see cref="Rock"/> is a potato, this has
/// edges and ledges.
/// </summary>
public static class Outcrop
{
    const float PerchGap = 0.95f;           // meters
    const float FlatEnough = 0.80f;         // of the upward part of the normal; 1 is level

    static readonly Vector3 SnowColor = Hex(0xE9EFF8);

    readonly record struct Slab(Vector3 Middle, Vector3 Half, Matrix4x4 ToLocal);

    /// <param name="size">Half the width, the height, and half the depth, in meters.</param>
    /// <param name="snow">0 for bare rock, 1 for snow on everything that is flat.</param>
    /// <param name="perches">Receives places on the ledges that we can see.</param>
    /// <returns>The rock itself: how deep a point lies below its surface, and below zero outside it.</returns>
    /// <param name="count">How many of those, at most.</param>
    public static Func<Vector3, float> Add(Stage stage, Vector3 at, Vector3 size, Vector3 color, float snow,
        List<Perch>? perches = null, int count = 0, float cell = 0.34f)
    {
        var slabs = SplitIntoSlabs(stage, at, size);

        // In any one of the blocks is in the rock. The noise breaks the edges off.
        float Depth(Vector3 place)
        {
            float deepest = float.NegativeInfinity;
            foreach (var slab in slabs)
            {
                var local = Vector3.Abs(Vector3.Transform(place - slab.Middle, slab.ToLocal));
                var left = slab.Half - local;
                deepest = MathF.Max(deepest, MathF.Min(left.X, MathF.Min(left.Y, left.Z)));
            }
            float chips = Noise(place.X * 1.9f + place.Y, place.Z * 1.9f) + Noise(place.Y * 2.3f, place.X * 1.2f + 30);
            return deepest + 0.32f * (chips - 1);
        }

        Sculpture.Finish FinishAt(Vector3 place, Vector3 normal)
        {
            float drift = Noise(place.X * 0.55f + 13, place.Z * 0.55f);
            // A dent in a steep side can face up as well, but snow needs a ledge, with open air above it.
            bool isLedge = normal.Y > 0.70f && Depth(place + new Vector3(0, 0.6f, 0)) < -0.35f;
            bool isSnowed = isLedge && drift < snow;
            var shade = color * (0.75f + 0.5f * Noise(place.X * 0.9f, place.Y * 1.7f + place.Z));
            return new Sculpture.Finish(isSnowed ? SnowColor : shade, default);
        }

        var margin = new Vector3(1.0f, 1.2f, 1.0f);
        int firstVertex = stage.Solid.VertexCount;
        stage.Solid.AddSculpture(Depth, at - size with { Y = 1.2f } - margin, at + size + margin, cell, FinishAt);
        FacetAll(stage.Solid, firstVertex);

        if (perches != null) FindLedges(stage, Depth, at, size, perches, count);
        stage.Obstacles.Add(new Obstacle(Center: at + new Vector3(0, size.Y * 0.35f, 0),
            size * new Vector3(0.95f, 0.65f, 0.95f)));
        return Depth;
    }

    /// <summary>Where crags lean against each other, a ledge of one can lie inside the next. Nobody can sit there.
    /// </summary>
    public static void RemoveBuried(List<Perch> perches, IReadOnlyList<Func<Vector3, float>> crags)
    {
        var body = new Vector3(0, 0.35f, 0);
        perches.RemoveAll(perch => crags.Any(depth => depth(perch.Position + body) > -0.12f));
    }

    /// <summary>The largest in the middle, and around it smaller ones that lean against it.</summary>
    static List<Slab> SplitIntoSlabs(Stage stage, Vector3 at, Vector3 size)
    {
        const int number = 9;
        var slabs = new List<Slab>();
        for (int i = 0; i < number; i++)
        {
            float share = i / (number - 1f);
            float outward = MathF.Sqrt(share) * 0.72f;
            // 2.4 radians: the golden angle
            var aside = OnCircle(i * 2.4f + stage.Between(-0.4f, 0.4f), outward);
            float height = size.Y * float.Lerp(0.95f, 0.30f, share) * stage.Between(0.85f, 1.1f);
            var half = new Vector3(size.X * stage.Between(0.30f, 0.46f), height / 2 + 0.7f,
                size.Z * stage.Between(0.32f, 0.5f));
            var turn = Matrix4x4.CreateFromYawPitchRoll(stage.Between(-0.7f, 0.7f), stage.Between(-0.16f, 0.16f),
                stage.Between(-0.20f, 0.20f));
            var middle = at + aside * size with { Y = 0 } + new Vector3(0, height / 2 - 0.7f, 0);
            slabs.Add(new Slab(middle, half, Matrix4x4.Transpose(turn)));               // turned back, see below
        }
        return slabs;
    }

    /// <summary>
    /// Rock breaks in flat pieces, and each has one color. A tile is two triangles, six corners, and all of them take
    /// the color of the first. Normals that are zero ask the shader for flat facets, see
    /// <see cref="MeshBuilder.Normals"/>. Snow is different: it fills the dents and lies level, so it catches the same
    /// light all over. (And above: a rotation matrix turned over along its diagonal is the rotation the other way.)
    /// </summary>
    static void FacetAll(MeshBuilder mesh, int firstVertex)
    {
        const int cornersPerTile = 6;
        for (int i = firstVertex; i < mesh.VertexCount; i++)
        {
            mesh.Colors[i] = mesh.Colors[i - (i - firstVertex) % cornersPerTile];
            bool isSnowed = mesh.Colors[i] == SnowColor;
            mesh.Normals[i] = isSnowed ? Vector3.UnitY : Vector3.Zero;
        }
    }

    /// <summary>Lets a plumb line down at random places, and keeps those where it comes to rest on something level.
    /// </summary>
    static void FindLedges(Stage stage, Func<Vector3, float> depth, Vector3 at, Vector3 size, List<Perch> perches,
        int count)
    {
        for (int tries = 0; tries < 700 && count > 0; tries++)
        {
            float x = at.X + stage.Between(-1, 1) * size.X;
            float z = at.Z + stage.Between(-0.35f, 1.05f) * size.Z;             // not behind the rock
            if (Plumb(depth, x, z, from: at.Y + size.Y + 1, to: at.Y + 0.35f) is not { } y) continue;
            if (stage.Ground(x, z) > y - 0.1f) continue;
            const float step = 0.22f;
            float HeightAt(float x, float z) => Plumb(depth, x, z, y + 1, y - 1) ?? -9;     // -9 is an abyss
            float slopeX = HeightAt(x + step, z) - HeightAt(x - step, z);
            float slopeZ = HeightAt(x, z + step) - HeightAt(x, z - step);
            var normal = Vector3.Normalize(new Vector3(-slopeX, 2 * step, -slopeZ));
            var spot = new Vector3(x, y - 0.03f, z);
            if (normal.Y < FlatEnough) continue;
            if (perches.Any(perch => Vector3.Distance(perch.Position, spot) < PerchGap)) continue;

            var outward = new Vector3(x - at.X, 2.5f, z - at.Z + size.Z * 0.5f);
            perches.Add(new Perch(spot, Vector3.Normalize(outward)));
            count--;
        }
    }

    /// <summary>The height at which a point that comes down here first touches the rock, or null if it never does.
    /// </summary>
    static float? Plumb(Func<Vector3, float> depth, float x, float z, float from, float to)
    {
        const float step = 0.24f;
        float above = depth(new Vector3(x, from, z));
        for (float y = from - step; y > to; y -= step)
        {
            float here = depth(new Vector3(x, y, z));
            if (here > 0) return y + step * here / (here - MathF.Min(above, -1e-4f));
            above = here;
        }
        return null;
    }
}
