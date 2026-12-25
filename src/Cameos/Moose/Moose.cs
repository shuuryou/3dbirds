using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Moose;

/// <summary>
/// A bull moose: a hill on stilts with a sofa for a nose, and on top of it the largest antlers in the world. How it
/// moves is in <see cref="FourLegged"/>. A water lily has got caught in them, and it has not noticed.
/// </summary>
sealed class Moose : FourLegged
{
    /// <summary>
    /// Meters per animal unit. The hump is at 1.4 units, so this makes it 2.1 meters tall at the shoulder: as large as
    /// a moose gets, and no larger. Beside a tree or a market stall everybody can see when that is wrong.
    /// </summary>
    public const float Size = 1.5f;

    const int Tines = 8;                    // on each antler
    const float PalmReach = 0.30f;          // from the root of the palm to its edge
    const float PalmSlope = 0.42f;          // how much it rises on the way out

    static readonly Vector3 Coat = Hex(0x8A6444);
    static readonly Vector3 DarkCoat = Hex(0x54402F);
    static readonly Vector3 Stocking = Hex(0xB8A48C);
    static readonly Vector3 Muzzle = Hex(0xA08670);
    static readonly Vector3 Bone = Hex(0xDDB884);
    static readonly Vector3 BoneTip = Hex(0xF0E0BE);
    static readonly Vector3 Hoof = Hex(0x221C1A);

    public Moose() => Pose = MoosePose.Wade;

    /// <summary>The side on which the lily hangs: -1 right, 1 left.</summary>
    public int LilySide { get; set; } = 1;

    /// <summary>1 is a whole lily, 0 is eaten.</summary>
    public float LilyLeft { get; set; } = 1;

    /// <summary>Radians.</summary>
    public float LilySwing { get; set; }

    protected override Bones Legs => new(Thigh: 0.45f, Shin: 0.46f, UpperArm: 0.49f, Forearm: 0.56f);
    protected override (PrintShape Shape, float Size) PawPrint => (PrintShape.Hoof, 0.165f);

    // ---- Body ---------------------------------------------------------------------------------------------

    protected override void AddBody(MeshBuilder mesh)
    {
        Vector2[] radii =
        [
            new(0.02f, 0.03f), new(0.120f, 0.150f), new(0.165f, 0.200f), new(0.190f, 0.235f),
            new(0.175f, 0.270f), new(0.115f, 0.175f), new(0.075f, 0.090f),
        ];
        mesh.AddLoft(BodySpine(), radii, sides: 16, Vector3.UnitX, (along, up) =>
            Mix(DarkCoat, Coat, SmoothStep(-0.5f, 0.8f, up) * (1 - 0.35f * SmoothStep(0.55f, 0.9f, along))));
        // The hump holds up the neck, and the neck holds up thirty kilos of antler.
        mesh.Ball(Shoulder + new Vector3(0, 0.17f, -0.05f), new(0.10f, 0.13f, 0.22f), detail: 2, Coat * 0.92f);
    }

