using System.Numerics;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Updates vertex buffers for CPU-deformed meshes. Use a transform for rigid motion.</summary>
public sealed class FlexibleMesh : IDisposable
{
    // The numbers under which raylib knows the lists of a mesh; its own source calls them vertex buffers.
    const int PositionBuffer = 0;
    const int NormalBuffer = 2;

    readonly MeshBuilder _shape = new();
    Mesh? _mesh;
    bool _hasChanged;

    /// <summary>
    /// Gives it the shape that <paramref name="build"/> makes. That must be the same triangles with the same colors
    /// each time, only in other places. Touches no graphics card, so it also works in a simulation without a window.
    /// </summary>
    public void Reshape(Action<MeshBuilder> build)
    {
        int cornersBefore = _shape.VertexCount;
        _shape.Clear();
        build(_shape);
        if (cornersBefore != 0 && cornersBefore != _shape.VertexCount)
            throw new InvalidOperationException("A flexible mesh must keep the same number of triangles.");
        _hasChanged = true;
    }

    public void Draw(Renderer renderer, Matrix4x4 transform, SurfaceKind kind = SurfaceKind.Solid,
        Vector4? tint = null) => renderer.Draw(UpToDate(), transform, kind, tint);

    /// <summary>See <see cref="Renderer.DrawSheer"/>.</summary>
    public void DrawSheer(Renderer renderer, Matrix4x4 transform, Vector4 tint) =>
        renderer.DrawSheer(UpToDate(), transform, tint);

    /// <summary>The mesh on the graphics card, with the latest shape in it.</summary>
    Mesh UpToDate()
    {
        var mesh = _mesh ??= _shape.Upload(willChange: true);
        if (_hasChanged)
        {
            // A span is a view on the memory of the list, so nothing is copied before it goes to the card.
            Raylib.UpdateMeshBuffer<Vector3>(mesh, PositionBuffer, CollectionsMarshal.AsSpan(_shape.Positions), 0);
            Raylib.UpdateMeshBuffer<Vector3>(mesh, NormalBuffer, CollectionsMarshal.AsSpan(_shape.Normals), 0);
            _hasChanged = false;
        }
        return mesh;
    }

    public void Dispose()
    {
        if (_mesh is { } mesh) Raylib.UnloadMesh(mesh);
        _mesh = null;
    }
}
