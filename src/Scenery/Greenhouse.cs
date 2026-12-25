using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A small greenhouse. Its glass is painted, not see-through: each pane has the color of what one would see in it, and
/// that is tomatoes at the bottom and sky at the top. Works on the origin of a
/// <see cref="MeshBuilder.At(Vector3, float, float, Action)"/>.
/// </summary>
public static class Greenhouse
{
    static readonly Vector3 Frame = Hex(0xF0F1EC);
    static readonly Vector3 Sky = Hex(0xBFD9E2);
    static readonly Vector3 Plants = Hex(0x5F8E46);
    static readonly Vector3 Brick = Hex(0x9A5A42);

    /// <param name="size">Width, height of the ridge, and length. The gable is toward +Z.</param>
    public static void Add(MeshBuilder mesh, Vector3 size, Random rng)
    {
        const float plinth = 0.35f;
        float half = size.X / 2;
        float length = size.Z / 2;
        float eaves = size.Y * 0.66f;
        mesh.Box(new(0, plinth / 2, 0), new(size.X + 0.06f, plinth, size.Z + 0.06f), Brick);

        // Every wall and roof half is a sheet: where it starts, and the two directions in which it goes.
        AddSheet(mesh, new(half, plinth, length), new(0, 0, -size.Z), new(0, eaves - plinth, 0), panes: 5, rng);
        AddSheet(mesh, new(-half, plinth, length), new(0, 0, -size.Z), new(0, eaves - plinth, 0), panes: 5, rng);
        AddSheet(mesh, new(half, eaves, length), new(0, 0, -size.Z), new(-half, size.Y - eaves, 0), panes: 5, rng);
        AddSheet(mesh, new(-half, eaves, length), new(0, 0, -size.Z), new(half, size.Y - eaves, 0), panes: 5, rng);
        foreach (int end in new[] { -1, 1 })
        {
            float z = length * end;
            AddSheet(mesh, new(-half, plinth, z), new(size.X, 0, 0), new(0, eaves - plinth, 0), panes: 4, rng);
            mesh.Tri(new(-half, eaves, z), new(half, eaves, z), new(0, size.Y, z), Sky);
            Bar(mesh, new(-half, eaves, z), new(0, size.Y, z));
            Bar(mesh, new(half, eaves, z), new(0, size.Y, z));
            Bar(mesh, new(0, eaves, z), new(0, size.Y, z));
        }
        Bar(mesh, new(0, size.Y, -length), new(0, size.Y, length), 0.04f);
        // The door stands open; it always does in May.
        mesh.Quad(new(-0.38f, plinth, length + 0.03f), new(0.38f, plinth, length + 0.03f),
            new(0.38f, eaves, length + 0.03f), new(-0.38f, eaves, length + 0.03f), Plants * 0.55f);
    }

    static void Bar(MeshBuilder mesh, Vector3 from, Vector3 to, float radius = 0.028f) =>
        mesh.Tube(from, to, radius, radius, 4, Frame, caps: false);

    static void AddSheet(MeshBuilder mesh, Vector3 corner, Vector3 along, Vector3 up, int panes, Random rng)
    {
        const int rows = 3;
        for (int pane = 0; pane < panes; pane++)
        {
            for (int row = 0; row < rows; row++)
            {
                Vector3 At(float column, float line) => corner + along * (column / panes) + up * (line / rows);
                Vector3 Seen(Vector3 place) =>
                    Mix(Plants.Jitter(rng, 0.35f), Sky, SmoothStep(0.5f, 1.5f, place.Y + 0.5f * rng.NextSingle()));
                Vector3 a = At(pane, row), b = At(pane + 1, row), c = At(pane + 1, row + 1), d = At(pane, row + 1);
                Vector3 low = Seen(a), high = Seen(d);
                mesh.Tri(a, b, c, low, low, high);
                mesh.Tri(a, c, d, low, high, high);
            }
        }
        for (int pane = 0; pane <= panes; pane++)
            Bar(mesh, corner + along * (pane / (float)panes), corner + along * (pane / (float)panes) + up);
        Bar(mesh, corner, corner + along);
        Bar(mesh, corner + up, corner + along + up);
    }
}
