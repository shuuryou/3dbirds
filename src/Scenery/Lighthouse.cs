using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A small white lighthouse with a red band and a red cap, of the kind that stands on any northern cape.
/// </summary>
public static class Lighthouse
{
    const int Sides = 12;
    const float Narrowing = 0.075f;         // meters of radius lost for every meter up

    static readonly Vector3 White = Hex(0xEEEAE0);
    static readonly Vector3 Red = Hex(0xB23A2C);
    static readonly Vector3 Iron = Hex(0x2C2E34);

    /// <param name="height">Up to the tip of the roof, in meters.</param>
    public static void Add(Stage stage, Vector3 foot, float height)
    {
        var mesh = stage.Solid;
        mesh.At(foot, yawDegrees: 20, scale: height / 10, () =>
        {
            Vector3 Level(float y) => new(0, y, 0);
            float Radius(float y) => 1.45f - Narrowing * y;         // it narrows on the way up

            AddRing(mesh, Level(-1), Level(3.6f), Radius(-1), Radius(3.6f), White);
            AddRing(mesh, Level(3.6f), Level(5.4f), Radius(3.6f), Radius(5.4f), Red);
            AddRing(mesh, Level(5.4f), Level(7.2f), Radius(5.4f), Radius(7.2f), White);
            mesh.Tube(Level(7.2f), Level(7.4f), 1.35f, 1.35f, Sides, Iron);         // the gallery
            mesh.Glow = 0.9f;
            mesh.Tube(Level(7.4f), Level(8.7f), 0.66f, 0.66f, Sides, Hex(0xFFE9B0));
            mesh.Glow = 0;
            for (int i = 0; i < 8; i++)
            {
                var post = Mathematics.OnCircle(i * MathF.Tau / 8, 0.72f);
                mesh.Tube(post + Level(7.4f), post + Level(8.7f), 0.04f, 0.04f, 4, Iron, caps: false);
                var rail = Mathematics.OnCircle(i * MathF.Tau / 8, 1.28f);
                var nextRail = Mathematics.OnCircle((i + 1) * MathF.Tau / 8, 1.28f);
                mesh.Tube(rail + Level(7.4f), rail + Level(8.1f), 0.03f, 0.03f, 4, Iron, caps: false);
                mesh.Tube(rail + Level(8.1f), nextRail + Level(8.1f), 0.03f, 0.03f, 4, Iron, caps: false);
            }
            mesh.Tube(Level(8.7f), Level(9.7f), 0.95f, 0, Sides, Red);
            mesh.Tube(Level(9.6f), Level(10), 0.05f, 0.05f, 4, Iron);
            AddOnWall(mesh, y: 0.9f, Radius(0.9f), new(0.62f, 1.8f, 0.10f), Red);       // the door
            AddOnWall(mesh, y: 4.5f, Radius(4.5f), new(0.36f, 0.6f, 0.06f), Iron);
        });
    }

    /// <summary>
    /// A door or a window. The tower has twelve flat sides that lean inward, so it goes on the middle of one of them,
    /// and leans just as much.
    /// </summary>
    /// <param name="y">Height of its middle.</param>
    /// <param name="radius">Of the tower at that height, measured to a corner.</param>
    static void AddOnWall(MeshBuilder mesh, float y, float radius, Vector3 size, Vector3 color)
    {
        const float halfASide = MathF.PI / Sides;
        float toFlatSide = MathF.Cos(halfASide);
        float lean = MathF.Atan(Narrowing * toFlatSide);
        var place = Matrix4x4.CreateRotationX(-lean)
            * Matrix4x4.CreateTranslation(0, y, radius * toFlatSide)
            * Matrix4x4.CreateRotationY(-halfASide);
        mesh.At(place, () => mesh.Box(default, size, color));
    }

    static void AddRing(MeshBuilder mesh, Vector3 from, Vector3 to, float fromRadius, float toRadius, Vector3 color) =>
        mesh.Tube(from, to, fromRadius, toRadius, Sides, color, caps: false);
}
