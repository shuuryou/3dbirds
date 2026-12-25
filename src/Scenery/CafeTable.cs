using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A round table on a terrace with a cloth on it, two chairs, and whatever the last guests have left.
/// </summary>
public static class CafeTable
{
    const float Height = 0.78f;             // meters
    const float Radius = 0.52f;

    static readonly Vector3 Linen = Hex(0xF6F1E4);
    static readonly Vector3 Wicker = Hex(0xB88A52);
    static readonly Vector3 China = Hex(0xFAFAF6);

    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 seatColor, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            mesh.Tube(new(0, 0, 0), new(0, 0.05f, 0), 0.26f, 0.22f, 8, Hex(0x2C3432));
            mesh.Tube(new(0, 0, 0), new(0, Height, 0), 0.04f, 0.04f, 6, Hex(0x2C3432));
            AddCloth(mesh);
            AddChair(mesh, new(0.92f, 0, 0.05f), turn: -MathF.PI / 2, seatColor);
            AddChair(mesh, new(-0.90f, 0, -0.10f), turn: MathF.PI / 2 + 0.2f, seatColor);
            LayTable(stage);
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 0.4f, 0), new(0.75f, 0.8f, 0.75f)));
        if (perches == null) return;
        perches.Add(new Perch(at + new Vector3(0, Height + 0.01f, 0), Vector3.UnitY));
    }

    /// <summary>
    /// A cloth on a round table hangs in folds, because around the edge there is more cloth than edge. So below the rim
    /// the radius goes in and out, and the further down, the more.
    /// </summary>
    static void AddCloth(MeshBuilder mesh)
    {
        const int folds = 7;
        mesh.AddSurface(columns: folds * 4, rows: 4,
            (u, v) =>
            {
                float angle = -u * MathF.Tau;
                float hang = MathF.Max(v - 0.5f, 0) * 2;            // 0 on the table, 1 at the hem
                float out_ = Radius * MathF.Min(v * 2, 1) + hang * (0.05f + 0.045f * MathF.Sin(angle * folds));
                return OnCircle(angle, out_, Height - 0.34f * hang);
            },
            (_, v, _) => v > 0.8f ? Linen * 0.96f : Linen);
    }

    static void AddChair(MeshBuilder mesh, Vector3 at, float turn, Vector3 seatColor)
    {
        const float seat = 0.45f;
        mesh.At(Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), () =>
        {
            mesh.Tube(new(0, seat - 0.03f, 0), new(0, seat + 0.03f, 0), 0.23f, 0.23f, 10, seatColor);
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                mesh.Tube(new(x, 0, 0.17f), new(x * 0.9f, seat, 0.15f), 0.018f, 0.018f, 4, Wicker, caps: false);
                mesh.Tube(new(x * 1.1f, 0, -0.22f), new(x, seat, -0.18f), 0.018f, 0.018f, 4, Wicker, caps: false);
            }
            // The back is one bent stick with a woven panel in it.
            mesh.Hose([new(-0.19f, seat, -0.17f), new(-0.20f, 0.80f, -0.24f), new(0, 0.95f, -0.27f),
                new(0.20f, 0.80f, -0.24f), new(0.19f, seat, -0.17f)], [0.018f, 0.018f], sides: 5, Wicker);
            mesh.Quad(new(-0.17f, 0.55f, -0.19f), new(0.17f, 0.55f, -0.19f), new(0.15f, 0.84f, -0.245f),
                new(-0.15f, 0.84f, -0.245f), seatColor);
        });
    }

    /// <summary>Coffee for one, and something orange with a straw for the other.</summary>
    static void LayTable(Stage stage)
    {
        var mesh = stage.Solid;
        float turn = stage.Between(0, MathF.Tau);
        var saucer = OnCircle(turn, 0.30f, Height);
        mesh.Tube(saucer, saucer + new Vector3(0, 0.015f, 0), 0.08f, 0.10f, 10, China);
        mesh.Tube(saucer, saucer + new Vector3(0, 0.09f, 0), 0.035f, 0.052f, 8, China);
        var glass = OnCircle(turn + 2.4f, 0.30f, Height);
        mesh.Tube(glass, glass + new Vector3(0, 0.10f, 0), 0.012f, 0.012f, 4, China);
        mesh.Glow = 0.18f;                  // the sun shines through it
        mesh.Tube(glass + new Vector3(0, 0.10f, 0), glass + new Vector3(0, 0.26f, 0), 0.045f, 0.075f, 9, Hex(0xF2762A));
        mesh.Glow = 0;
        mesh.Tube(glass + new Vector3(0, 0.2f, 0), glass + new Vector3(0.06f, 0.38f, 0), 0.009f, 0.009f, 4,
            Hex(0xD6413A));
    }
}
