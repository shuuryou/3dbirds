using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Three shapes that are drawn again and again, stretched and moved by a matrix each time.</summary>
static class UnitShapes
{
    /// <summary>On the graphics card the screen runs from -1 to 1 in both directions, whatever its size.</summary>
    public static Mesh UploadScreenQuad()
    {
        var builder = new MeshBuilder();
        builder.Quad(new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0), Vector3.One);
        return builder.Upload();
    }

    public static Mesh UploadTube()
    {
        var builder = new MeshBuilder();
        builder.Tube(Vector3.Zero, Vector3.UnitY, 1, 1, 8, Vector3.One);
        return builder.Upload();
    }

    /// <summary>
    /// On a ball around the origin the normal equals the position, which makes it look perfectly round.
    /// </summary>
    public static Mesh UploadBall()
    {
        var builder = new MeshBuilder();
        foreach (var (a, b, c) in IcoSphere.Triangles(2))
        {
            builder.Raw(a, a, Vector3.One, default);
            builder.Raw(b, b, Vector3.One, default);
            builder.Raw(c, c, Vector3.One, default);
        }
        return builder.Upload();
    }
}
