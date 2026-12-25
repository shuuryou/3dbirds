using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>
/// The wall around the temple: rammed earth, plastered, with a little roof of its own. The white lines tell visitors
/// how important the place is, and five is as important as it gets.
/// </summary>
static class GardenWall
{
    const float Height = 1.9f;              // meters
    const float PostGap = 3.1f;

    static readonly Vector3 Ochre = Hex(0xD9B578);
    static readonly Vector3 Line = Hex(0xF1EBDC);
    static readonly Vector3 Tile = Hex(0x55616B);
    static readonly Vector3 Timber = Hex(0x6B4C3A);

    public static void Add(Stage stage, Vector2 from, Vector2 to)
    {
        var mesh = stage.Solid;
        var way = to - from;
        float length = way.Length();
        float foot = MathF.Min(stage.Ground(from.X, from.Y), stage.Ground(to.X, to.Y)) - 0.2f;
        // Around its own middle, with the wall along X.
        var place = Matrix4x4.CreateRotationY(-MathF.Atan2(way.Y, way.X))
            * Matrix4x4.CreateTranslation((from.X + to.X) / 2, foot, (from.Y + to.Y) / 2);
        mesh.At(place, () =>
        {
            mesh.Box(new(0, Height / 2, 0), new(length, Height, 0.6f), Ochre);
            mesh.Box(new(0, 0.12f, 0), new(length, 0.5f, 0.75f), Hex(0x98958A));
            for (int i = 0; i < 5; i++)
                mesh.Box(new(0, 0.62f + i * 0.24f, 0.305f), new(length, 0.055f, 0.02f), Line);
            for (float x = -length / 2; x <= length / 2 + 0.1f; x += PostGap)
                mesh.Box(new(x, Height / 2, 0.29f), new(0.18f, Height, 0.12f), Timber);
            AddCoping(mesh, length);
        });
    }

    static void AddCoping(MeshBuilder mesh, float length)
    {
        const float half = 0.68f;
        var ridge = new Vector3(0, Height + 0.52f, 0);
        var left = new Vector3(-length / 2, 0, 0);
        foreach (int side in new[] { -1, 1 })
        {
            var edge = new Vector3(0, Height + 0.08f, side * half);
            mesh.Quad(ridge + left, ridge - left, edge - left, edge + left, Tile);
            for (float x = -length / 2; x <= length / 2; x += 0.34f)
            {
                var along = new Vector3(x, 0.03f, 0);
                mesh.Tube(ridge + along, edge + along, 0.06f, 0.07f, 4, Tile * 1.15f);
            }
        }
        mesh.Tube(ridge + left, ridge - left, 0.13f, 0.13f, 8, Tile * 0.85f);
    }
}
