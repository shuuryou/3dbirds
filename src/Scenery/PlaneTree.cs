using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The plane tree of southern squares and German river banks, cut back every winter to the same places, until it
/// looks like a candelabra with fists. In early spring the first thin shoots stand on the knuckles.
/// </summary>
public static class PlaneTree
{
    /// <summary>The bark comes off in flakes, which leaves a pattern like army trousers.</summary>
    static readonly Vector3[] Bark = [Hex(0x8E8A70), Hex(0xB9B294), Hex(0x6E6F58), Hex(0xA39E80)];
    static readonly Vector3 Knuckle = Hex(0x5F5646);
    static readonly Vector3 Shoot = Hex(0x7C7A4A);

    /// <param name="height">Meters, up to the fists.</param>
    /// <param name="arms">How many limbs the candelabra has.</param>
    public static void Add(Stage stage, Vector3 at, float height, int arms, List<Perch>? perches)
    {
        float fork = height * 0.48f;
        AddLimb(stage, [at - new Vector3(0, 0.2f, 0), at + new Vector3(0.05f, fork * 0.5f, 0), at + Up(fork)],
            thick: height * 0.052f, thin: height * 0.046f);

        float turn = stage.Between(0, MathF.Tau);
        for (int i = 0; i < arms; i++)
        {
            float angle = turn + i * MathF.Tau / arms + stage.Between(-0.2f, 0.2f);
            float reach = height * stage.Between(0.30f, 0.40f);
            float rise = height * stage.Between(0.90f, 1.06f);
            var elbow = at + OnCircle(angle, reach * 0.85f, fork * 1.22f);
            var fist = at + OnCircle(angle, reach, rise);
            AddLimb(stage, [at + Up(fork * 0.94f), elbow, fist], height * 0.036f, height * 0.020f);
            AddFist(stage, fist, height * 0.055f, perches);

            // A side arm halfway, so that it is a tree and not a fork.
            var root = Vector3.Lerp(elbow, fist, 0.35f);
            var smallFist = root + OnCircle(angle + stage.Between(0.7f, 1.4f), reach * 0.55f, height * 0.17f);
            AddLimb(stage, [root, Vector3.Lerp(root, smallFist, 0.5f) - Up(0.08f), smallFist],
                height * 0.020f, height * 0.014f);
            AddFist(stage, smallFist, height * 0.040f, perches);
            perches?.Add(new Perch(elbow + Up(height * 0.034f), Vector3.UnitY));
        }
        var crown = new Vector3(height * 0.42f, height * 0.34f, height * 0.42f);
        stage.Obstacles.Add(new Obstacle(at + Up(height * 0.85f), crown));
    }

    static Vector3 Up(float meters) => new(0, meters, 0);

    /// <summary>A bent limb in short pieces, each with its own patch of bark on every side.</summary>
    static void AddLimb(Stage stage, Vector3[] bends, float thick, float thin)
    {
        const int pieces = 7;
        const int sides = 8;
        var mesh = stage.Solid;

        float Place(int piece) => piece * (bends.Length - 1f) / pieces;
        Vector3 Axis(int piece) => Vector3.Normalize(
            PointOnCurve(bends, Place(piece) + 0.1f) - PointOnCurve(bends, Place(piece) - 0.1f));

        // Every ring takes over the sideways direction of the one before, minus what now points along the limb.
        // If each chose its own, the bark between two of them would be wrung like a wet towel.
        var sideways = new Vector3[pieces + 1];
        var toward = MathF.Abs(Axis(0).Y) > 0.8f ? Vector3.UnitX : Vector3.UnitY;
        sideways[0] = Vector3.Normalize(Vector3.Cross(Axis(0), toward));
        for (int piece = 1; piece <= pieces; piece++)
        {
            var before = sideways[piece - 1];
            sideways[piece] = Vector3.Normalize(before - Axis(piece) * Vector3.Dot(before, Axis(piece)));
        }

        Vector3 Skin(int piece, int side)
        {
            var across = sideways[piece];
            var around = Vector3.Cross(Axis(piece), across);
            float angle = side * MathF.Tau / sides;
            float radius = float.Lerp(thick, thin, piece / (float)pieces);
            return PointOnCurve(bends, Place(piece)) + (across * MathF.Cos(angle) + around * MathF.Sin(angle)) * radius;
        }

        for (int piece = 0; piece < pieces; piece++)
        {
            for (int side = 0; side < sides; side++)
            {
                var patch = Bark[stage.Rng.Next(Bark.Length)].Jitter(stage.Rng, 0.08f);
                mesh.Quad(Skin(piece, side), Skin(piece, side + 1), Skin(piece + 1, side + 1), Skin(piece + 1, side),
                    patch);
            }
        }
    }

    static void AddFist(Stage stage, Vector3 at, float radius, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.Blob(at, new Vector3(radius, radius * 0.9f, radius), detail: 1, lumpiness: 0.3f, stage.Rng.Next(),
            _ => Knuckle.Jitter(stage.Rng, 0.15f));
        for (int i = 0; i < 9; i++)
        {
            var direction = Vector3.Normalize(OnCircle(stage.Between(0, MathF.Tau), stage.Between(0.1f, 0.9f), y: 1));
            var root = at + direction * radius * 0.8f;
            mesh.Sway = 0.25f;
            mesh.Tube(root, root + direction * stage.Between(0.3f, 0.8f), 0.013f, 0.004f, 3,
                Shoot.Jitter(stage.Rng, 0.2f), caps: false);
        }
        mesh.Sway = 0;
        perches?.Add(new Perch(at + new Vector3(0, radius * 0.95f, radius * 0.2f), Vector3.UnitY));
    }
}
