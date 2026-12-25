using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Penguins;

/// <summary>
/// The parts of an Adélie penguin, each around its own joint: the head around the neck, a flipper around the shoulder.
/// One unit is the height of the whole bird; it stands on the origin and faces +Z.
/// </summary>
static class PenguinBody
{
    public static readonly Vector3 Neck = new(0, 0.76f, 0);
    // of its left side; mirror X for the other
    public static readonly Vector3 Shoulder = new(0.150f, 0.62f, -0.005f);
    public static readonly Vector3 Ankle = new(0.078f, 0.012f, 0.015f);
    public static readonly Vector3 MiddleOfHead = new(0, 0.09f, 0.015f);        // seen from the neck
    public const float ScarfPiece = 0.13f;                                      // length

    static readonly Vector3 Coat = Hex(0x1B1D24);
    static readonly Vector3 Shirt = Hex(0xF4F5F4);
    static readonly Vector3 Skin = Hex(0xD08674);
    static readonly Vector3 Scarf = Hex(0xD3281C);
    static readonly Vector3 Brass = Hex(0xC08E3E);
    static readonly Vector3 Leather = Hex(0x6A3F22);

    public static MeshBuilder BuildTorso()
    {
        var mesh = new MeshBuilder();
        Vector3[] spine =
        [
            new(0, 0.035f, 0), new(0, 0.09f, 0.005f), new(0, 0.24f, 0.030f), new(0, 0.42f, 0.022f), new(0, 0.58f, 0),
            new(0, 0.70f, -0.008f), new(0, 0.80f, 0),
        ];
        Vector2[] radii =
        [
            new(0.04f, 0.04f), new(0.140f, 0.140f), new(0.188f, 0.190f), new(0.186f, 0.180f), new(0.156f, 0.145f),
            new(0.108f, 0.104f), new(0.085f, 0.090f),
        ];
        // "Up" on this upright tube is the side of the back. A tail coat, a white shirt, and a black collar.
        mesh.AddLoft(spine, radii, sides: 26, Vector3.UnitX,
            (along, up) => up < -0.12f && along < 0.83f ? Shirt : Coat);
        mesh.Tube(new(0, 0.12f, -0.11f), new(0, 0.018f, -0.27f), 0.055f, 0.010f, 8, Coat);
        return mesh;
    }

    public static MeshBuilder BuildHead()
    {
        var mesh = new MeshBuilder();
        mesh.Ball(MiddleOfHead, new(0.094f, 0.100f, 0.118f), detail: 3, Coat);
        mesh.Ball(MiddleOfHead + new Vector3(0, 0.028f, -0.052f), new(0.070f, 0.075f, 0.070f), detail: 2, Coat);
        mesh.Tube(new(0, 0.082f, 0.110f), new(0, 0.058f, 0.212f), 0.032f, 0.007f, 8, Hex(0x5A2A20));
        foreach (int side in new[] { -1, 1 })
        {
            // The white ring that makes it look as if it has just heard the price. An eye is a lens that lies flat on
            // the head. As a ball, the one on the far side would stand out past the forehead.
            var eye = new Vector3(side * 0.078f, 0.112f, 0.066f);
            var turn = Matrix4x4.CreateRotationY(side * -0.38f);        // the head narrows toward the bill
            mesh.At(turn * Matrix4x4.CreateTranslation(eye), () =>
            {
                mesh.Ball(Vector3.Zero, new(0.013f, 0.031f, 0.031f), detail: 2, Shirt);
                mesh.Ball(new(side * 0.006f, 0, 0.005f), new(0.010f, 0.021f, 0.021f), detail: 2, Hex(0x08080A));
            });
        }
        return mesh;
    }

    /// <param name="side">1 is its left, -1 its right.</param>
    public static MeshBuilder BuildFlipper(int side)
    {
        var mesh = new MeshBuilder();
        Vector3[] spine = [new(0, 0.03f, 0), new(0, -0.09f, 0.006f), new(0, -0.24f, -0.010f), new(0, -0.39f, -0.045f)];
        Vector2[] radii = [new(0.030f, 0.020f), new(0.062f, 0.017f), new(0.058f, 0.012f), new(0.014f, 0.006f)];
        mesh.AddLoft(spine, radii, sides: 12, Vector3.UnitZ, (_, up) => up * side > 0.25f ? Shirt : Coat);
        return mesh;
    }

    public static MeshBuilder BuildFoot()
    {
        var mesh = new MeshBuilder();
        mesh.Ball(new(0, 0.004f, 0.040f), new(0.050f, 0.016f, 0.066f), detail: 2, Skin);
        for (int toe = -1; toe <= 1; toe++)
            mesh.Ball(new(toe * 0.036f, 0.002f, 0.098f - 0.012f * MathF.Abs(toe)), new(0.016f, 0.014f, 0.028f),
                detail: 1, Skin);
        return mesh;
    }

    // ---- What every pilot needs ---------------------------------------------------------------------------

    public static MeshBuilder BuildGoggles()
    {
        var mesh = new MeshBuilder();
        foreach (int side in new[] { -1, 1 })
        {
            var outward = Vector3.Normalize(new Vector3(side * 0.62f, 0.05f, 0.80f));
            var eye = new Vector3(side * 0.066f, 0.112f, 0.080f);
            mesh.Tube(eye, eye + outward * 0.042f, 0.047f, 0.050f, 16, Brass);
            mesh.Tube(eye + outward * 0.043f, eye + outward * 0.050f, 0.040f, 0.030f, 16, Hex(0x9ADCF2));
        }
        const int pieces = 24;
        Vector3 OnStrap(int piece, float height) =>
            Mathematics.OnCircle(piece * MathF.Tau / pieces, 1) * new Vector3(0.103f, 0, 0.126f)
            + MiddleOfHead + new Vector3(0, 0.022f + height, 0);
        for (int i = 0; i < pieces; i++)
            mesh.Quad(OnStrap(i, -0.014f), OnStrap(i + 1, -0.014f), OnStrap(i + 1, 0.014f), OnStrap(i, 0.014f),
                Leather);
        return mesh;
    }

    public static MeshBuilder BuildScarf()
    {
        var mesh = new MeshBuilder();
        const int pieces = 18;
        Vector3 Around(int piece) => new Vector3(0, 0.735f, 0)
            + Mathematics.OnCircle(piece * MathF.Tau / pieces, 0.108f)
            + new Vector3(0, 0.014f * MathF.Sin(piece * 1.9f), 0);
        for (int i = 0; i < pieces; i++)
            mesh.Tube(Around(i), Around(i + 1), 0.034f, 0.034f, 8, Scarf);
        return mesh;
    }

    /// <summary>One piece of the loose end; it hangs down from its joint.</summary>
    public static MeshBuilder BuildScarfPiece(bool isLast)
    {
        var mesh = new MeshBuilder();
        mesh.Box(new(0, -ScarfPiece / 2, 0), new(0.078f, ScarfPiece * 1.06f, 0.020f), Scarf);
        if (isLast) mesh.Box(new(0, -ScarfPiece * 0.75f, 0), new(0.080f, 0.026f, 0.022f), Shirt);
        return mesh;
    }
}
