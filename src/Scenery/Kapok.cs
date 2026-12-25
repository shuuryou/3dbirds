using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The giant that stands head and shoulders above the rain forest. The soil is thin, so it does not go deep: it props
/// itself up with buttresses, roots like the walls of a room. High up it spreads its limbs like an umbrella.
/// </summary>
public static class Kapok
{
    const int Buttresses = 7;

    static readonly Vector3 Bark = Hex(0x716A5E);
    static readonly Vector3 Moss = Hex(0x5C7A38);
    static readonly Vector3 Leaves = Hex(0x568F34);

    /// <param name="height">Up to where the limbs begin, in meters.</param>
    /// <param name="spread">Length of the limbs in meters.</param>
    /// <param name="perches">Seats on the limbs, with room behind for a long tail.</param>
    public static void Add(Stage stage, Vector3 at, float height, float spread, List<Perch> perches)
    {
        AddTrunk(stage, at, height);
        var fork = at + new Vector3(0, height, 0);
        const int limbs = 9;
        for (int i = 0; i < limbs; i++)
        {
            // Evenly around, but the ones toward the viewer would hide the rest.
            float angle = i * MathF.Tau / limbs + 0.2f;
            float reach = spread * stage.Between(0.80f, 1.05f) * (MathF.Sin(angle) > 0.5f ? 0.65f : 1);
            AddLimb(stage, fork, angle, reach, spread, perches);
        }
        AddDeadLimb(stage, at + new Vector3(0, height * 0.62f, 0), angle: MathF.PI * 0.97f, spread * 0.72f, perches);
        AddDeadLimb(stage, at + new Vector3(0, height * 0.74f, 0), angle: MathF.PI * 0.05f, spread * 0.62f, perches);
        AddRoof(stage, fork, spread);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, height * 0.4f, 0), new(1.8f, height * 0.6f, 1.8f)));
        stage.Obstacles.Add(new Obstacle(fork + new Vector3(0, spread * 0.68f, 0),
            new(spread * 1.05f, spread * 0.32f, spread * 0.9f)));
    }

    // ---- Trunk --------------------------------------------------------------------------------------------

    static void AddTrunk(Stage stage, Vector3 at, float height)
    {
        float thick = height * 0.075f;

        Vector3 Point(float u, float v)
        {
            float angle = -u * MathF.Tau;
            float up = 1 - v;
            // A high power of a wave leaves narrow ridges with wide hollows between them. They swell near the ground.
            float ridge = MathF.Pow(MathF.Abs(MathF.Cos(angle * Buttresses / 2f + 0.5f * MathF.Sin(angle))), 7);
            float swell = MathF.Pow(1 - MathF.Min(up / 0.42f, 1), 2.2f);
            float radius = thick * (1 - 0.32f * up + 0.35f * swell + 2.6f * swell * ridge);
            return at + OnCircle(angle, radius, up * height - 0.35f);
        }

        stage.Solid.AddSurface(84, 20, Point, (u, v, normal) =>
        {
            float up = 1 - v;
            float moss = SmoothStep(0.45f, 0.05f, up) * SmoothStep(0.35f, 0.7f, Noise(u * 30, up * 9));
            float stripes = Noise(u * 60, up * 5);
            return Mix(Bark * (0.78f + 0.34f * stripes), Moss, 0.8f * moss);
        });
    }

    // ---- Limbs --------------------------------------------------------------------------------------------

    static void AddLimb(Stage stage, Vector3 fork, float angle, float reach, float spread,
        List<Perch> perches)
    {
        // Out first and then up, like the arm of a candlestick, so that there is a long level stretch to sit on.
        Vector3 At(float outward, float up) => fork + OnCircle(angle, reach * outward, reach * up);
        List<Vector3> spine = [At(0, -0.22f), At(0.18f, 0.12f), At(0.45f, 0.20f), At(0.75f, 0.32f), At(1, 0.62f)];
        float thick = reach * 0.050f;
        // It starts as thin as the trunk, inside the trunk, and only shows where the two part.
        List<Vector2> radii =
        [
            new(thick * 0.85f), new(thick * 1.1f), new(thick * 0.8f), new(thick * 0.55f), new(0.05f),
        ];
        var inTheRoof = At(1.1f, RoofHeight(spread, reach * 1.1f) / reach);
        if (inTheRoof.Y > spine[^1].Y)      // a short limb has further to climb before it gets to the light
        {
            radii[^1] = new(thick * 0.4f);
            spine.Add(inTheRoof);
            radii.Add(new(0.04f));
        }
        var sideways = new Vector3(-MathF.Sin(angle), 0, MathF.Cos(angle));
        stage.Solid.AddLoft([.. spine], [.. radii], sides: 8, sideways,
            (along, up) =>
            {
                var bark = Bark * (0.8f + 0.2f * Noise(along * 30, up * 2));
                return Mix(bark, Moss, 0.75f * SmoothStep(0.2f, 0.9f, up));
            });

        for (float place = 1.8f; place < 3.85f; place += 1.05f / reach * 4)
        {
            float radius = thick * float.Lerp(0.95f, 0.5f, (place - 1.8f) / 2);
            AddSeat(stage, PointOnCurve(spine, place), radius, sideways, perches);
        }

        for (int i = 0; i < 3; i++)         // boughs that carry the roof
        {
            var root = PointOnCurve(spine, 2.3f + 0.55f * i);
            float direction = angle + stage.Between(-1.1f, 1.1f);
            var outward = root + OnCircle(direction, reach * 0.28f) - fork;
            outward.Y = 0;
            outward *= MathF.Min(1, 0.85f * spread / outward.Length());
            var tip = fork + outward;
            tip.Y += RoofHeight(spread, outward.Length()) - spread * stage.Between(0, 0.08f);
            stage.Solid.Tube(root, tip, thick * 0.38f, 0.03f, 5, Bark * 0.85f, caps: false);
        }
        HangingVine.Add(stage, PointOnCurve(spine, stage.Between(1.5f, 3.2f)), stage.Between(1.5f, 5), leafSize: 0.26f);
        AddBromeliad(stage, PointOnCurve(spine, stage.Between(1.3f, 2.6f)) + new Vector3(0, thick * 0.7f, 0));
    }

    /// <summary>
    /// Further down is what is left of older limbs, which died when the forest around them closed. Nothing grows on
    /// them that could get in the way of a long tail, so these are the best seats in the house.
    /// </summary>
    static void AddDeadLimb(Stage stage, Vector3 root, float angle, float reach, List<Perch> perches)
    {
        Vector3 At(float outward, float up) => root + OnCircle(angle, reach * outward, reach * up);
        Vector3[] spine = [At(0, 0), At(0.35f, 0.10f), At(0.7f, 0.12f), At(1, 0.24f)];
        Vector2[] radii = [new(0.24f), new(0.16f), new(0.11f), new(0.012f)];
        var sideways = new Vector3(-MathF.Sin(angle), 0, MathF.Cos(angle));
        stage.Solid.AddLoft(spine, radii, sides: 7, sideways,
            (along, _) => Bark * (0.9f + 0.5f * Noise(along * 25, reach)));
        var twig = spine[2] + OnCircle(angle + 0.5f, reach * 0.22f, -reach * 0.05f);
        stage.Solid.Tube(spine[2], twig, 0.07f, 0.01f, 5, Bark);
        int seats = (int)(reach * 0.78f / 0.95f);
        for (int i = 0; i < seats; i++)
        {
            float place = 0.75f + 2.1f * i / (seats - 1);
            AddSeat(stage, PointOnCurve(spine, place), float.Lerp(0.18f, 0.06f, place / 3), sideways, perches);
        }
    }

    /// <summary>On top of a limb. Some birds face us, some show their back, but always across the limb.</summary>
    static void AddSeat(Stage stage, Vector3 middle, float radius, Vector3 sideways, List<Perch> perches)
    {
        var facing = sideways * (stage.Rng.Next(2) == 0 ? 1 : -1);
        perches.Add(new Perch(middle + new Vector3(0, radius * 0.92f, 0), Vector3.UnitY, facing));
    }

    /// <summary>A plant that lives on trees without harming them. Its red heart is a pond for tadpoles.</summary>
    static void AddBromeliad(Stage stage, Vector3 at)
    {
        for (int i = 0; i < 13; i++)
        {
            float angle = i * 2.4f;
            var tip = at + OnCircle(angle, 0.34f, 0.42f - 0.02f * i);
            var across = OnCircle(angle + MathF.PI / 2, 0.045f);
            var color = i < 5 ? Hex(0xD2402C) : Hex(0x5F9A3A);
            stage.Solid.Tri(at - across, at + across, tip, color);
        }
    }

    /// <summary>In meters above the fork; lower toward the edge.</summary>
    /// <param name="outward">Meters from the middle.</param>
    static float RoofHeight(float spread, float outward)
    {
        float share = outward / (spread * 1.02f);
        return spread * (0.92f - 0.36f * share * share);
    }

    /// <summary>The umbrella: many flat heaps of leaves in a shallow dome.</summary>
    static void AddRoof(Stage stage, Vector3 fork, float spread)
    {
        const int heaps = 40;
        for (int i = 0; i < heaps; i++)
        {
            float share = (i + 0.5f) / heaps;
            float fromMiddle = MathF.Sqrt(share);
            float outward = spread * 1.02f * fromMiddle;
            var center = fork + OnCircle(i * 2.4f, outward, RoofHeight(spread, outward) + stage.Between(-0.5f, 0.5f));
            var radii = new Vector3(1, 0.50f, 1) * spread * stage.Between(0.15f, 0.25f);
            JungleTree.AddHeap(stage, center, radii, Leaves.Jitter(stage.Rng, 0.14f), leaves: 70, leafSize: 0.62f);
        }
    }
}
