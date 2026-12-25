using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// A bird that belongs to nobody's flock. It is an ordinary <see cref="Bird"/> with the ordinary
/// <see cref="BirdAnimator"/>, only here a script decides where it goes. It may play in a cameo, or live in a scene all
/// the time as one of its <see cref="Stage.Loners"/>.
/// </summary>
public class SoloBird
{
    readonly BirdAnimator _animator;
    Vector3 _heading;                       // meters per second, while it leaves

    protected Bird Bird { get; }

    /// <summary>Nobody sees it before it has come in, or after it has left.</summary>
    public bool IsHere { get; private set; }
    public bool IsSitting => Bird.Mode == BirdMode.Perched;
    public Vector3 Position => Bird.Position;

    /// <param name="scale">
    /// Its size compared with the species. Without it, the size of all birds here, see <see cref="Stage.BirdSize"/>.
    /// Neither counts if the animals have their real sizes.
    /// </param>
    public SoloBird(Stage stage, BirdSpecies species, Random rng, float? scale = null)
    {
        _animator = new BirdAnimator(stage, rng);
        Bird = new Bird
        {
            Species = species,
            Model = BirdModel.For(species),
            Size = stage.SizeOf(species, scale),
            Shrinkage = stage.ShrinkageOf(species, scale),
            Character = 0.5f,
        };
    }

    /// <param name="yaw">Which way it will face, in radians: 0 is toward the viewer.</param>
    /// <param name="stumbleAt">
    /// Where its feet touch the ground first, if it is to roll the rest of the way to its perch.
    /// </param>
    public void FlyIn(Vector3 from, Vector3 perch, float yaw, float seconds, Vector3? stumbleAt = null)
    {
        IsHere = true;
        Bird.Perch = new Perch(perch, Vector3.UnitY);
        Bird.SittingYaw = yaw;
        Bird.Position = from;
        Bird.Velocity = (perch - from) / seconds * 1.3f;
        Bird.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(Bird.Velocity.X, Bird.Velocity.Z));
        Bird.FlyingBlend = Bird.WingOpenness = Bird.FlapPower = 1;
        Bird.StumbleAt = stumbleAt is { } spot ? spot + new Vector3(0, Bird.FootDrop, 0) : null;
        Bird.Curve = new LandingCurve(from, Bird.Velocity, Bird.StumbleAt ?? Bird.Seat, new Vector3(0, -0.9f, 0),
            seconds);
        Bird.Enter(BirdMode.Land);
    }

    public void LookAt(Vector3 point) => RestingBehavior.LookAt(Bird, point);

    /// <param name="heading">In meters per second.</param>
    public void Leave(Vector3 heading)
    {
        _heading = heading;
        Bird.HeadYawGoal = 0;
        Bird.Velocity = new Vector3(0, 1.5f, 0);
        Bird.Enter(BirdMode.Launch);
    }

    /// <summary>Puts it somewhere at once, standing. For when nobody can see it.</summary>
    protected void Appear(Vector3 feet, float yaw)
    {
        IsHere = true;
        Bird.Perch = new Perch(feet, Vector3.UnitY);
        Bird.Position = Bird.Seat;
        Bird.SittingYaw = yaw;
        Bird.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
    }

    public void Vanish() => IsHere = false;

    public virtual void Update(float dt)
    {
        if (!IsHere) return;
        Bird.ModeTime += dt;
        switch (Bird.Mode)
        {
            case BirdMode.Land:
                float progress = Math.Clamp(Bird.ModeTime / Bird.Curve.Duration, 0, 1);
                Bird.Position = Bird.Curve.PositionAt(progress);
                Bird.Velocity = Bird.Curve.VelocityAt(progress);
                if (progress >= 1) Bird.Enter(Bird.StumbleAt == null ? BirdMode.Perched : BirdMode.Tumble);
                break;
            case BirdMode.Tumble:
                float rolled = Math.Clamp(Bird.ModeTime / Bird.TumbleSeconds, 0, 1);
                Bird.Position = Vector3.Lerp(Bird.StumbleAt ?? Bird.Seat, Bird.Seat, rolled);
                if (rolled >= 1) Bird.Enter(BirdMode.Perched);
                break;
            case BirdMode.Launch or BirdMode.Fly:
                Bird.Velocity += (_heading - Bird.Velocity) * (1 - MathF.Exp(-2.5f * dt));
                Bird.Position += Bird.Velocity * dt;
                break;
        }
        _animator.Animate(Bird, dt);
    }

    protected virtual Gait Gait => Bird.Gait;

    public virtual void Draw(Renderer renderer)
    {
        if (IsHere) renderer.DrawBird(Bird.Species, Bird.Transform, Bird.Pose, Bird.WingRig, Gait, Bird.IsHeadDown);
    }
}
