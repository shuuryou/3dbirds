using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>A ginger cat. How it moves is in <see cref="FourLegged"/>; this is what it looks like.</summary>
public sealed class Cat : FourLegged
{
    static readonly Vector3 Ginger = Hex(0xCB7A33);
    static readonly Vector3 Stripe = Hex(0x99501C);
    static readonly Vector3 Cream = Hex(0xF3E6D2);
    static readonly Vector3 Pink = Hex(0xD98C86);
    static readonly Vector3 EyeColor = Hex(0xB9C24A);
    static readonly Vector3 Pupil = Hex(0x14120F);

    public Cat() => Pose = CatPose.Walk;

    protected override Bones Legs => new(Thigh: 0.24f, Shin: 0.21f, UpperArm: 0.21f, Forearm: 0.23f);
    protected override (PrintShape Shape, float Size) PawPrint => (PrintShape.Cat, 0.125f);

    // ---- Body ---------------------------------------------------------------------------------------------

    protected override void AddBody(MeshBuilder mesh)
    {
        Vector2[] radii =
        [
            new(0.015f, 0.015f), new(0.085f, 0.095f), new(0.110f, 0.130f),
            new(0.112f, 0.128f), new(0.098f, 0.135f), new(0.074f, 0.088f), new(0.055f, 0.055f),
        ];
        mesh.AddLoft(BodySpine(), radii, sides: 16, Vector3.UnitX, (along, up) =>
        {
            bool isBelly = up < (along > 0.7f ? -0.15f : -0.75f);       // and the bib under its chin
            return isBelly ? Cream : Tabby(along * 9, up);
        });
    }

    /// <summary>Ginger with darker bands that run down from the back and fade on the flanks.</summary>
    static Vector3 Tabby(float bands, float up)
    {
        float band = SmoothStep(0.15f, 0.7f, MathF.Sin(bands * MathF.Tau));
        float strength = band * SmoothStep(-0.6f, 0.4f, up);
        return Mix(Ginger, Stripe, strength);
    }

    protected override void AddTail(MeshBuilder mesh)
    {
        const int joints = 7;
        const float thickness = 0.034f;
        var radii = new Vector2[joints];
        for (int i = 0; i < joints; i++)
            radii[i] = new Vector2(i == joints - 1 ? 0.010f : thickness * (1 - 0.05f * i));
        mesh.AddLoft(TailSpine(joints, jointLength: 0.105f, thickness), radii, sides: 8, Vector3.UnitX,
            (along, up) => along > 0.88f ? Cream : Tabby(along * 6, MathF.Max(up, 0.2f)));
    }

    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        Vector2[] radii = isFront
            ? [new(0.012f, 0.018f), new(0.046f, 0.070f), new(0.035f, 0.040f), new(0.027f, 0.028f),
                new(0.027f, 0.027f), new(0.033f, 0.028f), new(0.012f, 0.010f)]
            : [new(0.015f, 0.020f), new(0.060f, 0.098f), new(0.045f, 0.058f), new(0.025f, 0.028f),
                new(0.028f, 0.028f), new(0.034f, 0.028f), new(0.012f, 0.010f)];
        mesh.AddLoft(spine, radii, sides: 9, Vector3.UnitX,
            (along, up) => along > 0.62f ? Cream : Tabby(along * 5, up * 0.6f));
    }

    // ---- Head ---------------------------------------------------------------------------------------------

    protected override void AddHead(MeshBuilder mesh)
    {
        mesh.AddLoft(
            [new(0, 0, -0.105f), new(0, 0.010f, -0.07f), new(0, 0.012f, 0.0f), new(0, 0, 0.065f),
                new(0, -0.024f, 0.105f), new(0, -0.030f, 0.128f)],
            [new(0.02f, 0.02f), new(0.080f, 0.072f), new(0.104f, 0.090f), new(0.082f, 0.070f),
                new(0.044f, 0.036f), new(0.012f, 0.010f)],
            sides: 14, Vector3.UnitX,
            (along, up) => along > 0.62f && up < 0.35f || along > 0.3f && up < -0.6f ? Cream : Tabby(along * 4, up));
        mesh.Ball(new(0, -0.014f, 0.128f), new(0.014f, 0.010f, 0.010f), detail: 1, Pink);
        foreach (int side in new[] { -1, 1 })
        {
            AddEye(mesh, side);
            AddEar(mesh, side);
        }
    }

    void AddEye(MeshBuilder mesh, int side)
    {
        float open = MathF.Max(Pose.EyesOpen, 0.08f);
        var middle = new Vector3(side * 0.044f, 0.018f, 0.092f);
        mesh.Ball(middle, new(0.029f, 0.027f * open, 0.018f), detail: 1, EyeColor);
        mesh.Ball(middle + new Vector3(side * 0.003f, 0, 0.011f), new(0.013f, 0.023f * open, 0.010f), detail: 1, Pupil);
    }

    /// <summary>A pyramid without a front: ginger behind, pink inside.</summary>
    void AddEar(MeshBuilder mesh, int side)
    {
        var fold = Matrix4x4.CreateRotationX(-0.15f - 1.1f * Pose.EarsBack)
            * Matrix4x4.CreateRotationZ(-side * (0.28f + 0.5f * Pose.EarsBack))
            * Matrix4x4.CreateTranslation(side * 0.062f, 0.072f, -0.005f);
        mesh.At(fold, () =>
        {
            var inner = new Vector3(-0.036f, -0.01f, 0.012f);
            var outer = new Vector3(0.036f, -0.01f, 0.012f);
            var rear = new Vector3(0, -0.01f, -0.028f);
            var tip = new Vector3(0, 0.098f, 0);
            mesh.Tri(inner, rear, tip, Ginger, Ginger, Stripe);
            mesh.Tri(rear, outer, tip, Ginger, Ginger, Stripe);
            mesh.Tri(inner * 0.92f, outer * 0.92f, tip * 0.92f, Pink, Pink, Ginger);
        });
    }
}
