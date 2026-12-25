using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A very old weeping cherry: a few heavy limbs that rise and bend over like the water of a fountain, and from them
/// hundreds of thin twigs that hang straight down, with flowers all the way. Its lowest boughs are so long that they
/// rest on wooden crutches, as gardeners in Kyoto have done for their old trees for centuries.
/// </summary>
public static class WeepingCherry
{
    const int LimbCount = 11;
    const float TuftGap = 0.205f;            // meters between two tufts of flowers on a twig
    const float TuftSize = 0.15f;

    static readonly Vector3 Bark = Hex(0x51423E);
    static readonly Vector3 LightBark = Hex(0x7A675F);
    static readonly Vector3 Twig = Hex(0xA67480);
    static readonly Vector3 Crutch = Hex(0x9A8468);

    /// <param name="reach">Radius of the crown in meters.</param>
    /// <param name="twigs">How many hang down; each costs about 90 triangles.</param>
    /// <param name="boughs">
    /// The ends of the low boughs, as seen from the foot of the tree. Birds can sit in a row on each of them.
    /// </param>
    public static void Add(Stage stage, Vector3 at, float height, float reach, int twigs, Vector3[] boughs,
        List<Perch> perches)
    {
        var fork = at + new Vector3(0.35f, height * 0.36f, 0);
        AddTrunk(stage, at, fork, height);
        foreach (var bough in boughs)
            AddBough(stage, at, fork, at + bough, perches);

        var crown = at + new Vector3(0, height * 0.62f, 0);
        var limbs = new Vector3[LimbCount][];
        float turn = stage.Between(0, MathF.Tau);
        for (int i = 0; i < LimbCount; i++)
        {
            float angle = turn + i * MathF.Tau / LimbCount + stage.Between(-0.2f, 0.2f);
            limbs[i] = AddLimb(stage, fork, angle, reach * stage.Between(0.75f, 1), height * stage.Between(0.86f, 1));
            AddPerches(limbs[i], at, perches);
        }
        for (int i = 0; i < twigs; i++)
            AddTwig(stage, limbs[i % LimbCount], at, crown);
        for (int i = 0; i < LimbCount * 3; i++)
        {
            var spot = PointOnCurve(limbs[i % LimbCount], stage.Between(1.2f, 3.4f));
            Blossom.AddCloud(stage, spot, new Vector3(1.0f, 0.55f, 1.0f), tufts: 90, TuftSize * 1.2f, crown, 0.35f);
        }
        stage.Obstacles.Add(new Obstacle(crown, new Vector3(reach * 0.85f, height * 0.38f, reach * 0.85f)));
    }

    static void AddTrunk(Stage stage, Vector3 at, Vector3 fork, float height)
    {
        float thick = height * 0.062f;
        Vector3[] spine =
        [
            at - new Vector3(0, 0.4f, 0), at + new Vector3(-0.05f, 0.25f, 0),
            at + new Vector3(-0.28f, height * 0.13f, 0.1f), at + new Vector3(0.10f, height * 0.25f, 0),
            fork + new Vector3(0.05f, 0.9f, 0),
        ];
        Vector2[] radii =
            [new(thick * 1.9f), new(thick * 1.45f), new(thick * 1.05f), new(thick), new(thick * 0.30f)];
        AddWood(stage, spine, radii, sides: 14, Vector3.UnitX);
    }

    /// <summary>Old cherry bark has light bands that run around the trunk, not up and down.</summary>
    static void AddWood(Stage stage, Vector3[] spine, Vector2[] radii, int sides, Vector3 sideways)
    {
        float seed = stage.Between(0, 100);
        stage.Solid.AddLoft(spine, radii, sides, sideways, (along, up) =>
            Mix(Bark, LightBark, SmoothStep(0.5f, 0.9f, Noise(along * 34 + seed, up * 2.5f))));
    }

    /// <summary>Up, over and down again. The five points are asked for later, to hang the twigs on.</summary>
    static Vector3[] AddLimb(Stage stage, Vector3 fork, float angle, float reach, float top)
    {
        float rise = top - (fork.Y - stage.Ground(fork.X, fork.Z));
        Vector3 Point(float outward, float up) => fork + OnCircle(angle, reach * outward, rise * up);
        Vector3[] spine =
            [Point(0, 0), Point(0.14f, 0.52f), Point(0.36f, 0.93f), Point(0.68f, 0.96f), Point(1, 0.62f)];
        float thick = reach * 0.044f;
        Vector2[] radii = [new(thick), new(thick * 0.8f), new(thick * 0.55f), new(thick * 0.32f), new(0.02f)];
        AddWood(stage, spine, radii, sides: 7, sideways: OnCircle(angle + MathF.Tau / 4, 1));
        return spine;
    }

