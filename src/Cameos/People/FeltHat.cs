using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.People;

/// <summary>A small hat with a rolled brim, a ribbon and a flower. It has been sat on before.</summary>
static class FeltHat
{
    const float BrimHeight = 0.120f;        // meters above the middle of the head
    const float CrownHeight = 0.148f;       // above the brim

    /// <summary>Tipped back a little, so that it does not hide the face from us; we look down on her.</summary>
    static readonly Matrix4x4 Turn = Matrix4x4.CreateRotationX(-0.30f);
    static readonly Matrix4x4 Place = Turn * Matrix4x4.CreateTranslation(0, BrimHeight, -0.014f);

    /// <summary>The top of the hat, seen from the middle of the head.</summary>
    /// <param name="squash">0 is as it was bought, 1 has somebody on it.</param>
    public static Vector3 Top(float squash) => Vector3.Transform(new Vector3(0, Crown(squash), 0), Place);

    /// <summary>
    /// How much of a hat there is over a point of the head: 0 for hair that is free, 1 for what is well under the brim.
    /// </summary>
    public static float CoverAt(Vector3 onHead)
    {
        // For a pure rotation the transpose is the way back.
        var fromBrim = Vector3.Transform(onHead - Place.Translation, Matrix4x4.Transpose(Turn));
        return Mathematics.SmoothStep(-0.045f, -0.008f, fromBrim.Y);
    }

    static float Crown(float squash) => CrownHeight * (1 - 0.24f * squash);

    public static void Add(MeshBuilder mesh, Vector3 felt, Vector3 ribbon, float squash)
    {
        float crown = Crown(squash);
        float bulge = 1 + 0.07f * squash;       // what goes down has to go somewhere
        mesh.At(Place, () =>
        {
            mesh.AddLoft([new(0, 0, 0), new(0, crown * 0.42f, 0), new(0, crown * 0.86f, 0), new(0, crown, 0)],
                [new(0.180f), new(0.172f * bulge), new(0.112f * bulge), new(0.006f)], sides: 24, Vector3.UnitX,
                (along, _) => along < 0.24f ? ribbon : felt);
            // The brim: from the ribbon outward, and up again at the edge.
            mesh.AddSurface(columns: 28, rows: 5,
                (u, v) => Mathematics.OnCircle(-u * MathF.Tau, 0.172f + 0.052f * MathF.Sin(v * 1.9f),
                    y: 0.036f * v * v * v - 0.008f * v),
                (_, _, _) => felt);
            AddFlower(mesh, new(0.128f, 0.038f, 0.128f));
        });
    }

    static void AddFlower(MeshBuilder mesh, Vector3 place)
    {
        const int petals = 6;
        var outward = Vector3.Normalize(place with { Y = 0.03f });
        var across = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, outward));
        var up = Vector3.Cross(outward, across);
        for (int i = 0; i < petals; i++)
        {
            float angle = i * MathF.Tau / petals;
            var petal = across * MathF.Cos(angle) + up * MathF.Sin(angle);
            mesh.Ball(place + petal * 0.026f, new(0.018f), detail: 1, Hex(0xFBF6EA));
        }
        mesh.Ball(place + outward * 0.010f, new(0.017f), detail: 1, Hex(0xF2A62E));
    }
}
