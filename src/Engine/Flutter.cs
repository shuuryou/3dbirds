using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// Petals or leaves that are thrown into the air and take their time to come down. Each is a particle: a place, a
/// speed and an age. A stone falls faster and faster; something this light is stopped by the air almost at once, and
/// from then on it goes wherever the air goes, swinging from side to side. When it lands, on grass or on water, it
/// stays for a while.
/// </summary>
/// <param name="count">The most there can be at a time. After that the oldest makes room.</param>
public sealed class Flutter(Stage stage, LooseLeaves style, int count, Random rng) : IDisposable
{
    const float AirGrip = 2.4f;             // how soon the air takes over from the throw, per second
    const float Swing = 0.8f;               // meters per second, to either side
    const float AboveGround = 0.02f;        // meters; at exactly the same height the two would flicker
    const float LongestFlight = 14;         // seconds
    const float RestSeconds = 9;            // lying still, before it shrinks away

    struct Leaf
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Age;
        public float LandedAt;              // the age at which it came down, or 0
        public float Character;             // a random number, so that no two swing or turn alike
        public bool IsThere;
    }

    readonly Leaf[] _leaves = new Leaf[count];
    readonly FlexibleMesh _mesh = new();
    int _next;
    bool _isAnyThere;

    /// <summary>Lets go of a handful around a point.</summary>
    /// <param name="spread">How far around the point, in meters.</param>
    /// <param name="push">Meters per second: which way the whole handful is thrown.</param>
    /// <param name="scatter">Meters per second: how much each goes its own way.</param>
    public void Throw(Vector3 from, int handful, float spread, Vector3 push, float scatter)
    {
        for (int i = 0; i < handful; i++)
        {
            _leaves[_next] = new Leaf
            {
                Position = from + RandomDirection() * spread,
                Velocity = push * (0.5f + rng.NextSingle()) + RandomDirection() * scatter,
                Character = rng.NextSingle() * 100,
                IsThere = true,
            };
            _next = (_next + 1) % _leaves.Length;
        }
        _isAnyThere = true;
    }

    Vector3 RandomDirection() =>
        new Vector3(rng.NextSingle(), rng.NextSingle(), rng.NextSingle()) * 2 - Vector3.One;

    public void Update(float dt)
    {
        if (!_isAnyThere) return;           // most of the time there is nothing to do, so do nothing
        _isAnyThere = false;
        for (int i = 0; i < _leaves.Length; i++)
        {
            ref var leaf = ref _leaves[i];          // "ref": work on the one in the list, not on a copy of it
            if (!leaf.IsThere) continue;
            leaf.Age += dt;
            if (leaf.LandedAt == 0) Fall(ref leaf, dt);
            float end = leaf.LandedAt > 0 ? leaf.LandedAt + RestSeconds : LongestFlight;
            leaf.IsThere = leaf.Age < end;
            _isAnyThere = true;
        }
        _mesh.Reshape(Build);
    }

    void Fall(ref Leaf leaf, float dt)
    {
        float phase = leaf.Age * 2.3f + leaf.Character;
        var sway = new Vector3(MathF.Sin(phase), 0.35f * MathF.Sin(phase * 2), MathF.Cos(phase * 0.8f));
        var air = style.Drift + sway * Swing;
        leaf.Velocity += (air - leaf.Velocity) * (1 - MathF.Exp(-AirGrip * dt));
        leaf.Position += leaf.Velocity * dt;

        float floor = MathF.Max(stage.Ground(leaf.Position.X, leaf.Position.Z), stage.Water?.Level ?? float.MinValue);
        if (leaf.Position.Y > floor + AboveGround) return;
        leaf.Position.Y = floor + AboveGround;
        leaf.LandedAt = leaf.Age;
    }

    void Build(MeshBuilder mesh)
    {
        for (int i = 0; i < _leaves.Length; i++)
        {
            var leaf = _leaves[i];
            float end = leaf.LandedAt > 0 ? leaf.LandedAt + RestSeconds : LongestFlight;
            // One that is gone has size zero: still in the mesh, but nothing to see.
            float size = leaf.IsThere ? style.Size * MathF.Min(1, end - leaf.Age) : 0;
            bool isLying = leaf.LandedAt > 0;
            float turn = leaf.Character + (isLying ? leaf.LandedAt : leaf.Age) * 2.1f;
            float tip = isLying ? 0 : MathF.Sin(leaf.Age * 3.1f + leaf.Character) * 1.2f;
            var along = new Vector3(MathF.Cos(turn) * MathF.Cos(tip), MathF.Sin(tip), MathF.Sin(turn) * MathF.Cos(tip));
            var across = new Vector3(-MathF.Sin(turn), 0, MathF.Cos(turn)) * 0.38f;
            var color = style.Colors[i % style.Colors.Length];
            mesh.Glow = style.Glow;
            mesh.Quad(leaf.Position - along * size, leaf.Position + across * size, leaf.Position + along * size,
                leaf.Position - across * size, color);
        }
    }

    public void Draw(Renderer renderer)
    {
        if (_isAnyThere) _mesh.Draw(renderer, Matrix4x4.Identity);
    }

    public void Dispose() => _mesh.Dispose();
}
