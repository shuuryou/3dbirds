using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// A red fox in its winter coat. The bones are those of a <see cref="FourLegged"/>, only longer; the rest is fur, and a
/// third of the fur is tail.
/// </summary>
public sealed class Fox : FourLegged
{
    static readonly Vector3 Red = Hex(0xD9702A);
    static readonly Vector3 DarkRed = Hex(0xA94A1A);
    static readonly Vector3 White = Hex(0xF6EFE6);
    static readonly Vector3 Black = Hex(0x2A2220);
    static readonly Vector3 Amber = Hex(0xE0A030);
    static readonly Vector3 Snow = Hex(0xF4F8FF);

    const float HeadSize = 1.16f;

    public Fox() => Pose = FoxPose.Trot;

    protected override Bones Legs => new(Thigh: 0.27f, Shin: 0.25f, UpperArm: 0.24f, Forearm: 0.27f);
    protected override (PrintShape Shape, float Size) PawPrint => (PrintShape.Dog, 0.155f);

    /// <summary>Foxes trot: the hind paw on one side goes together with the front paw on the other.</summary>
    protected override float FrontPawDelay => 0.5f;

    /// <summary>How much of the last dive is still on its face, 0..1.</summary>
    public float SnowOnFace { get; set; }

    // ---- Body ---------------------------------------------------------------------------------------------

    protected override void AddBody(MeshBuilder mesh)
    {
        Vector2[] radii =
        [
            new(0.015f, 0.015f), new(0.076f, 0.088f), new(0.098f, 0.118f),
            new(0.098f, 0.120f), new(0.112f, 0.150f), new(0.100f, 0.108f), new(0.055f, 0.055f),
        ];
        mesh.AddLoft(BodySpine(), radii, sides: 16, Vector3.UnitX, (along, up) =>
        {
            bool isBelly = up < (along > 0.62f ? -0.25f : -0.80f);      // and the white shirt front
            return isBelly ? White : Mix(Red, DarkRed, SmoothStep(0.35f, 1, up) * 0.8f);
        });
    }

    protected override void AddTail(MeshBuilder mesh)
    {
        float[] thickness = [0.030f, 0.050f, 0.082f, 0.102f, 0.108f, 0.098f, 0.068f, 0.012f];
        Vector2[] radii = [.. thickness.Select(radius => new Vector2(radius))];
        var spine = TailSpine(joints: thickness.Length, jointLength: 0.112f, thickness: 0.085f);
        mesh.AddLoft(spine, radii, sides: 12, Vector3.UnitX, (along, up) =>
            along > 0.80f ? White
            : Mix(Red, DarkRed, SmoothStep(0.45f, 0.78f, along) * 0.8f + 0.3f * SmoothStep(0.3f, 1, up)));
    }

