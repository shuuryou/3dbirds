using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Saucer;

/// <summary>One cold drink, at last. It can fall, bounce and roll, and lie where it stops.</summary>
sealed class SodaCan
{
    const float Radius = VendingMachine.CanRadius;
    const float HalfLength = VendingMachine.CanHeight / 2;
    const float Bounce = 0.42f;                 // share of the speed that is left after the ground

    static readonly Vector3 Paint = Hex(0xF29A1E);
    static readonly Vector3 Tin = Hex(0xD8DADC);

    Vector3 _velocity;
    float _spin;                                // radians per second
    float _turned;

    public bool IsVisible { get; set; }

    /// <summary>Falls by itself; otherwise somebody else decides where it is.</summary>
    public bool IsFalling { get; private set; }
    public Vector3 Position { get; set; }

    /// <summary>1 stands upright, 0 lies on its side.</summary>
    public float Upright { get; set; }

    public void Drop(Vector3 from, Vector3 velocity)
    {
        IsVisible = IsFalling = true;
        Position = from;
        _velocity = velocity;
        _spin = 9;
    }

    public void PickUp() => IsFalling = false;

    public void Update(float dt)
    {
        if (!IsFalling) return;
        _velocity.Y -= 9.8f * dt;
        Position += _velocity * dt;
        bool isOnGround = Position.Y <= Radius;
        if (isOnGround)
        {
            Position = Position with { Y = Radius };
            _velocity.Y = _velocity.Y < -0.8f ? -_velocity.Y * Bounce : 0;
            // Rolling: from here on the ground decides how fast it turns.
            _velocity.X *= MathF.Exp(-1.1f * dt);
            _velocity.Z *= MathF.Exp(-2.5f * dt);
            _spin = _velocity.X / Radius;
        }
        _turned += _spin * dt;
    }

    public void Draw(Renderer renderer)
    {
        if (!IsVisible) return;
        // Lying down, its axis points toward us and a little to the side.
        var lying = Vector3.Normalize(new Vector3(0.35f, 0, 1));
        var axis = Vector3.Normalize(Vector3.Lerp(lying, Vector3.UnitY, Upright)
            + new Vector3(0, 0.25f * MathF.Sin(_turned), 0));
        renderer.DrawRod(Position - axis * HalfLength, Position + axis * HalfLength, Radius, Paint);
        renderer.DrawRod(Position - axis * 0.02f, Position + axis * 0.02f, Radius * 1.02f, Tin);
        foreach (int end in new[] { -1, 1 })
            renderer.DrawRod(Position + axis * (HalfLength * end), Position + axis * ((HalfLength + 0.012f) * end),
                Radius * 0.82f, Tin);
    }
}
