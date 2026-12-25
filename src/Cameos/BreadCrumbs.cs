using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>One bit of bread. In the air, on the ground, or in somebody's bill.</summary>
public sealed class Crumb
{
    public Vector3 Position { get; set; }

    /// <summary>In meters per second; zero once it lies still.</summary>
    public Vector3 Velocity { get; set; }

    /// <summary>Somebody has seen it and is on the way. Nobody else needs to bother.</summary>
    public bool IsTaken { get; set; }

    public bool IsLying => Velocity == Vector3.Zero;
}

/// <summary>Bits of bread that fly in an arc, bounce, and stay where they are until somebody eats them.</summary>
/// <param name="eater">The length of the birds that are to eat them, in meters. A crumb has to fit into a bill.</param>
public sealed class BreadCrumbs(Stage stage, float eater)
{
    const float Gravity = 9.8f;             // meters per second, per second

    static readonly Vector4 Bread = new(Paint.Hex(0xF4D69C), 1);

    readonly List<Crumb> _crumbs = [];
    readonly float _radius = RadiusFor(eater);

    /// <summary>Generous for a bird, but never so small that nobody sees it fly.</summary>
    static float RadiusFor(float eater) => MathF.Max(0.053f * eater, 0.022f);

    /// <summary>
    /// Which speed takes a crumb from here to there in so many seconds? In a straight line it would be the way divided
    /// by the time. But it also falls on the way, so it has to start upward by as much as gravity takes in half of it.
    /// </summary>
    public void ThrowTo(Vector3 from, Vector3 to, float seconds)
    {
        var velocity = (to - from) / seconds + new Vector3(0, Gravity * seconds / 2, 0);
        _crumbs.Add(new Crumb { Position = from, Velocity = velocity });
    }

    /// <summary>The nearest one that lies within reach and that nobody else wants, or null.</summary>
    public Crumb? Take(Vector3 near, float reach)
    {
        var crumb = _crumbs
            .Where(crumb => crumb.IsLying && !crumb.IsTaken)
            .MinBy(crumb => Vector3.DistanceSquared(crumb.Position, near));
        if (crumb == null || Vector3.Distance(crumb.Position, near) > reach) return null;
        crumb.IsTaken = true;
        return crumb;
    }

    public void Eat(Crumb crumb) => _crumbs.Remove(crumb);

    public void Update(float dt)
    {
        foreach (var crumb in _crumbs)
        {
            if (crumb.IsLying) continue;
            crumb.Velocity -= new Vector3(0, Gravity * dt, 0);
            crumb.Position += crumb.Velocity * dt;
            float ground = stage.Ground(crumb.Position.X, crumb.Position.Z) + _radius * 0.6f;
            if (crumb.Position.Y > ground) continue;
            crumb.Position = crumb.Position with { Y = ground };
            bool isTired = MathF.Abs(crumb.Velocity.Y) < 1.5f;
            crumb.Velocity = isTired ? Vector3.Zero : crumb.Velocity * new Vector3(0.2f, -0.25f, 0.2f);
        }
    }

    public void Draw(Renderer renderer)
    {
        foreach (var crumb in _crumbs)
            DrawBread(renderer, crumb.Position, eater);
    }

    /// <param name="eater">The length of the bird it is for.</param>
    /// <param name="size">1 is a crumb, 2 a proper piece.</param>
    public static void DrawBread(Renderer renderer, Vector3 place, float eater, float size = 1) =>
        renderer.DrawBall(Matrix4x4.CreateScale(RadiusFor(eater) * size) * Matrix4x4.CreateTranslation(place), Bread);
}
