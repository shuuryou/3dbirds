using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A striped beach parasol with a towel beside it.</summary>
public static class Parasol
{
    const int Panels = 10;
    const float Radius = 1.35f;

    static readonly Vector3 White = Hex(0xF6F1E6);

    public static void Add(Stage stage, Vector3 at, Vector3 color)
    {
        var mesh = stage.Solid;
        var top = at + new Vector3(0.15f, 2.3f, 0);
        mesh.Tube(at, top, 0.035f, 0.035f, 5, Hex(0xEDE8DC));
        for (int i = 0; i < Panels; i++)
        {
            var edge = top + OnCircle(i * MathF.Tau / Panels, Radius, y: -0.55f);
            var nextEdge = top + OnCircle((i + 1) * MathF.Tau / Panels, Radius, y: -0.55f);
            mesh.Tri(top, edge, nextEdge, i % 2 == 0 ? color : White);
        }
        var towelColor = Mix(color, Vector3.One, 0.45f);
        mesh.Box(at + new Vector3(0.9f, 0.10f, 0.5f), new Vector3(0.85f, 0.04f, 1.8f), towelColor);
    }
}
