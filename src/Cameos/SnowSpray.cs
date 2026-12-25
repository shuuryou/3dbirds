using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>
/// Loose snow that is thrown about. Every crumb is a particle: a place, a speed and an age, and nothing knows about
/// anything else. All of them together are one <see cref="FlexibleMesh"/>, because one mesh of two hundred crumbs is
/// drawn far faster than two hundred meshes of one.
/// </summary>
/// <param name="color">Of every crumb.</param>
/// <param name="glow">0 for snow, more for sparks.</param>
/// <param name="gravity">Meters per second, per second; below zero they rise.</param>
public sealed class SnowSpray(int count, Vector3 color, float glow, float gravity) : IDisposable
{
    const float Drag = 0.9f;                // share of the speed that the air takes, per second

    readonly record struct Crumb(Vector3 Position, Vector3 Velocity, float Size, float Age, float Life);

    readonly Crumb[] _crumbs = new Crumb[count];
    readonly FlexibleMesh _mesh = new();
    int _next;

    /// <param name="size">In meters.</param>
    /// <param name="life">In seconds.</param>
    public void Throw(Vector3 from, Vector3 velocity, float size, float life)
    {
        // The oldest crumb makes room, so there are never more than fit in the mesh.
        _crumbs[_next] = new Crumb(from, velocity, size, Age: 0, life);
        _next = (_next + 1) % _crumbs.Length;
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _crumbs.Length; i++)
        {
            var crumb = _crumbs[i];
            var velocity = crumb.Velocity * MathF.Exp(-Drag * dt) - new Vector3(0, gravity * dt, 0);
            _crumbs[i] = crumb with
            {
                Position = crumb.Position + velocity * dt,
                Velocity = velocity,
                Age = crumb.Age + dt,
            };
        }
        _mesh.Reshape(Build);
    }

    void Build(MeshBuilder mesh)
    {
        mesh.Glow = glow;
        foreach (var crumb in _crumbs)
        {
            // A crumb that is spent, or was never thrown, has size zero: still in the mesh, but nothing to see.
            float left = crumb.Age < crumb.Life ? 1 - crumb.Age / crumb.Life : 0;
            float radius = crumb.Size * MathF.Sqrt(left);
            var top = crumb.Position + new Vector3(0, radius, 0);
            var bottom = crumb.Position - new Vector3(0, radius, 0);
            const int sides = 5;
            for (int side = 0; side < sides; side++)
            {
                float angle = crumb.Size * 900 + side * MathF.Tau / sides;      // each lies differently
                var rim = crumb.Position + Mathematics.OnCircle(angle, radius);
                var nextRim = crumb.Position + Mathematics.OnCircle(angle + MathF.Tau / sides, radius);
                mesh.Tri(top, rim, nextRim, color);
                mesh.Tri(bottom, rim, nextRim, color);
            }
        }
    }

    public void Draw(Renderer renderer) => _mesh.Draw(renderer, Matrix4x4.Identity);

    public void Dispose() => _mesh.Dispose();
}