    /// <summary>
    /// A twig leaves its limb sideways and is pulled down by its own weight. In front of the trunk they are short, or
    /// the tree would be nothing but a curtain.
    /// </summary>
    static void AddTwig(Stage stage, Vector3[] limb, Vector3 at, Vector3 crown)
    {
        var root = PointOnCurve(limb, stage.Between(1.3f, 4));
        var outward = (root - at) with { Y = 0 };
        var direction = Vector3.Normalize(outward + new Vector3(stage.Between(-2, 2), 0, stage.Between(-2, 2)));
        bool isInFront = outward.Z > 0 && MathF.Abs(outward.X) < outward.Length() * 0.85f;
        float lowest = isInFront ? stage.Between(0.38f, 0.75f) : stage.Between(0.14f, 0.65f);
        float room = root.Y - at.Y;
        float length = room * (1 - lowest);
        float bow = stage.Between(0.5f, 1.3f);

        Vector3 PointAt(float t) =>
            root + direction * bow * (1 - MathF.Exp(-3 * t))
                + new Vector3(0, 0.25f * t - length * t * t * (1.6f - 0.6f * t), 0);

        var mesh = stage.Solid;
        const int pieces = 3;
        // Thinner than a pixel. A flat ribbon that faces the viewer looks the same as a round twig, for a third of the
        // triangles.
        var halfWidth = new Vector3(0.012f, 0, 0);
        for (int i = 0; i < pieces; i++)
        {
            mesh.Sway = 1.3f * i / pieces;
            var top = PointAt(i / (float)pieces);
            var bottom = PointAt((i + 1f) / pieces);
            mesh.Quad(top - halfWidth, top + halfWidth, bottom + halfWidth, bottom - halfWidth, Twig);
        }
        mesh.Sway = 0;

        float depth = stage.Between(0.15f, 0.75f);          // every twig has its own shade of pink
        int tufts = (int)(length / TuftGap);
        for (int i = 0; i < tufts; i++)
        {
            float t = (i + stage.Rng.NextSingle()) / tufts;
            var loose = new Vector3(stage.Between(-1, 1), stage.Between(-1, 1), stage.Between(-1, 1)) * 0.10f;
            var spot = PointAt(t) + loose;
            Blossom.AddTuft(stage, spot, TuftSize * (1.25f - 0.5f * t), spot - crown, depth + 0.3f * t, 1.3f * t);
        }
    }

    // ---- For the birds ------------------------------------------------------------------------------------

    static void AddPerches(Vector3[] limb, Vector3 at, List<Perch> perches)
    {
        for (float place = 1.5f; place < 3.9f; place += 0.35f)
        {
            var spot = PointOnCurve(limb, place);
            var outward = Vector3.Normalize((spot - at) with { Y = 0 });
            if (outward.Z < -0.2f) continue;                // nobody would see it at the back
            float radius = float.Lerp(0.17f, 0.04f, (place - 1.5f) / 2.4f);
            perches.Add(new Perch(spot + new Vector3(0, radius, 0), outward) { Sheds = true });
        }
    }

    /// <summary>One long arm just above our heads, almost level, with a crutch under it.</summary>
    static void AddBough(Stage stage, Vector3 at, Vector3 fork, Vector3 end, List<Perch> perches)
    {
        var root = Vector3.Lerp(at, fork, 0.72f);
        var way = end - root;
        Vector3[] spine =
        [
            root, root + way * 0.25f + new Vector3(0, 0.35f, 0), root + way * 0.52f + new Vector3(0, 0.10f, 0),
            root + way * 0.78f + new Vector3(0, 0.28f, 0), end,
        ];
        float[] thickness = [0.30f, 0.21f, 0.17f, 0.12f, 0.05f];
        var sideways = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY));
        AddWood(stage, spine, [.. thickness.Select(radius => new Vector2(radius))], sides: 9, sideways);
        AddCrutch(stage, PointOnCurve(spine, 2.6f), sideways);

        const int steps = 16;
        var top = Enumerable.Range(0, steps + 1).Select(i =>
        {
            float place = 0.8f + 3.0f * i / steps;
            return PointOnCurve(spine, place) + new Vector3(0, Sample(thickness, place / 4) * 0.97f, 0);
        });
        var facing = sideways.Z > 0 ? sideways : -sideways;
        new PerchRow(top, facing).AddPerches(perches, gap: 0.55f, sheds: true);

        for (int i = 0; i < 26; i++)        // a few flowers straight from the old wood, below and behind the birds
        {
            var spot = PointOnCurve(spine, stage.Between(0.8f, 4)) - facing * 0.16f - new Vector3(0, 0.12f, 0);
            for (int tuft = 0; tuft < 5; tuft++)
            {
                var loose = new Vector3(stage.Between(-1, 1), stage.Between(-1, 0.4f), stage.Between(-1, 0.3f)) * 0.2f;
                Blossom.AddTuft(stage, spot + loose, TuftSize, Vector3.UnitY - facing * 0.3f, 0.4f, sway: 0);
            }
        }
    }

    /// <summary>A post with a crossbar, and a straw mat in between so that nothing chafes.</summary>
    static void AddCrutch(Stage stage, Vector3 under, Vector3 sideways)
    {
        var top = under - new Vector3(0, 0.20f, 0);
        var foot = stage.OnGround(under.X, under.Z) - new Vector3(0, 0.2f, 0);
        stage.Solid.Tube(foot, top, 0.075f, 0.065f, 7, Crutch);
        stage.Solid.Tube(top - sideways * 0.45f, top + sideways * 0.45f, 0.07f, 0.07f, 7, Crutch * 0.9f);
        stage.Solid.Tube(top - new Vector3(0, 0.28f, 0), top - new Vector3(0, 0.08f, 0), 0.10f, 0.10f, 8,
            Hex(0x3E3A34));
    }
}
