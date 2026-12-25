using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// A sheep, freshly shorn. How it moves is in <see cref="FourLegged"/>; this is what it looks like, and how it chews.
/// </summary>
public sealed class Sheep : FourLegged
{
    const float HeadSize = 1.32f;

    static readonly Vector3 Skin = Hex(0xE6D6C4);
    static readonly Vector3 PinkSkin = Hex(0xE0BFAE);
    static readonly Vector3 DarkFace = Hex(0x322D2D);
    static readonly Vector3 Muzzle = Hex(0xBFAE9E);
    static readonly Vector3 Hoof = Hex(0x1C1918);
    static readonly Vector3 Amber = Hex(0xD9A23C);
    static readonly Vector3 Pupil = Hex(0x0E0C0B);

    /// <summary>
    /// Half the width and half the height of the body at the seven points of its spine, tail to head.
    /// </summary>
    static readonly Vector2[] Girth =
    [
        new(0.020f, 0.020f), new(0.125f, 0.135f), new(0.175f, 0.190f), new(0.205f, 0.220f),
        new(0.170f, 0.210f), new(0.108f, 0.135f), new(0.078f, 0.082f),
    ];

    public Sheep() => Pose = SheepPose.Walk;

    /// <summary>Radians through one round of the jaw.</summary>
    public float ChewPhase { get; set; }

    /// <summary>0 keeps its mouth still, 1 chews.</summary>
    public float Chewing { get; set; }

    protected override Bones Legs => new(Thigh: 0.25f, Shin: 0.235f, UpperArm: 0.235f, Forearm: 0.255f);
    protected override (PrintShape Shape, float Size) PawPrint => (PrintShape.Hoof, 0.115f);

    // ---- Body ---------------------------------------------------------------------------------------------

    /// <summary>
    /// A point on the skin, or above it: the body as a formula, so that a jumper can be knitted to measure.
    /// </summary>
    /// <param name="along">0 at the tail, 1 in the middle of the head.</param>
    /// <param name="angle">Radians: 0 is its left side, a quarter turn the back, three quarters the belly.</param>
    /// <param name="above">How far from the skin.</param>
    public Vector3 OnSkin(float along, float angle, float above = 0)
    {
        var spine = BodySpine();
        float place = Math.Clamp(along, 0, 1) * (spine.Length - 1);
        var direction = Vector3.Normalize(PointOnCurve(spine, place + 0.1f) - PointOnCurve(spine, place - 0.1f));
        var up = Vector3.Cross(direction, Vector3.UnitX);
        int point = Math.Min((int)place, Girth.Length - 2);
        var girth = Vector2.Lerp(Girth[point], Girth[point + 1], SmoothStep(0, 1, place - point)) + new Vector2(above);
        return PointOnCurve(spine, place)
            + Vector3.UnitX * (MathF.Cos(angle) * girth.X)
            + up * (MathF.Sin(angle) * girth.Y);
    }

    protected override void AddBody(MeshBuilder mesh) =>
        mesh.AddSurface(columns: 30, rows: 20, (u, v) => OnSkin(u, v * MathF.Tau), (along, around, _) =>
        {
            float up = MathF.Sin(around * MathF.Tau);
            // The shears leave stripes, and nobody ever gets the last bit right.
            float stripes = 0.94f + 0.06f * MathF.Sin(along * 95 + up * 3);
            var skin = Mix(PinkSkin, Skin, 0.5f + 0.5f * up) * stripes;
            return Mix(skin, DarkFace, SmoothStep(0.86f, 0.93f, along));
        });

    protected override void AddTail(MeshBuilder mesh)
    {
        const int joints = 4;
        const float thickness = 0.034f;
        Vector2[] radii = [new(thickness), new(thickness), new(thickness * 0.8f), new(0.012f)];
        mesh.AddLoft(TailSpine(joints, jointLength: 0.055f, thickness), radii, sides: 7, Vector3.UnitX, (_, _) => Skin);
    }