    /// <summary>Black stockings, as every fox wears them.</summary>
    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        Vector2[] radii = isFront
            ? [new(0.012f, 0.018f), new(0.050f, 0.074f), new(0.034f, 0.040f), new(0.024f, 0.026f),
                new(0.024f, 0.024f), new(0.031f, 0.026f), new(0.012f, 0.010f)]
            : [new(0.015f, 0.020f), new(0.060f, 0.100f), new(0.042f, 0.054f), new(0.023f, 0.026f),
                new(0.025f, 0.025f), new(0.031f, 0.026f), new(0.012f, 0.010f)];
        mesh.AddLoft(spine, radii, sides: 9, Vector3.UnitX,
            (along, _) => Mix(Red, Black, SmoothStep(0.36f, 0.50f, along)));
    }

    // ---- Head ---------------------------------------------------------------------------------------------

    protected override void AddHead(MeshBuilder mesh) =>
        mesh.At(Matrix4x4.CreateScale(HeadSize), () => AddSkull(mesh));

    void AddSkull(MeshBuilder mesh)
    {
        // Broad between the ears, with cheeks of loose fur, and then suddenly a narrow muzzle.
        Vector3[] spine =
        [
            new(0, 0, -0.110f), new(0, 0.008f, -0.070f), new(0, 0.008f, 0.000f), new(0, -0.006f, 0.060f),
            new(0, -0.026f, 0.115f), new(0, -0.034f, 0.180f), new(0, -0.036f, 0.215f),
        ];
        Vector2[] radii =
        [
            new(0.02f, 0.02f), new(0.092f, 0.078f), new(0.116f, 0.090f), new(0.078f, 0.064f),
            new(0.040f, 0.038f), new(0.026f, 0.025f), new(0.010f, 0.010f),
        ];
        mesh.AddLoft(spine, radii, sides: 14, Vector3.UnitX, (along, up) =>
        {
            bool isCheek = up < (along > 0.5f ? 0.05f : -0.25f);
            return isCheek ? White : Mix(Red, DarkRed, 0.35f * SmoothStep(0.5f, 1, up));
        });
        mesh.Ball(new(0, -0.030f, 0.215f), new(0.019f, 0.016f, 0.016f), detail: 1, Black);
        foreach (int side in new[] { -1, 1 })
        {
            AddEye(mesh, side);
            AddEar(mesh, side);
        }
        AddSnow(mesh);
    }

    void AddEye(MeshBuilder mesh, int side)
    {
        float open = MathF.Max(Pose.EyesOpen, 0.08f);
        var middle = new Vector3(side * 0.058f, 0.026f, 0.066f);
        mesh.Ball(middle, new(0.022f, 0.022f * open, 0.021f), detail: 1, Amber);
        mesh.Ball(middle + new Vector3(side * 0.005f, 0, 0.007f), new(0.015f, 0.018f * open, 0.017f), detail: 1, Black);
    }

    /// <summary>Large, and black behind: the instrument with which it hears a vole think.</summary>
    void AddEar(MeshBuilder mesh, int side)
    {
        var fold = Matrix4x4.CreateRotationX(-0.10f - 1.1f * Pose.EarsBack)
            * Matrix4x4.CreateRotationZ(-side * (0.24f + 0.4f * MathF.Max(Pose.EarsBack, 0)))
            * Matrix4x4.CreateTranslation(side * 0.066f, 0.070f, -0.020f);
        mesh.At(fold, () =>
        {
            var inner = new Vector3(-0.046f, -0.012f, 0.014f);
            var outer = new Vector3(0.046f, -0.012f, 0.014f);
            var rear = new Vector3(0, -0.012f, -0.034f);
            var tip = new Vector3(0, 0.140f, 0);
            mesh.Tri(inner, rear, tip, DarkRed, DarkRed, Black);
            mesh.Tri(rear, outer, tip, DarkRed, DarkRed, Black);
            mesh.Tri(inner * 0.92f, outer * 0.92f, tip * 0.92f, White, White, Black);
        });
    }

    /// <summary>
    /// A cap of snow on the muzzle and the forehead. It is always there, because a flexible mesh may not gain or lose
    /// triangles; without snow it is simply so small that it sits inside the head.
    /// </summary>
    void AddSnow(MeshBuilder mesh)
    {
        float size = SmoothStep(0, 1, SnowOnFace);
        var hidden = new Vector3(0, -0.02f, 0.04f);
        void AddLump(Vector3 middle, Vector3 radii) =>
            mesh.Ball(Vector3.Lerp(hidden, middle, size), radii * MathF.Max(size, 0.02f), detail: 1, Snow);

        AddLump(new(0, -0.012f, 0.165f), new(0.036f, 0.036f, 0.062f));
        AddLump(new(0.006f, 0.012f, 0.110f), new(0.044f, 0.034f, 0.045f));
        AddLump(new(-0.012f, 0.088f, 0.025f), new(0.058f, 0.030f, 0.046f));
        AddLump(new(0.030f, 0.078f, 0.048f), new(0.036f, 0.026f, 0.032f));
        AddLump(new(0.004f, -0.020f, 0.222f), new(0.030f, 0.028f, 0.026f));
        AddLump(new(0.105f, -0.020f, 0.020f), new(0.024f, 0.030f, 0.036f));
        AddLump(new(-0.108f, -0.010f, 0.010f), new(0.024f, 0.034f, 0.034f));
    }
}
