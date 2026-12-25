using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// A warthog: a barrel on heels, with the face of a shovel. How it moves is in <see cref="FourLegged"/>.
/// </summary>
public sealed class Warthog : FourLegged
{
    const float HeadSize = 1.25f;
    const int ManeLocks = 26;

    static readonly Vector3 Skin = Hex(0xD3B8A8);
    static readonly Vector3 DarkSkin = Hex(0x9A7A6C);
    static readonly Vector3 Mane = Hex(0x5A3A28);
    static readonly Vector3 ManeTip = Hex(0xE8B070);
    static readonly Vector3 Hoof = Hex(0x2A2020);
    static readonly Vector3 Ivory = Hex(0xFFF3DC);
    static readonly Vector3 Eye = Hex(0x140C0A);

    public Warthog() => Pose = WarthogPose.Trot;

    /// <summary>
    /// For <see cref="WarthogPose.OnOneLeg"/>: one hind foot goes right below its middle, the other is stretched out
    /// behind, as on a music box.
    /// </summary>
    /// <param name="nearSide">The side that we see: 1 is its left.</param>
    /// <param name="share">From 0, all feet where they belong, to 1.</param>
    public void StandOnFarLeg(int nearSide, float share)
    {
        ShiftPaw(-nearSide, isFront: false, new Vector3(nearSide * 0.075f, 0, 0) * share);
        ShiftPaw(nearSide, isFront: false, new Vector3(nearSide * 0.05f, 0.40f, -0.36f) * share);
    }

    protected override Bones Legs => new(Thigh: 0.24f, Shin: 0.215f, UpperArm: 0.235f, Forearm: 0.245f);
    protected override (PrintShape Shape, float Size) PawPrint => (PrintShape.Hoof, 0.125f);

    /// <summary>It trots: the hind foot on one side together with the front foot on the other.</summary>
    protected override float FrontPawDelay => 0.5f;

    // ---- Body ---------------------------------------------------------------------------------------------

    protected override void AddBody(MeshBuilder mesh)
    {
        Vector2[] radii =
        [
            new(0.02f, 0.02f), new(0.130f, 0.140f), new(0.165f, 0.180f),
            new(0.190f, 0.205f), new(0.170f, 0.205f), new(0.125f, 0.150f), new(0.090f, 0.095f),
        ];
        mesh.AddLoft(BodySpine(), radii, sides: 16, Vector3.UnitX, (along, up) =>
            Mix(Skin, DarkSkin, 0.55f * SmoothStep(-0.2f, -0.9f, up) + 0.15f * MathF.Sin(along * 60)));
        AddMane(mesh);
    }

