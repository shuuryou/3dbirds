using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A large square parasol for a terrace, with a fringe that flaps in the breeze.</summary>
public static class CafeParasol
{
    const float Half = 1.45f;               // meters, from the pole to the middle of a side
    const float Height = 2.55f;             // of the edge
    const float Rise = 0.62f;

    /// <param name="color">Of the cloth.</param>
    /// <param name="trim">Of the fringe.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 color, Vector3 trim)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            var top = new Vector3(0, Height + Rise, 0);
            mesh.Tube(new(0, 0, 0), new(0, 0.12f, 0), 0.30f, 0.26f, 8, Hex(0xB9B2A6));
            mesh.Tube(new(0, 0, 0), top + new Vector3(0, 0.14f, 0), 0.035f, 0.030f, 6, Hex(0x8A6440));
            for (int side = 0; side < 4; side++)
            {
                var turn = Matrix4x4.CreateRotationY(side * MathF.PI / 2);
                mesh.At(turn, () => AddQuarter(mesh, top, color, trim));
            }
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, Height, 0), new(Half * 1.25f, 0.9f, Half * 1.25f)));
    }

    /// <summary>One of the four sloping sides, a shade lighter in the middle, with the fringe below it.</summary>
    static void AddQuarter(MeshBuilder mesh, Vector3 top, Vector3 color, Vector3 trim)
    {
        const int tongues = 6;
        const float drop = 0.24f;
        var left = new Vector3(-Half, Height, Half);
        var right = new Vector3(Half, Height, Half);
        var middle = new Vector3(0, Height + 0.07f, Half);          // the cloth is pulled tight between the ribs
        mesh.Tri(top, left, middle, color);
        mesh.Tri(top, middle, right, color * 0.98f);
        for (int i = 0; i < tongues; i++)
        {
            var from = Vector3.Lerp(left, right, i / (float)tongues);
            var to = Vector3.Lerp(left, right, (i + 1f) / tongues);
            var tip = Vector3.Lerp(from, to, 0.5f) - new Vector3(0, drop, 0);
            var shoulder = new Vector3(0, drop * 0.6f, 0);
            var paint = i % 2 == 0 ? trim : color;
            mesh.Sway = 0;
            mesh.Quad(from, to, to - shoulder, from - shoulder, paint);
            mesh.Tri(from - shoulder, to - shoulder, tip, paint);
        }
    }
}
