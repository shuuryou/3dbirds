using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>
/// Rings that run outward over still water. Each is a flat band just above the surface that grows, and gets thinner
/// until nothing is left of it. Like the crumbs of <see cref="SnowSpray"/> they are all one mesh, and the oldest makes
/// room for the newest.
/// </summary>
/// <param name="level">Height of the water in meters.</param>
public sealed class WaterRings(int count, float level, Vector3 color) : IDisposable
{
    const int Sides = 36;
    const float AboveWater = 0.012f;        // meters; at exactly the same height the two would flicker

    readonly record struct Ring(Vector3 Center, float Speed, float Width, float Age, float Life);

    readonly Ring[] _rings = new Ring[count];
    readonly FlexibleMesh _mesh = new();
    int _next;

    /// <param name="speed">In meters per second.</param>
    /// <param name="width">Of the band when it is new, in meters.</param>
    /// <param name="life">In seconds.</param>
    public void Add(Vector3 center, float speed, float width, float life, float delay = 0)
    {
        _rings[_next] = new Ring(center with { Y = level + AboveWater }, speed, width, Age: -delay, life);
        _next = (_next + 1) % _rings.Length;
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _rings.Length; i++)
            _rings[i] = _rings[i] with { Age = _rings[i].Age + dt };
        _mesh.Reshape(Build);
    }

    void Build(MeshBuilder mesh)
    {
        foreach (var ring in _rings)
        {
            bool isAlive = ring.Age > 0 && ring.Age < ring.Life;
            float left = isAlive ? 1 - ring.Age / ring.Life : 0;
            float outer = isAlive ? 0.1f + ring.Speed * ring.Age : 0;
            float inner = MathF.Max(outer - ring.Width * left, 0);
            for (int side = 0; side < Sides; side++)
            {
                float angle = side * MathF.Tau / Sides;
                float nextAngle = (side + 1) * MathF.Tau / Sides;
                AddCorner(mesh, ring.Center + Mathematics.OnCircle(angle, inner));
                AddCorner(mesh, ring.Center + Mathematics.OnCircle(angle, outer));
                AddCorner(mesh, ring.Center + Mathematics.OnCircle(nextAngle, outer));
                AddCorner(mesh, ring.Center + Mathematics.OnCircle(angle, inner));
                AddCorner(mesh, ring.Center + Mathematics.OnCircle(nextAngle, outer));
                AddCorner(mesh, ring.Center + Mathematics.OnCircle(nextAngle, inner));
            }
        }
    }

    /// <summary>The color glows a little: these bands stand for water that mirrors the brighter part of the sky.
    /// </summary>
    void AddCorner(MeshBuilder mesh, Vector3 position) =>
        mesh.Raw(position, Vector3.UnitY, color, new Vector2(0, 0.5f));

    public void Draw(Renderer renderer) => _mesh.Draw(renderer, Matrix4x4.Identity);

    /// <summary>
    /// For calm water, on which a solid ring looks like a chalk line: this one lets the reflections below it shine
    /// through. Call it in <see cref="Cameo.DrawTransparent"/>, when the water is already there.
    /// </summary>
    public void DrawSheer(Renderer renderer, float opacity) =>
        _mesh.DrawSheer(renderer, Matrix4x4.Identity, new Vector4(1, 1, 1, opacity));

    public void Dispose() => _mesh.Dispose();
}
