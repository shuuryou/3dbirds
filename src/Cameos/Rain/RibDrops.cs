using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Rain;

/// <summary>
/// The rain that falls on an umbrella runs down along the ribs and gathers at the tips. There a drop grows until it is
/// too heavy to hold on, and lets go. Then the next one grows. Nobody ever looks at this, and without it an umbrella in
/// the rain would only be a yellow thing.
/// </summary>
sealed class RibDrops : IDisposable
{
    const int MostFalling = 40;
    const float Gravity = 9.8f;             // meters per second, per second
    const float DropRadius = 0.021f;        // meters; several times too large, or it would be less than a pixel
    const float Blur = 0.017f;              // seconds that the eye sees at once: a fast drop looks like a line
    const float LongestWait = 0.75f;        // seconds from one drop to the next, per rib

    record struct Drop(Vector3 Position, Vector3 Velocity, bool IsFalling);

    static readonly Vector3 Water = Hex(0xDCE8F0);

    readonly Stage _stage;
    readonly Umbrella _umbrella;
    readonly Random _rng;
    readonly float[] _ripeness = new float[Umbrella.Ribs];      // 1 is ready to fall
    readonly Drop[] _drops = new Drop[MostFalling];
    readonly SnowSpray _splashes = new(count: 90, Water, glow: 0.35f, Gravity);
    readonly FlexibleMesh _mesh = new();
    int _next;

    public RibDrops(Stage stage, Umbrella umbrella, Random rng)
    {
        _stage = stage;
        _umbrella = umbrella;
        _rng = rng;
        for (int rib = 0; rib < _ripeness.Length; rib++)
            _ripeness[rib] = rng.NextSingle();
        Update(0, wind: default);
    }

    /// <param name="wind">Meters per second; what it gives to a drop that lets go.</param>
    public void Update(float dt, Vector3 wind)
    {
        for (int rib = 0; rib < _ripeness.Length; rib++)
        {
            _ripeness[rib] += dt / LongestWait * (0.7f + 0.6f * _rng.NextSingle());
            if (_ripeness[rib] < 1) continue;
            _ripeness[rib] = 0;
            LetGo(_umbrella.RibTip(rib), wind);
        }
        for (int i = 0; i < _drops.Length; i++)
        {
            if (_drops[i].IsFalling) _drops[i] = Fall(_drops[i], dt);
        }
        _splashes.Update(dt);
        _mesh.Reshape(Build);
    }

    void LetGo(Vector3 from, Vector3 velocity)
    {
        _drops[_next] = new Drop(from, velocity, IsFalling: true);
        _next = (_next + 1) % _drops.Length;
    }

    Drop Fall(Drop drop, float dt)
    {
        var velocity = drop.Velocity - new Vector3(0, Gravity * dt, 0);
        var position = drop.Position + velocity * dt;
        if (position.Y > _stage.Ground(position.X, position.Z)) return new Drop(position, velocity, IsFalling: true);
        Splash(_stage.OnGround(position.X, position.Z), crumbs: 3, speed: 0.9f);
        return default;
    }

    /// <summary>Water that jumps up in all directions.</summary>
    /// <param name="speed">Meters per second.</param>
    public void Splash(Vector3 place, int crumbs, float speed)
    {
        for (int i = 0; i < crumbs; i++)
        {
            var aside = Mathematics.OnCircle(_rng.NextSingle() * MathF.Tau, 0.6f * speed * _rng.NextSingle());
            var up = new Vector3(0, speed * (0.8f + 0.7f * _rng.NextSingle()), 0);
            _splashes.Throw(place + new Vector3(0, 0.02f, 0), aside + up, size: 0.016f + 0.006f * speed,
                life: 0.16f + 0.12f * speed);
        }
    }

    /// <summary>A gust shakes all of it off at once.</summary>
    public void ShakeOff(Vector3 wind)
    {
        for (int rib = 0; rib < Umbrella.Ribs; rib++)
        {
            for (int i = 0; i < 3; i++)
            {
                var place = Vector3.Lerp(_umbrella.RibTip(rib), _umbrella.RibTip(rib + 1), i / 3f);
                LetGo(place, wind * (0.4f + 0.8f * _rng.NextSingle()));
            }
        }
    }

    // ---- Shape --------------------------------------------------------------------------------------------

    void Build(MeshBuilder mesh)
    {
        mesh.Glow = 0.45f;
        for (int rib = 0; rib < _ripeness.Length; rib++)
        {
            float radius = DropRadius * MathF.Cbrt(_ripeness[rib]);     // twice as much water is not twice as wide
            AddDrop(mesh, _umbrella.RibTip(rib) - new Vector3(0, radius * 1.4f, 0), new(0, radius * 1.5f, 0), radius);
        }
        foreach (var drop in _drops)
        {
            var along = drop.Velocity * Blur - new Vector3(0, DropRadius, 0);
            AddDrop(mesh, drop.Position, along, drop.IsFalling ? DropRadius * 0.75f : 0);
        }
    }

    /// <summary>Two pointed hats, brim to brim. At two pixels wide that is all the drop one needs.</summary>
    static void AddDrop(MeshBuilder mesh, Vector3 center, Vector3 along, float radius)
    {
        const int sides = 4;
        if (radius <= 0) along = Vector3.Zero;              // still in the mesh, but nothing to see
        for (int side = 0; side < sides; side++)
        {
            var rim = center + Mathematics.OnCircle(side * MathF.Tau / sides, radius);
            var nextRim = center + Mathematics.OnCircle((side + 1) * MathF.Tau / sides, radius);
            mesh.Tri(center + along, rim, nextRim, Water);
            mesh.Tri(center - along, rim, nextRim, Water);
        }
    }

    public void Draw(Renderer renderer)
    {
        if (renderer.IsDrawingShadows) return;              // the shadow of a drop is nothing
        _mesh.Draw(renderer, Matrix4x4.Identity);
        _splashes.Draw(renderer);
    }

    public void Dispose()
    {
        _mesh.Dispose();
        _splashes.Dispose();
    }
}
