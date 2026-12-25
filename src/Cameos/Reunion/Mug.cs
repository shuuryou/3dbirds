using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Reunion;

/// <summary>What the drinks stall sells, full to the brim. There is a deposit on it.</summary>
static class Mug
{
    public const float Height = 0.20f;      // meters

    /// <summary>The handle points along +X.</summary>
    public static MeshBuilder Build(Vector3 glaze)
    {
        var mesh = new MeshBuilder();
        mesh.Tube(new(0, 0, 0), new(0, Height, 0), 0.080f, 0.092f, 14, glaze);
        mesh.Tube(new(0, Height, 0), new(0, Height + 0.004f, 0), 0.080f, 0.080f, 14, Hex(0x6A1C24));
        mesh.Hose([new(0.085f, 0.16f, 0), new(0.150f, 0.14f, 0), new(0.150f, 0.07f, 0), new(0.08f, 0.04f, 0)],
            [0.014f, 0.015f, 0.015f, 0.014f], sides: 6, glaze);
        return mesh;
    }
}