    protected override void AddTail(MeshBuilder mesh)
    {
        Vector2[] radii = [new(0.030f), new(0.032f), new(0.026f), new(0.006f)];
        mesh.AddLoft(TailSpine(joints: 4, jointLength: 0.035f, thickness: 0.02f), radii, sides: 6, Vector3.UnitX,
            (_, _) => DarkCoat);
    }

    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        Vector2[] radii = isFront
            ? [new(0.060f, 0.090f), new(0.075f, 0.100f), new(0.050f, 0.056f), new(0.032f, 0.034f),
                new(0.030f, 0.032f), new(0.038f, 0.034f), new(0.022f, 0.018f)]
            : [new(0.070f, 0.100f), new(0.090f, 0.140f), new(0.055f, 0.070f), new(0.034f, 0.040f),
                new(0.030f, 0.032f), new(0.038f, 0.034f), new(0.022f, 0.018f)];
        mesh.AddLoft(spine, radii, sides: 9, Vector3.UnitX, (along, _) =>
            along > 0.86f ? Hoof : Mix(DarkCoat, Stocking, SmoothStep(0.30f, 0.55f, along)));
    }

    // ---- Head ---------------------------------------------------------------------------------------------

    /// <summary>How the head is turned. Whoever wants to sit on an antler needs to know.</summary>
    Matrix4x4 HeadTurn => Matrix4x4.CreateFromYawPitchRoll(HeadYaw, Pose.HeadPitch + ExtraHeadPitch, HeadRoll);

    /// <summary>The middle of an antler, in animal units: room for one goose.</summary>
    public Vector3 Seat(int side) =>
        Vector3.Transform(OnPalm(side, angle: 0.15f, share: 0.62f) + new Vector3(0, 0.016f, 0), HeadTurn) + Head;

    protected override void AddHead(MeshBuilder mesh)
    {
        // From the back of the skull to a nose that hangs over the mouth like a balcony.
        mesh.AddLoft(
            [new(0, 0.000f, -0.110f), new(0, 0.020f, -0.050f), new(0, 0.012f, 0.050f), new(0, -0.012f, 0.165f),
                new(0, -0.024f, 0.275f), new(0, -0.052f, 0.355f), new(0, -0.090f, 0.385f)],
            [new(0.030f, 0.035f), new(0.078f, 0.092f), new(0.080f, 0.094f), new(0.060f, 0.072f),
                new(0.064f, 0.072f), new(0.066f, 0.066f), new(0.036f, 0.026f)],
            sides: 14, Vector3.UnitX, (along, up) =>
                Mix(Mix(DarkCoat, Coat, SmoothStep(-0.3f, 0.8f, up)), Muzzle, SmoothStep(0.62f, 0.85f, along)));
        // The lower lip, and the "bell": a beard of skin that nobody can explain.
        mesh.Ball(new(0, -0.112f, 0.255f), new(0.038f, 0.026f, 0.085f), detail: 1, Muzzle * 0.85f);
        mesh.AddLoft([new(0, -0.06f, 0.02f), new(0, -0.15f, 0.025f), new(0, -0.23f, 0.02f), new(0, -0.29f, 0.01f)],
            [new(0.030f, 0.055f), new(0.026f, 0.045f), new(0.020f, 0.028f), new(0.004f)], sides: 7, Vector3.UnitX,
            (_, _) => DarkCoat);
        foreach (int side in new[] { -1, 1 })
        {
            AddEye(mesh, side);
            mesh.Ball(new(side * 0.046f, -0.052f, 0.392f), new(0.012f, 0.018f, 0.012f), detail: 1, Hoof);
            mesh.AddLoft(
                [new(side * 0.060f, 0.060f, -0.060f), new(side * 0.120f, 0.085f, -0.085f),
                    new(side * 0.185f, 0.085f, -0.105f), new(side * 0.230f, 0.070f, -0.115f)],
                [new(0.022f), new(0.040f, 0.022f), new(0.034f, 0.016f), new(0.004f)], sides: 7, Vector3.UnitZ,
                (_, _) => Coat * 0.85f);
            AddAntler(mesh, side);
        }
        AddLily(mesh);
    }

    void AddEye(MeshBuilder mesh, int side)
    {
        float open = MathF.Max(Pose.EyesOpen, 0.08f);
        var middle = new Vector3(side * 0.071f, 0.040f, 0.070f);
        mesh.Ball(middle, new(0.014f, 0.022f * open, 0.022f), detail: 2, Hex(0xD8C8B0));
        mesh.Ball(middle + new Vector3(side * 0.005f, 0, 0.004f), new(0.012f, 0.0175f * open, 0.0175f), detail: 1,
            Hex(0x120C0A));
        mesh.Ball(middle + new Vector3(side * 0.015f, 0.008f, 0.010f), new(0.004f), detail: 0, Vector3.One);
    }

    // ---- Antlers ------------------------------------------------------------------------------------------

    /// <summary>
    /// A point on the palm, the flat part. It opens like a hand: the angle runs from the front (-1.3) to the back
    /// (1.5), and share from the wrist (0) to the edge (1), where the fingers begin.
    /// </summary>
    static Vector3 OnPalm(int side, float angle, float share)
    {
        // Longest straight out, and hollow in the middle like a shallow dish.
        float reach = PalmReach * (0.74f + 0.30f * MathF.Cos(angle * 0.9f - 0.2f)) * share;
        float rise = PalmSlope * reach * (0.45f + 0.75f * share);
        float sideways = 0.185f + reach * MathF.Cos(angle);
        return new Vector3(side * sideways, 0.135f + rise, -0.035f - reach * MathF.Sin(angle));
    }

    static void AddAntler(MeshBuilder mesh, int side)
    {
        const int fan = 12;
        const int rings = 4;
        const float front = -1.3f;
        const float back = 1.5f;
        mesh.AddLoft([new(side * 0.045f, 0.085f, -0.030f), new(side * 0.110f, 0.112f, -0.034f),
                new(side * 0.215f, 0.142f, -0.035f)],
            [new(0.028f), new(0.024f), new(0.034f, 0.020f)], sides: 8, Vector3.UnitZ, (_, _) => Bone * 0.85f);

        // Two skins, a finger's breadth apart: it has to look solid from above and from below.
        var thick = new Vector3(0, 0.014f, 0);
        for (int i = 0; i < fan; i++)
        {
            float from = float.Lerp(front, back, i / (float)fan);
            float to = float.Lerp(front, back, (i + 1f) / fan);
            for (int ring = 0; ring < rings; ring++)
            {
                float near = ring / (float)rings;
                float far = (ring + 1f) / rings;
                var (a, b) = (OnPalm(side, from, near), OnPalm(side, to, near));
                var (c, d) = (OnPalm(side, to, far), OnPalm(side, from, far));
                var color = Mix(Bone * 0.88f, Bone, far);
                mesh.Quad(a + thick, b + thick, c + thick, d + thick, color);
                mesh.Quad(a - thick, b - thick, c - thick, d - thick, color * 0.72f);
                if (ring == rings - 1) mesh.Quad(d - thick, c - thick, c + thick, d + thick, color * 0.9f);
            }
        }
        for (int i = 0; i < Tines; i++)
        {
            float angle = float.Lerp(front + 0.05f, back - 0.05f, i / (Tines - 1f));
            var root = OnPalm(side, angle, 0.90f);
            var outward = Vector3.Normalize(OnPalm(side, angle, 1) - OnPalm(side, angle, 0.6f));
            float length = i is 0 or 1 ? 0.17f : 0.12f + 0.03f * (i % 2);
            var tip = root + outward * length + new Vector3(0, length * 0.62f, 0);
            mesh.AddLoft([root, root + outward * (length * 0.6f) + new Vector3(0, length * 0.18f, 0), tip],
                [new(0.026f, 0.018f), new(0.017f, 0.014f), new(0.003f)], sides: 6, Vector3.UnitY,
                (along, _) => Mix(Bone, BoneTip, along));
        }
    }

    /// <summary>
    /// A leaf over the edge, and a flower on its long stem. The head turns and nods, but the stem has to hang straight
    /// down all the same. So ask which way down is as seen from the head: that is the turn of the head, undone.
    /// </summary>
    void AddLily(MeshBuilder mesh)
    {
        Matrix4x4.Invert(HeadTurn, out var undo);
        var down = Vector3.TransformNormal(
            new Vector3(MathF.Sin(LilySwing), -MathF.Cos(LilySwing), 0), undo);
        var hook = OnPalm(LilySide, angle: -0.75f, share: 1.12f);
        var end = hook + down * 0.24f * MathF.Max(LilyLeft, 0.02f);
        mesh.Tube(hook, end, 0.007f, 0.007f, 5, Hex(0x5E7A3A), caps: false);
        float size = MathF.Max(LilyLeft, 0.001f);
        mesh.At(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(MathF.PI) * Matrix4x4.CreateTranslation(end),
            () => WaterLily.AddFlower(mesh, radius: 0.095f));
        var pad = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(LilySide * 1.0f)
            * Matrix4x4.CreateTranslation(OnPalm(LilySide, angle: -0.70f, share: 1.0f) + new Vector3(0, 0.022f, 0));
        mesh.At(pad, () => WaterLily.AddPad(mesh, radius: 0.10f, Hex(0x5C7A3C)));
    }
}