    /// <summary>
    /// A parting of long coarse hair from the crown to the hips. Every lock is one triangle that stands on the spine
    /// and falls over to its own side.
    /// </summary>
    void AddMane(MeshBuilder mesh)
    {
        var spine = BodySpine();
        for (int i = 0; i < ManeLocks; i++)
        {
            float along = i / (ManeLocks - 1f);
            float place = float.Lerp(spine.Length - 1.15f, 1.9f, along);
            var on = PointOnCurve(spine, place);
            var ahead = Vector3.Normalize(PointOnCurve(spine, place + 0.1f) - PointOnCurve(spine, place - 0.1f));
            var up = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitX));
            float girth = place > 4 ? float.Lerp(0.195f, 0.088f, SmoothStep(4, 6, place)) : 0.195f;
            float length = 0.17f * (1 - 0.6f * along);
            int side = i % 2 * 2 - 1;
            var root = on + up * girth * 0.94f;
            var tip = root + up * length * 0.75f - ahead * length * 0.7f + Vector3.UnitX * (side * length * 0.45f);
            mesh.Tri(root + ahead * 0.055f, root - ahead * 0.055f, tip, Mane, Mane, ManeTip);
        }
    }

    /// <summary>Like a wire, with a brush at the end.</summary>
    protected override void AddTail(MeshBuilder mesh)
    {
        float[] thickness = [0.022f, 0.015f, 0.012f, 0.011f, 0.011f, 0.040f, 0.030f, 0.004f];
        Vector2[] radii = [.. thickness.Select(radius => new Vector2(radius))];
        var spine = TailSpine(joints: thickness.Length, jointLength: 0.062f, thickness: 0.02f);
        mesh.AddLoft(spine, radii, sides: 6, Vector3.UnitX, (along, _) => along > 0.62f ? Mane : Skin);
    }

    /// <summary>Ham, shin, and a small hoof: no paw could look so much like a high heel.</summary>
    protected override void AddLeg(MeshBuilder mesh, Vector3[] spine, bool isFront)
    {
        Vector2[] radii = isFront
            ? [new(0.040f, 0.060f), new(0.072f, 0.092f), new(0.048f, 0.052f), new(0.028f, 0.030f),
                new(0.026f, 0.028f), new(0.033f, 0.032f), new(0.022f, 0.018f)]
            : [new(0.050f, 0.070f), new(0.084f, 0.125f), new(0.052f, 0.064f), new(0.027f, 0.032f),
                new(0.026f, 0.028f), new(0.033f, 0.032f), new(0.022f, 0.018f)];
        mesh.AddLoft(spine, radii, sides: 9, Vector3.UnitX,
            (along, _) => along > 0.80f ? Hoof : Mix(Skin, DarkSkin, SmoothStep(0.3f, 0.7f, along)));
    }

    // ---- Head ---------------------------------------------------------------------------------------------

    protected override void AddHead(MeshBuilder mesh) =>
        mesh.At(Matrix4x4.CreateScale(HeadSize), () => AddFace(mesh));

    void AddFace(MeshBuilder mesh)
    {
        // Long, flat on top, wide at the cheeks and wide again at the snout.
        mesh.AddLoft(
            [new(0, 0.000f, -0.100f), new(0, 0.018f, -0.050f), new(0, 0.016f, 0.040f), new(0, -0.012f, 0.140f),
                new(0, -0.034f, 0.230f), new(0, -0.044f, 0.290f), new(0, -0.046f, 0.306f)],
            [new(0.030f, 0.030f), new(0.088f, 0.088f), new(0.100f, 0.086f), new(0.072f, 0.060f),
                new(0.058f, 0.046f), new(0.066f, 0.050f), new(0.056f, 0.042f)],
            sides: 14, Vector3.UnitX, (along, up) =>
                along > 0.96f ? DarkSkin * 0.8f : Mix(Skin, DarkSkin, 0.5f * SmoothStep(0, -0.8f, up)));
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Ball(new(side * 0.024f, -0.042f, 0.307f), new(0.013f, 0.017f, 0.006f), detail: 1, Hoof);
            // The warts, one below the eye and one halfway to the snout. They are for show, like most of the face.
            mesh.Ball(new(side * 0.108f, -0.020f, 0.055f), new(0.040f, 0.026f, 0.030f), detail: 1, DarkSkin);
            mesh.Ball(new(side * 0.076f, 0.010f, 0.150f), new(0.022f, 0.022f, 0.022f), detail: 1, DarkSkin);
            AddTusks(mesh, side);
            AddEye(mesh, side);
            AddEar(mesh, side);
        }
    }

    /// <summary>The long upper pair curls out, up, and back in over the nose.</summary>
    static void AddTusks(MeshBuilder mesh, int side)
    {
        mesh.Glow = 0.30f;
        mesh.AddLoft(
            [new(side * 0.050f, -0.055f, 0.225f), new(side * 0.112f, -0.062f, 0.238f),
                new(side * 0.158f, -0.020f, 0.248f), new(side * 0.160f, 0.040f, 0.250f),
                new(side * 0.126f, 0.092f, 0.248f)],
            [new(0.018f), new(0.019f), new(0.017f), new(0.012f), new(0.003f)],
            sides: 7, Vector3.UnitZ, (_, _) => Ivory);
        mesh.AddLoft(
            [new(side * 0.050f, -0.070f, 0.205f), new(side * 0.090f, -0.060f, 0.210f),
                new(side * 0.112f, -0.015f, 0.212f)],
            [new(0.012f), new(0.011f), new(0.003f)],
            sides: 6, Vector3.UnitZ, (_, _) => Ivory);
        mesh.Glow = 0;
    }

    /// <summary>High up and far back, so that it can keep watch with its nose in the grass.</summary>
    void AddEye(MeshBuilder mesh, int side)
    {
        float open = MathF.Max(Pose.EyesOpen, 0.08f);
        var middle = new Vector3(side * 0.082f, 0.056f, 0.052f);
        mesh.Ball(middle, new(0.015f, 0.020f * open, 0.020f), detail: 2, Hex(0xE9DCCB));
        mesh.Ball(middle + new Vector3(side * 0.006f, 0, 0.005f), new(0.012f, 0.0145f * open, 0.0145f), detail: 1, Eye);
        mesh.Ball(middle + new Vector3(side * 0.015f, 0.007f, 0.011f), new(0.0035f), detail: 0, Vector3.One);
    }

    void AddEar(MeshBuilder mesh, int side)
    {
        var turn = Matrix4x4.CreateRotationX(-0.25f - 1.0f * Pose.EarsBack)
            * Matrix4x4.CreateRotationZ(-side * 0.62f)
            * Matrix4x4.CreateTranslation(side * 0.066f, 0.075f, -0.050f);
        mesh.At(turn, () =>
        {
            var inner = new Vector3(-0.030f, -0.01f, 0.010f);
            var outer = new Vector3(0.034f, -0.01f, 0.010f);
            var rear = new Vector3(0, -0.01f, -0.022f);
            var tip = new Vector3(0, 0.120f, 0);
            mesh.Tri(inner, rear, tip, DarkSkin, DarkSkin, Mane);
            mesh.Tri(rear, outer, tip, DarkSkin, DarkSkin, Mane);
            mesh.Tri(inner, outer, tip, Skin, Skin, Mane);
        });
    }
}
