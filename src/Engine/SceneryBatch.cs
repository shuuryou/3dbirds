using System.Numerics;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Immutable terrain and buildings, packed on the scene worker before GPU upload.</summary>
internal sealed class SceneryBatch
{
    readonly record struct Vertex(Vector3 Position, Vector3 Normal, Color Color, Vector2 Extra);
    readonly record struct Chunk(Vertex[] Vertices, ushort[] Indices);
    readonly List<Chunk> _chunks = [];

    int _twoSidedCount;

    public SceneryBatch(MeshBuilder source)
    {
        if (source.VertexCount == 0) return;

        // Preserve order within each group. Only opaque scenery enters this path.
        var order = new int[source.VertexCount / 3];
        int front = 0;
        int back = order.Length;
        int next = 0;
        foreach (var (start, end) in source.Outward)
        {
            for (; next < start; next += 3) order[front++] = next;
            for (; next < end; next += 3) order[--back] = next;
        }
        for (; next < source.VertexCount; next += 3) order[front++] = next;
        Array.Reverse(order, back, order.Length - back);
        Pack(source, order.AsSpan(0, front));
        _twoSidedCount = _chunks.Count;
        Pack(source, order.AsSpan(back));
        source.Clear();
        source.TrimExcess();
    }

    void Pack(MeshBuilder source, ReadOnlySpan<int> triangles)
    {
        if (triangles.IsEmpty) return;
        int corners = triangles.Length * 3;
        // raylib indices are 16-bit. Split only between triangles.
        const int CornersPerChunk = 65535;
        var vertices = new Vertex[Math.Min(corners, CornersPerChunk)];
        var recent = new int[4096];
        for (int first = 0; first < corners; first += CornersPerChunk)
        {
            int length = Math.Min(corners - first, CornersPerChunk);
            var indices = new ushort[length];
            int count = 0;
            Array.Fill(recent, -1);
            for (int offset = 0; offset < length; offset++)
            {
                int i = triangles[(first + offset) / 3] + offset % 3;
                var vertex = new Vertex(source.Positions[i], source.Normals[i],
                    source.PackedColor(i), source.Extras[i]);
                // A collision only loses a reuse opportunity. Coincident edges can have different
                // normals, colors, light switches or wind weights, so compare every attribute.
                int slot = vertex.Position.GetHashCode() & (recent.Length - 1);
                int index = recent[slot];
                if (index < 0 || vertices[index] != vertex)
                {
                    index = count++;
                    recent[slot] = index;
                    vertices[index] = vertex;
                }
                indices[offset] = (ushort)index;
            }
            _chunks.Add(new Chunk(vertices[..count], indices));
        }
    }

    public SceneryMeshes Upload()
    {
        var meshes = new Mesh[_chunks.Count];
        for (int i = 0; i < meshes.Length; i++)
            meshes[i] = Upload(_chunks[i]);
        _chunks.Clear();
        return new SceneryMeshes(meshes, _twoSidedCount);
    }

    static Mesh Upload(Chunk chunk)
    {
        var mesh = new Mesh(chunk.Vertices.Length, chunk.Indices.Length / 3);
        mesh.AllocVertices();
        mesh.AllocNormals();
        mesh.AllocColors();
        mesh.AllocTexCoords();
        mesh.AllocIndices();
        var positions = mesh.VerticesAs<Vector3>();
        var normals = mesh.NormalsAs<Vector3>();
        var colors = mesh.ColorsAs<Color>();
        var extras = mesh.TexCoordsAs<Vector2>();
        for (int i = 0; i < chunk.Vertices.Length; i++)
        {
            ref readonly var vertex = ref chunk.Vertices[i];
            positions[i] = vertex.Position;
            normals[i] = vertex.Normal;
            colors[i] = vertex.Color;
            extras[i] = vertex.Extra;
        }
        chunk.Indices.CopyTo(mesh.IndicesAs<ushort>());
        Raylib.UploadMesh(ref mesh, false);
        // DrawMesh checks the CPU index pointer to select indexed drawing. UnloadMesh frees it.
        MeshBuilder.FreeCopies(ref mesh);
        return mesh;
    }
}

internal sealed class SceneryMeshes(Mesh[] meshes, int twoSidedCount) : IDisposable
{
    public void Draw(Renderer renderer)
    {
        for (int i = 0; i < twoSidedCount; i++) renderer.Draw(meshes[i], Matrix4x4.Identity);
        if (twoSidedCount == meshes.Length) return;
        Rlgl.EnableBackfaceCulling();
        for (int i = twoSidedCount; i < meshes.Length; i++) renderer.Draw(meshes[i], Matrix4x4.Identity);
        Rlgl.DisableBackfaceCulling();
    }

    public void Dispose()
    {
        foreach (var mesh in meshes) Raylib.UnloadMesh(mesh);
    }
}
