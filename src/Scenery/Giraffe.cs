using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A giraffe on its way somewhere, for the distance. It is six props that belong together, like a jointed paper puppet:
/// a trunk, a neck that rocks at the shoulder, and four legs that swing from the hip. Each has one matrix, and the
/// matrices of the parts end with that of the whole. That is how all jointed models in games work.
/// </summary>
public static class Giraffe
{
    const float HipHeight = 2.5f;           // meters, for a grown one of nearly five meters
    const float StrideLength = 2.6f;        // for all four legs together
    const float SwingAngle = 0.33f;         // radians

    static readonly Vector3 Coat = Hex(0x8A5C34);
    static readonly Vector3 Patch = Hex(0x4E2C1A);
    static readonly Vector3 Pale = Hex(0xA8845C);

    /// <summary>It walks from one point to the other, and starts again when nobody can see it any more.</summary>
    /// <param name="ahead">Meters that it is ahead of the others on the same path.</param>
    /// <param name="speed">Meters per second.</param>
    /// <param name="size">1 is grown up.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, float ahead, float speed, float size = 1)
    {
        var way = (to - from) with { Y = 0 };
        float length = way.Length();
        var direction = way / length;
        float yaw = MathF.Atan2(direction.X, direction.Z);
        var ground = stage.Ground;

        float WayAt(float time) => (ahead + speed * time) % length;
        float StridesAt(float time) => (ahead + speed * time) / (StrideLength * size);

        Matrix4x4 WholeAt(float time)
        {
            var spot = from + direction * WayAt(time);
            return Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw)
                * Matrix4x4.CreateTranslation(spot with { Y = ground(spot.X, spot.Z) });
        }

        stage.Props.Add(new Prop(BuildTrunk(), WholeAt));

        // The neck is so heavy that it swings along: twice in every stride, forward whenever a pair of legs lands.
        var shoulder = new Vector3(0, 2.75f, 0.72f);
        stage.Props.Add(new Prop(BuildNeck(), time =>
        {
            float nod = 0.045f * MathF.Sin(StridesAt(time) * MathF.Tau * 2);
            return Matrix4x4.CreateRotationX(nod) * Matrix4x4.CreateTranslation(shoulder) * WholeAt(time);
        }));

        foreach (int side in new[] { -1, 1 })
        {
            foreach (int end in new[] { -1, 1 })
            {
                // Other animals move their legs crosswise. A giraffe moves both legs of one side almost together, or
                // it would step on its own feet.
                float phase = (side > 0 ? 0 : 0.5f) + (end > 0 ? 0.10f : 0);
                var hip = new Vector3(side * 0.24f, HipHeight, end * 0.70f);
                stage.Props.Add(new Prop(BuildLeg(isFront: end > 0), time =>
                {
                    float swing = SwingAngle * MathF.Sin((StridesAt(time) + phase) * MathF.Tau);
                    return Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateTranslation(hip) * WholeAt(time);
                }));
            }
        }
    }

    /// <summary>The back slopes: the shoulders stand far higher than the hips.</summary>
    static MeshBuilder BuildTrunk()
    {
        var mesh = new MeshBuilder();
        mesh.AddLoft(
            [new(0, 2.45f, -1.02f), new(0, 2.42f, -0.80f), new(0, 2.38f, -0.10f), new(0, 2.60f, 0.62f),
                new(0, 2.72f, 0.95f)],
            [new(0.10f, 0.12f), new(0.36f, 0.40f), new(0.42f, 0.50f), new(0.38f, 0.56f), new(0.12f, 0.20f)],
            sides: 10, Vector3.UnitX, CoatColor);
        mesh.Tube(new(0, 2.55f, -1.00f), new(0, 1.75f, -1.12f), 0.035f, 0.02f, 4, Coat);
        mesh.Tube(new(0, 1.75f, -1.12f), new(0, 1.40f, -1.12f), 0.02f, 0.07f, 4, Patch);
        return mesh;
    }

    /// <summary>Around the shoulder. No more bones in it than in ours: seven.</summary>
    static MeshBuilder BuildNeck()
    {
        var mesh = new MeshBuilder();
        mesh.AddLoft(
            [new(0, -0.30f, -0.05f), new(0, 0.35f, 0.32f), new(0, 1.10f, 0.72f), new(0, 1.80f, 1.02f)],
            [new(0.30f, 0.42f), new(0.20f, 0.27f), new(0.13f, 0.17f), new(0.10f, 0.12f)],
            sides: 9, Vector3.UnitX, CoatColor);
        mesh.AddLoft(
            [new(0, 1.84f, 0.86f), new(0, 1.90f, 1.05f), new(0, 1.76f, 1.32f), new(0, 1.62f, 1.55f)],
            [new(0.06f, 0.06f), new(0.13f, 0.15f), new(0.09f, 0.10f), new(0.06f, 0.05f)],
            sides: 8, Vector3.UnitX, (_, _) => Coat);
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Tube(new(side * 0.06f, 1.98f, 0.98f), new(side * 0.07f, 2.18f, 0.93f), 0.025f, 0.035f, 5, Patch);
            mesh.Tri(new(side * 0.10f, 1.96f, 0.90f), new(side * 0.34f, 2.02f, 0.86f), new(side * 0.12f, 1.86f, 0.90f),
                Coat);
        }
        return mesh;
    }

    static MeshBuilder BuildLeg(bool isFront)
    {
        var mesh = new MeshBuilder();
        float kneeBack = isFront ? 0 : -0.10f;
        mesh.AddLoft(
            [
                new(0, 0.20f, 0), new(0, -0.45f, 0.03f), new(0, -1.25f, kneeBack), new(0, -2.25f, 0),
                new(0, -HipHeight, 0.04f),
            ],
            [new(0.13f, 0.30f), new(0.13f, 0.20f), new(0.075f, 0.085f), new(0.055f, 0.055f), new(0.08f, 0.09f)],
            sides: 7, Vector3.UnitX, (along, _) => along > 0.55f ? Pale : Coat);
        return mesh;
    }

    static Vector3 CoatColor(float along, float up)
    {
        float patches = MathF.Sin(along * 31) * MathF.Sin(up * 5 + along * 9);
        return patches > 0.1f ? Patch : up < -0.75f ? Pale : Coat;
    }
}
