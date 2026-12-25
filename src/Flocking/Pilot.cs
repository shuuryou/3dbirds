using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>What a bird needs to know about its flock at this moment.</summary>
/// <param name="Time">Seconds since the scene started.</param>
/// <param name="Side">Where the flock is resting, or leaving from: 0 or 1.</param>
/// <param name="Crossing">The journey they are on, or null while they rest.</param>
/// <param name="Watch">Something that everybody looks at.</param>
/// <param name="MayHop">False just before departure, when nobody should start something new.</param>
public readonly record struct FlockMoment(float Time, int Side, Crossing? Crossing, Vector3? Watch, bool MayHop);

/// <summary>
/// Moves one bird through its day: sit, take off, fly along, land, and sit again. The <see cref="Flock"/> decides when
/// they all go; from there on every bird looks after itself.
/// </summary>
public sealed class Pilot
{
    const float LaunchSeconds = 0.9f;
    const float LandingDistance = 11;       // meters from the end of the route
    const float LandingDistanceOnWater = 16;

    readonly Stage _stage;
    readonly PerchMap _perches;
    readonly Steering _steering;
    readonly Random _rng;
    readonly float _speed;                  // of the whole flock, in meters per second
    readonly Formation _formation;
    readonly RestingBehavior _resting;
    readonly Stumbling _stumbling;
    readonly Swimming _swimming;

    /// <param name="speed">Of the whole flock, in meters per second.</param>
    public Pilot(Stage stage, PerchMap perches, Steering steering, Random rng, float speed, Formation formation)
    {
        _stage = stage;
        _perches = perches;
        _steering = steering;
        _rng = rng;
        _speed = speed;
        _formation = formation;
        _resting = new RestingBehavior(stage, perches, rng);
        _stumbling = new Stumbling(stage, _resting, rng);
        _swimming = new Swimming(perches, _resting, rng);
    }

    public void Move(Bird bird, FlockMoment moment, float dt)
    {
        switch (bird.Mode)
        {
            case BirdMode.Perched:
                Rest(bird, moment, dt);
                break;
            case BirdMode.Hop:
            case BirdMode.Land:
                FollowCurve(bird);
                break;
            case BirdMode.Tumble:
                if (_stumbling.Roll(bird)) Settle(bird);
                break;
            case BirdMode.Ski:
                if (Swimming.Ski(bird, dt)) Settle(bird);
                break;
            case BirdMode.Launch when moment.Crossing is { } crossing:
                Launch(bird, crossing.Route, dt);
                break;
            case BirdMode.Fly when moment.Crossing is { } crossing:
                Fly(bird, crossing, moment, dt);
                break;
        }
    }

    void Rest(Bird bird, FlockMoment moment, float dt)
    {
        if (bird.Perch.IsAfloat) Swimming.Paddle(bird, dt);
        else if (bird.Species.Flight.WalkingSpeed > 0) _resting.Walk(bird, dt);
        else bird.Position = bird.Seat;
        bird.Velocity = Vector3.Zero;
        if (moment.Crossing is { } crossing && bird.Side == moment.Side)
            WaitForDeparture(bird, crossing.Route, dt);
        else if (bird.IsUnderOrders)
            return;
        else if (moment.Watch is { } point)
            Stare(bird, point);
        else if (bird.Perch.IsAfloat)
            _swimming.PassTime(bird, dt, moment.MayHop);
        else
            _resting.Fidget(bird, dt, moment.MayHop);
    }

    static void Stare(Bird bird, Vector3 point)
    {
        bird.FeedingLeft = 0;
        RestingBehavior.LookAt(bird, point);
    }

    void WaitForDeparture(Bird bird, Route route, float dt)
    {
        const float headUp = 0.8f;          // seconds; whoever has its head in the water needs a moment
        bird.DepartureDelay -= dt;
        if (bird.DepartureDelay < headUp) bird.FeedingLeft = 0;
        if (bird.DepartureDelay < 0.25f)
        {
            bird.HeadYawGoal = 0;
            bird.Peck = 0;
        }
        if (bird.DepartureDelay <= 0) TakeOff(bird, route);
    }

    /// <summary>A jump: partly along the route, partly away from the perch, and mostly up.</summary>
    void TakeOff(Bird bird, Route route)
    {
        _perches.Release(bird);
        bird.Enter(BirdMode.Launch);
        bird.WalkShare = 0;
        bird.Stride = 1;
        bird.WakeSpeed = bird.PaddlingSpeed = 0;
        bird.IsUnderOrders = false;
        if (bird.Escape is { } escape)
        {
            bird.Velocity = escape * 0.55f;
            return;
        }
        var toRoute = (route.PointAt(9) - bird.Position) with { Y = 0 };
        var ahead = Vector3.Normalize(toRoute + new Vector3(1e-3f, 0, 0));
        var outward = bird.Perch.Outward;
        outward.Y = MathF.Max(outward.Y, 0);
        bird.Velocity = (ahead * 0.35f + outward * 0.35f + Vector3.UnitY * 0.55f) * _speed * 0.42f;
    }

    /// <summary>It was about to sit down, but this is no longer a good place. From here on it goes along.</summary>
    public void BreakOffLanding(Bird bird)
    {
        _perches.Release(bird);
        bird.IsUnderOrders = false;
        bird.AirTime = 0;
        bird.Enter(BirdMode.Launch);
    }

