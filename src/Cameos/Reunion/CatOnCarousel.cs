using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Reunion;

/// <summary>
/// The cat from the farm has a horse on the carousel. It is not here for the ride: it watches the waxwings, and the
/// carousel keeps carrying it away from them.
/// </summary>
sealed class CatOnCarousel(Occasion occasion, int seat) : AnimalGuest(new Cat(), Size, occasion)
{
    const float Size = 0.58f;               // meters per animal unit, as on the farm

    bool _isAboard;
    Vector3 _birds;

    /// <summary>
    /// Watched is not the flock but one place in the middle of it: following a single bird would make it nervous.
    /// </summary>
    public override void Enter(Flock flock) => _birds =
        flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count;

    protected override IEnumerator<Beat> Play()
    {
        TakePose(CatPose.Sit);
        // Nobody sees it get on. That is how cats arrive.
        yield return _ => Occasion.Carousel.IsBehindDrum(seat);
        _isAboard = true;
        OwnBusiness = _birds;
        while (true)
        {
            yield return Stay(5, CatPose.Sit);
            yield return Stay(0.2f, CatPose.Sit with { EyesOpen = 0 }, rate: 30);
        }
    }

    public override void Update(float dt)
    {
        // Where it is and which way it faces is up to the carousel. The rest of the cat only has to know about it.
        var ride = Occasion.Carousel.SaddleOf(seat);
        Spot = ride.Translation;
        Yaw = YawGoal = YawOf(Vector3.TransformNormal(Vector3.UnitZ, ride));
        base.Update(dt);
    }

    protected override void Fidget(float dt) => Animal.TailSwing = 0.10f * MathF.Sin(Time * 2.1f);

    protected override Matrix4x4 Placement => Matrix4x4.CreateScale(Size) * Occasion.Carousel.SaddleOf(seat);

    public override void Draw(Renderer renderer)
    {
        if (_isAboard) base.Draw(renderer);
    }
}
