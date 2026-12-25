using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// What a tanuki cannot hide, whatever it has turned into: four dark paws, a bushy tail, and its face. The tail has
/// rings because it always has them in pictures; in the zoo one finds out that the real one is plain.
/// </summary>
public abstract class TanukiShape : FourLegged
{
    protected static readonly Vector3 Fur = Hex(0x9A7C58);
    protected static readonly Vector3 DarkFur = Hex(0x5C4838);
    protected static readonly Vector3 PaleFur = Hex(0xD8C4A0);
    protected static readonly Vector3 Black = Hex(0x2B2420);
    static readonly Vector3 EyeWhite = Hex(0xFFF6E0);

    /// <summary>How much of the tail is in sight: 0 is tucked in completely, 1 is a tail to be proud of.</summary>
    public float TailOut { get; set; } = 1;

    protected override Bones Legs => new(Thigh: 0.21f, Shin: 0.19f, UpperArm: 0.19f, Forearm: 0.21f);
    protected override (PrintShape Shape, float Size) PawPrint => (PrintShape.Dog, 0.130f);

    protected override void AddTail(MeshBuilder mesh)
    {
        const int joints = 8;
        const int rings = 5;
        float[] thickness = [0.04f, 0.085f, 0.115f, 0.13f, 0.13f, 0.115f, 0.08f, 0.012f];
        float size = MathF.Max(TailOut, 0.05f);
        Vector2[] radii = [.. thickness.Select(radius => new Vector2(radius * MathF.Sqrt(size)))];
        var spine = TailSpine(joints, jointLength: 0.115f * size, thickness: 0.10f * size);
        mesh.AddLoft(spine, radii, sides: 11, Vector3.UnitX, (along, _) =>
            Mix(PaleFur, DarkFur, SmoothStep(-0.25f, 0.25f, MathF.Sin((along * rings - 0.35f) * MathF.Tau))));
    }

    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        Vector2[] radii =
        [
            new(0.02f, 0.02f), new(0.062f, 0.075f), new(0.050f, 0.056f), new(0.038f, 0.040f),
            new(0.040f, 0.038f), new(0.050f, 0.036f), new(0.018f, 0.012f),
        ];
        mesh.AddLoft(spine, radii, sides: 9, Vector3.UnitX, (_, _) => Black);
    }

    // ---- Head ---------------------------------------------------------------------------------------------

    /// <summary>
    /// The mask makes the face: dark around the eyes, pale above and below. Without the cheeks it would be a raccoon,
    /// which is another animal altogether, and it does not like the comparison.
    /// </summary>
    protected void AddFace(MeshBuilder mesh)
    {
        mesh.AddLoft(
            [new(0, 0, -0.12f), new(0, 0.005f, -0.07f), new(0, 0.005f, 0.01f), new(0, -0.012f, 0.085f),
                new(0, -0.034f, 0.135f), new(0, -0.040f, 0.178f)],
            [new(0.03f, 0.03f), new(0.135f, 0.112f), new(0.158f, 0.122f), new(0.105f, 0.086f),
                new(0.050f, 0.042f), new(0.022f, 0.020f)],
            sides: 16, Vector3.UnitX,
            (along, up) => along > 0.74f || up > 0.55f || along < 0.45f && up < 0 ? PaleFur : Fur);
        mesh.Ball(new(0, -0.026f, 0.180f), new(0.026f, 0.020f, 0.018f), detail: 1, Black);
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Ball(new(side * 0.068f, 0.004f, 0.078f), new(0.056f, 0.042f, 0.034f), detail: 2, Black);
            AddEye(mesh, new(side * 0.058f, 0.018f, 0.104f), size: 0.024f);
            mesh.Ball(new(side * 0.112f, 0.112f, -0.018f), new(0.052f, 0.055f, 0.022f), detail: 1, Black);
            mesh.Ball(new(side * 0.110f, 0.108f, -0.002f), new(0.032f, 0.034f, 0.016f), detail: 1, PaleFur);
        }
    }

    protected void AddEye(MeshBuilder mesh, Vector3 at, float size)
    {
        float open = MathF.Max(Pose.EyesOpen, 0.06f);
        mesh.Glow = 0.25f;
        mesh.Ball(at, new(size, size * open, size * 0.7f), detail: 2, EyeWhite);
        mesh.Glow = 0;
        mesh.Ball(at + new Vector3(0, 0, size * 0.45f), new(size * 0.55f, size * 0.62f * open, size * 0.5f), detail: 1,
            Black);
    }
}