    void Launch(Bird bird, Route route, float dt)
    {
        var ahead = Vector3.Normalize(route.PointAt(8) + new Vector3(0, 1, 0) - bird.Position);
        // First get away from the cat; where to go is a question for later.
        var wanted = bird.Escape ?? ahead * _speed * 0.9f + new Vector3(0, 1.2f, 0);
        bird.Acceleration = (wanted - bird.Velocity) * 2.2f;
        Accelerate(bird, dt);
        bird.AirTime += dt;
        if (bird.ModeTime <= LaunchSeconds) return;
        bird.Escape = null;
        bird.Enter(BirdMode.Fly);
    }

    void Fly(Bird bird, Crossing crossing, FlockMoment moment, float dt)
    {
        bird.AirTime += dt;
        bird.Haste = crossing.HasteAt(bird.Position);
        var (goal, hasArrived) = crossing.GoalFor(bird, moment.Time);
        bird.Acceleration = _steering.Steer(bird, goal, moment.Time);
        Accelerate(bird, dt);
        KeepFlyingSpeed(bird);

        float landingDistance = bird.Species.Flight.SwimmingSpeed > 0 ? LandingDistanceOnWater : LandingDistance;
        bool isClose = Vector3.Distance(bird.Position, crossing.Route.End) < landingDistance;
        bool isTimeToLand = hasArrived && isClose || bird.AirTime > crossing.MaxAirTime;
        if (!isTimeToLand || bird.IsWaitingItsTurn) return;

        // Not all at once: a chance per second, scaled by dt so the frame rate makes no difference.
        float landingsPerSecond = _formation == Formation.Line ? 3.5f : 1.8f;
        if (_rng.NextSingle() < dt * landingsPerSecond) StartLanding(bird, side: 1 - moment.Side);
    }

    /// <summary>
    /// Acceleration changes the velocity, velocity changes the position: all of physics that we need.
    /// </summary>
    void Accelerate(Bird bird, float dt)
    {
        bird.Velocity += bird.Acceleration * dt;
        bird.Position += bird.Velocity * dt;
        float lowest = LowestPosition(bird);
        if (bird.Position.Y >= lowest) return;
        bird.Position.Y = lowest;
        bird.Velocity.Y = MathF.Max(bird.Velocity.Y, 0.5f);
    }

    /// <summary>Too slow and it would fall, too fast and it would look like a jet.</summary>
    void KeepFlyingSpeed(Bird bird)
    {
        float speed = bird.Velocity.Length();
        float slowest = _speed * bird.Haste * 0.6f;
        float fastest = _speed * 1.4f;
        if (speed < slowest || speed > fastest)
            bird.Velocity *= Math.Clamp(speed, slowest, fastest) / MathF.Max(speed, 1e-3f);
    }

    void StartLanding(Bird bird, int side)
    {
        _perches.Claim(bird, side, bird.PromisedPerch ?? _perches.FindFree(side, bird.Position));
        bird.PromisedPerch = null;

        bird.StumbleAt = _stumbling.Plan(bird);
        bird.SkiFrom = _swimming.Plan(bird);

        // Come in from outside and above, slowing all the way.
        var inward = -new Vector3(bird.Perch.Outward.X, 0, bird.Perch.Outward.Z);
        var touchDown = (inward * 0.6f + new Vector3(0, -0.45f, 0)) * _speed * 0.28f;
        if (bird.SkiFrom is { } heels) touchDown = Swimming.TouchDownVelocity(bird, heels);
        var end = bird.SkiFrom ?? bird.StumbleAt ?? bird.Seat;
        float distance = Vector3.Distance(bird.Position, end);
        float duration = Math.Clamp(1.75f * distance / MathF.Max(bird.Velocity.Length(), 1), 1.0f, 4.5f);
        bird.Curve = new LandingCurve(bird.Position, bird.Velocity, end, touchDown, duration);
        bird.Enter(BirdMode.Land);

        // Finish facing roughly the way it came in, unless this perch decides that.
        if (bird.Perch.Facing != null || bird.StumbleAt != null || bird.SkiFrom != null) return;
        var approach = (bird.Seat - bird.Position) with { Y = 0 };
        if (approach.Length() > 1)
            bird.SittingYaw = MathF.Atan2(approach.X, approach.Z) + (_rng.NextSingle() - 0.5f) * 1.6f;
    }

    void FollowCurve(Bird bird)
    {
        float progress = Math.Clamp(bird.ModeTime / bird.Curve.Duration, 0, 1);
        var oldVelocity = bird.Velocity;
        bird.Position = bird.Curve.PositionAt(progress);
        bird.Position.Y = MathF.Max(bird.Position.Y, LowestPosition(bird));
        bird.Velocity = bird.Curve.VelocityAt(progress);
        bird.Acceleration = (bird.Velocity - oldVelocity) * 4;
        if (progress < 1) return;
        if (bird.Mode == BirdMode.Land && bird.StumbleAt != null) bird.Enter(BirdMode.Tumble);
        else if (bird.Mode == BirdMode.Land && bird.SkiFrom != null) bird.Enter(BirdMode.Ski);
        else Settle(bird);
    }

    void Settle(Bird bird)
    {
        bird.Enter(BirdMode.Perched);
        bird.StumbleAt = null;
        bird.SkiFrom = null;
        bird.Position = bird.Seat;
        bird.Velocity = Vector3.Zero;
        bird.IdleTimer = 0.4f + _rng.NextSingle() * 2;
        bird.HeadYawGoal = 0;
    }

    /// <summary>The height at which its feet touch the ground, or its belly the water if it can swim.</summary>
    float LowestPosition(Bird bird)
    {
        float onGround = _stage.Ground(bird.Position.X, bird.Position.Z) + bird.FootDrop;
        return bird.Species.Flight.SwimmingSpeed > 0 && _stage.Water is { } water
            ? MathF.Max(onGround, water.Level + bird.Species.Shape.FloatHeight * bird.Size)
            : onGround;
    }
}
