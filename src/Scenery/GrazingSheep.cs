using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A sheep in the distance: a white cloud on four black sticks, with its nose in the grass.</summary>
public static class GrazingSheep
{
    static readonly Vector3 Wool = Hex(0xE9E3D4);
    static readonly Vector3 Dark = Hex(0x2E2A2A);

    /// <param name="yaw">Degrees; 0 looks at the viewer.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 0.5f, () =>
        {
            foreach (float x in new[] { -0.26f, 0.26f })
            {
                foreach (float z in new[] { -0.5f, 0.5f })
                    mesh.Tube(new(x, -0.1f, z), new(x, 0.75f, z), 0.07f, 0.09f, 5, Dark, caps: false);
            }
            mesh.Blob(new(0, 1.05f, 0), new(0.62f, 0.58f, 0.95f), detail: 2, lumpiness: 0.09f, stage.Rng.Next(),
                direction => Wool * (0.88f + 0.12f * direction.Y));
            mesh.Tube(new(0, 1.05f, 0.75f), new(0, 0.55f, 1.15f), 0.24f, 0.17f, 7, Wool, caps: false);
            mesh.Tube(new(0, 0.62f, 1.10f), new(0, 0.16f, 1.38f), 0.17f, 0.09f, 7, Dark);
            mesh.Tri(new(-0.36f, 0.62f, 1.08f), new(0.36f, 0.62f, 1.08f), new(0, 0.50f, 1.16f), Dark);      // ears
        });
    }
}
