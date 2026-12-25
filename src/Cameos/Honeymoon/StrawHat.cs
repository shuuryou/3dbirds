using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>The boater of a gondolier. Straw, a red ribbon, and two ends of it that hang down behind.</summary>
static class StrawHat
{
    static readonly Vector3 Straw = Hex(0xE7C878);
    static readonly Vector3 Ribbon = Hex(0xC02C34);

    /// <summary>With the brim at Y = 0. Sizes in body lengths, for a gull.</summary>
    public static MeshBuilder Build()
    {
        var mesh = new MeshBuilder();
        Vector3 Up(float y) => new(0, y, 0);
        mesh.Tube(Up(-0.012f), Up(0.012f), 0.262f, 0.262f, 22, Straw);
        mesh.Tube(Up(0.012f), Up(0.065f), 0.158f, 0.157f, 18, Ribbon);
        mesh.Tube(Up(0.065f), Up(0.135f), 0.155f, 0.150f, 18, Straw * 1.03f);
        foreach (int side in new[] { -1, 1 })
        {
            var knot = new Vector3(side * 0.02f, 0.03f, -0.155f);
            mesh.Quad(knot, knot + new Vector3(side * 0.05f, 0, 0), new(side * 0.10f, -0.17f, -0.31f),
                new(side * 0.045f, -0.18f, -0.31f), Ribbon);
        }
        return mesh;
    }
}
