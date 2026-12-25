using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A shed of overlapping boards under roofing felt, with everything in it that might come in handy one day. Works on
/// the origin of a <see cref="MeshBuilder.At(Vector3, float, float, Action)"/>; the gable with the door is toward +Z.
/// </summary>
public static class GardenShed
{
    static readonly Vector3 Felt = Hex(0x5A6660);
    static readonly Vector3 Trim = Hex(0xE8E4D6);

    /// <param name="size">Width, height of the ridge, and length.</param>
    public static void Add(MeshBuilder mesh, Vector3 size, Vector3 boards, Random rng)
    {
        const int rows = 11;
        float half = size.X / 2;
        float length = size.Z / 2;
        float eaves = size.Y * 0.74f;
        mesh.Box(new(0, eaves / 2, 0), new(size.X - 0.06f, eaves, size.Z - 0.06f), boards * 0.6f);
        for (int row = 0; row < rows; row++)
        {
            // Each board leans over the one below it, so that the rain runs down outside.
            float low = eaves * row / rows;
            float high = eaves * (row + 1) / rows;
            var paint = boards.Jitter(rng, 0.10f);
            mesh.Quad(new(-half - 0.03f, low, length + 0.03f), new(half + 0.03f, low, length + 0.03f),
                new(half, high, length), new(-half, high, length), paint);
            foreach (int side in new[] { -1, 1 })
                mesh.Quad(new(side * (half + 0.03f), low, length), new(side * (half + 0.03f), low, -length),
                    new(side * half, high, -length), new(side * half, high, length), paint);
        }
        foreach (int end in new[] { -1, 1 })
            mesh.Tri(new(-half, eaves, length * end), new(half, eaves, length * end), new(0, size.Y, length * end),
                boards * 0.95f);
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 ridge = new(0, size.Y + 0.04f, 0);
            Vector3 gutter = new(side * (half + 0.18f), eaves - 0.10f, 0);
            Vector3 along = new(0, 0, length + 0.16f);
            mesh.Quad(ridge - along, ridge + along, gutter + along, gutter - along, Felt);
            mesh.Tube(ridge + along, gutter + along, 0.04f, 0.04f, 4, Trim, caps: false);
        }
        var front = new Vector3(0, 0, length + 0.05f);
        mesh.Box(front + new Vector3(-size.X * 0.18f, eaves * 0.46f, 0), new(size.X * 0.42f, eaves * 0.90f, 0.05f),
            boards * 1.15f);
        mesh.Box(front + new Vector3(size.X * 0.26f, eaves * 0.62f, 0), new(size.X * 0.30f, eaves * 0.30f, 0.05f),
            Trim);
        mesh.Box(front + new Vector3(size.X * 0.26f, eaves * 0.62f, 0.01f), new(size.X * 0.24f, eaves * 0.24f, 0.05f),
            Hex(0x7E9AA8));
    }
}
