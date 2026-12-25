using System.Numerics;
using Birds3D.Flocking;
using Raylib_cs;

namespace Birds3D.Engine;

public sealed partial class Renderer
{
    // Batches borrow the VAO from the scene's bird cache. Only opaque flock members can be reordered.
    readonly Dictionary<(uint Vao, bool Feeding), FlockBatch> _flockBatches = [];

    internal int FlockDraws { get; private set; }

    internal void DrawFlock(List<Bird> birds)
    {
        int draws = 0;
        FlockDraws = 0;
        if (birds.Count == 0) return;
        var shader = CurrentShader;
        shader.Set("uKind", (int)SurfaceKind.Bird);
        if (!IsDrawingShadows) shader.Set("uTint", Vector4.One);
        shader.Set("uFlock", 1);
        shader.SetRaylibMatrix("mvp", Raymath.MatrixMultiply(Rlgl.GetMatrixModelview(), Rlgl.GetMatrixProjection()));
        foreach (var bird in birds)
        {
            var transform = bird.Transform;
            var model = MeshesFor(bird.Species);
            var mesh = SelectMesh(bird.Species, model, transform, bird.IsHeadDown);
            var key = (mesh.VaoId, bird.IsHeadDown);
            if (!_flockBatches.TryGetValue(key, out var batch))
            {
                float reach = bird.IsHeadDown && !bird.Species.Flight.CallsOut ? HeadSwing : 0;
                batch = new FlockBatch(mesh, model.Neck, reach);
                _flockBatches.Add(key, batch);
            }
            draws += batch.Add(shader, bird, transform);
        }
        foreach (var batch in _flockBatches.Values) draws += batch.Flush(shader);
        FlockDraws = draws;
        shader.Set("uFlock", 0);
        Rlgl.DisableShader();
    }
}

sealed class FlockBatch(Mesh mesh, Vector3 neck, float reach)
{
    // Seven vec4s per instance, matching world.vert. Keep room for the light switches on GL 3.3.
    internal const int Capacity = 12;
    internal const int Stride = 7;
    readonly Vector4[] _data = new Vector4[Capacity * Stride];
    int _count;

    public int Add(ShaderProgram shader, Bird bird, Matrix4x4 m)
    {
        var gait = bird.Gait;
        int offset = _count * Stride;
        _data[offset] = new(m.M11, m.M12, m.M13, gait.Nod);
        _data[offset + 1] = new(m.M21, m.M22, m.M23, 0);
        _data[offset + 2] = new(m.M31, m.M32, m.M33, 0);
        _data[offset + 3] = new(m.Translation, 1);
        _data[offset + 4] = bird.Pose;
        _data[offset + 5] = bird.WingRig;
        _data[offset + 6] = new(gait.LeftFoot, gait.RightFoot.X, gait.RightFoot.Y);
        _count++;
        return _count == Capacity ? Flush(shader) : 0;
    }

    public int Flush(ShaderProgram shader)
    {
        if (_count == 0) return 0;
        shader.Set("uNeck", neck);
        shader.Set("uReach", reach);
        shader.SetVectors("uBirds[0]", _data, _count * Stride);
        shader.Enable();
        if (!Rlgl.EnableVertexArray(mesh.VaoId))
            throw new GraphicsException("Could not bind the bird mesh for instanced drawing.");
        Rlgl.DrawVertexArrayInstanced(0, mesh.VertexCount, _count);
        Rlgl.DisableVertexArray();
        _count = 0;
        return 1;
    }
}
