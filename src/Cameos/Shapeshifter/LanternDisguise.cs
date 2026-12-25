using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// A stone lantern. That is all. Built with the same code as the real ones in the garden, but the light box is not
/// empty, and when it thinks that nobody is looking it stands up.
/// </summary>
public sealed class LanternDisguise : TanukiShape
{
    /// <summary>Of the hips when the stone rests on the ground.</summary>
    public const float LowestHip = 0.13f;

    const float LightBox = StoneLantern.FootHeight + 0.30f;     // the middle of it, above the foot of the lantern

    public LanternDisguise() => Pose = TanukiPose.StoneCold;

    /// <summary>How far the stone is off the ground.</summary>
    float Lift => Pose.HipHeight - LowestHip;

    /// <summary>
    /// For dumplings: how far an arm reaches out of the window, 0..1, and to where, in animal units.
    /// </summary>
    public float ArmReach { get; set; }
    public Vector3 ArmGoal { get; set; }

    /// <summary>The window, from which the arm comes and into which the dumplings go.</summary>
    public Vector3 Mouth
    {
        get
        {
            var towardGoal = ArmGoal with { Y = 0 } + new Vector3(0, 0, 1e-3f);       // never quite zero
            return new Vector3(0, Lift + LightBox - 0.04f, 0) + Vector3.Normalize(towardGoal) * 0.16f;
        }
    }

    public Vector3 Hand => Vector3.Lerp(Mouth, ArmGoal, ArmReach);

    /// <summary>A place on the cap, for a bird, or for a leaf.</summary>
    public Vector3 OnCap(float alongBody) =>
        new(0, Lift + StoneLantern.FootHeight + StoneLantern.CapHeight(MathF.Abs(alongBody)), alongBody);

    // Four paws while it sneaks. When it sits down, the stone leaves a print as well, and nobody can explain that one.
    const float StoneWidth = 0.72f;
    const int Stone = 4;

    public override int SoleCount => 5;

    public override (PrintShape Shape, Vector3 Place, float Size) Sole(int number) => number == Stone
        ? (PrintShape.Lantern, new Vector3(0, Lift, 0), StoneWidth)
        : base.Sole(number);

    protected override void AddBody(MeshBuilder mesh)
    {
        mesh.At(Matrix4x4.CreateTranslation(0, Lift, 0), () =>
        {
            StoneLantern.AddFoot(mesh);
            // Real ones have a dark core and a jewel on top. This one has a face, and a leaf.
            mesh.At(Matrix4x4.CreateTranslation(0, StoneLantern.FootHeight, 0),
                () => StoneLantern.AddLightBox(mesh, core: null, hasJewel: false));
        });
        AddArm(mesh);
    }

    /// <summary>Folded up, there is no room for four knees under the stone, so they shrink away. It is magic.</summary>
    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        float size = MathF.Max(SmoothStep(0, 0.10f, Lift), 0.05f);
        var middle = new Vector3(0, 0.05f, 0);
        base.AddLeg(mesh, [.. spine.Select(point => Vector3.Lerp(middle, point, size))], isFront);
    }

    /// <summary>Only what fits behind a window: fur, two eyes and a nose.</summary>
    protected override void AddHead(MeshBuilder mesh)
    {
        mesh.Ball(default, new(0.185f, 0.165f, 0.185f), detail: 2, Black);
        foreach (int side in new[] { -1, 1 })
            AddEye(mesh, new(side * 0.066f, 0.035f, 0.165f), size: 0.050f);
        mesh.Ball(new(0, -0.055f, 0.165f), new(0.075f, 0.050f, 0.050f), detail: 2, PaleFur);
        mesh.Ball(new(0, -0.030f, 0.212f), new(0.026f, 0.020f, 0.016f), detail: 1, Black);
    }

    void AddArm(MeshBuilder mesh)
    {
        // Always in the mesh, which may not lose triangles. When not in use it is hidden inside the box.
        var root = new Vector3(0, Lift + LightBox - 0.05f, 0);
        var hand = Vector3.Lerp(root, Hand, SmoothStep(0, 0.1f, ArmReach));
        var elbow = Vector3.Lerp(root, hand, 0.55f) - new Vector3(0, 0.10f * ArmReach, 0);
        float thick = 0.02f + 0.03f * SmoothStep(0, 0.2f, ArmReach);
        var tip = hand + Vector3.Normalize(hand - elbow + new Vector3(0, 0, 1e-3f)) * 0.03f;
        mesh.AddLoft([root, elbow, hand, tip], [new(thick), new(thick), new(thick * 1.3f), new(thick * 0.4f)], sides: 8,
            Vector3.UnitY, (_, _) => Black);
    }
}