    /// <summary>The front legs wear the sleeves. Those were knitted separately, and sewn on.</summary>
    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        Vector2[] radii = isFront
            ? [new(0.040f, 0.050f), new(0.074f, 0.088f), new(0.058f, 0.060f), new(0.030f, 0.032f),
                new(0.027f, 0.028f), new(0.036f, 0.034f), new(0.030f, 0.022f)]
            : [new(0.050f, 0.060f), new(0.080f, 0.115f), new(0.050f, 0.062f), new(0.026f, 0.030f),
                new(0.027f, 0.028f), new(0.036f, 0.034f), new(0.030f, 0.022f)];
        mesh.AddLoft(spine, radii, sides: 9, Vector3.UnitX, (along, _) =>
            along > 0.84f ? Hoof
            : isFront && along < 0.50f ? Sleeve(along)
            : along > (isFront ? 0.50f : 0.36f) ? DarkFace
            : Skin);
    }

    static Vector3 Sleeve(float along) =>
        along > 0.44f ? Jumper.Red
        : along > 0.36f ? Jumper.Blue
        : along > 0.30f ? Jumper.White
        : along > 0.26f ? Jumper.Red
        : along > 0.20f ? Jumper.White
        : Jumper.Blue;

    // ---- Head ---------------------------------------------------------------------------------------------

    protected override void AddHead(MeshBuilder mesh) =>
        mesh.At(Matrix4x4.CreateScale(HeadSize), () => AddWholeHead(mesh));

    void AddWholeHead(MeshBuilder mesh)
    {
        mesh.AddLoft(
            [new(0, 0.010f, -0.095f), new(0, 0.030f, -0.045f), new(0, 0.026f, 0.035f), new(0, -0.004f, 0.120f),
                new(0, -0.022f, 0.190f), new(0, -0.028f, 0.222f)],
            [new(0.020f, 0.020f), new(0.072f, 0.074f), new(0.076f, 0.076f), new(0.054f, 0.050f),
                new(0.045f, 0.034f), new(0.018f, 0.014f)],
            sides: 14, Vector3.UnitX, (along, _) => Mix(DarkFace, Muzzle, SmoothStep(0.70f, 0.84f, along)));
        AddJaw(mesh);
        // The one place where they stopped shearing.
        mesh.Ball(new(0, 0.098f, 0.000f), new(0.052f, 0.032f, 0.058f), detail: 2, Hex(0xF0E8DA));
        mesh.Ball(new(0, 0.090f, 0.045f), new(0.036f, 0.026f, 0.034f), detail: 2, Hex(0xF0E8DA));
        foreach (int side in new[] { -1, 1 })
        {
            AddEye(mesh, side);
            AddEar(mesh, side);
            mesh.Ball(new(side * 0.017f, -0.014f, 0.212f), new(0.0065f, 0.004f, 0.008f), detail: 1, Pupil);
        }
    }

    /// <summary>
    /// Sheep do not chew up and down. The lower jaw goes around: down, to the side, up, and back across.
    /// </summary>
    void AddJaw(MeshBuilder mesh)
    {
        float aside = 0.022f * MathF.Sin(ChewPhase) * Chewing;
        float down = 0.009f * (1 - MathF.Cos(ChewPhase)) * Chewing;
        var chin = new Vector3(aside, -down, 0);
        mesh.AddLoft(
            [new(0, -0.035f, 0.030f), new Vector3(0, -0.052f, 0.105f) + chin * 0.5f,
                new Vector3(0, -0.056f, 0.170f) + chin, new Vector3(0, -0.050f, 0.205f) + chin],
            [new(0.035f, 0.030f), new(0.036f, 0.022f), new(0.033f, 0.018f), new(0.010f, 0.007f)],
            sides: 10, Vector3.UnitX, (along, _) => Mix(DarkFace, Muzzle * 0.92f, SmoothStep(0.35f, 0.65f, along)));
    }

    /// <summary>
    /// The pupil of a sheep is a bar that lies level. It sees the whole horizon, and is surprised by none of it.
    /// </summary>
    void AddEye(MeshBuilder mesh, int side)
    {
        float open = MathF.Max(Pose.EyesOpen, 0.08f);
        var middle = new Vector3(side * 0.061f, 0.040f, 0.062f);
        mesh.Ball(middle, new(0.016f, 0.021f * open, 0.024f), detail: 2, Amber);
        mesh.Ball(middle + new Vector3(side * 0.010f, 0, 0.004f), new(0.0085f, 0.0075f * open, 0.016f), detail: 1,
            Pupil);
        mesh.Ball(middle + new Vector3(side * 0.015f, 0.009f, 0.012f), new(0.004f), detail: 0, Vector3.One);
    }

    static void AddEar(MeshBuilder mesh, int side)
    {
        var root = new Vector3(side * 0.055f, 0.050f, -0.030f);
        mesh.AddLoft(
            [root, root + new Vector3(side * 0.040f, 0.004f, -0.008f),
                root + new Vector3(side * 0.085f, -0.012f, -0.012f),
                root + new Vector3(side * 0.125f, -0.040f, -0.012f)],
            [new(0.014f, 0.012f), new(0.031f, 0.011f), new(0.027f, 0.009f), new(0.006f, 0.004f)],
            sides: 8, Vector3.UnitY, (_, _) => DarkFace * 1.15f);
    }
}
