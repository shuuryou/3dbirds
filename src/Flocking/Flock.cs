using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// Coordinates rest, staggered departures, crossings and landings. FlockGathering creates the birds and Pilot
/// controls individual movement. A fixed seed and time steps reproduce the flight.
/// </summary>
public sealed class Flock
{
    const float RoomForCamera = 2.6f;       // meters; a bird that fills the screen all of a sudden is a fright
    const float AfterSong = 5;              // seconds before they may leave; long enough for a cameo to begin
    const float TimeForAQuarrel = 4;        // seconds; from here on they would rather get ready to leave

    readonly Stage _stage;
    readonly Random _rng;
    readonly PerchMap _perches;
    readonly RoutePlanner _planner;
    readonly Pilot _pilot;
    readonly BirdAnimator _animator;
    readonly float _averageSize;            // meters
    readonly float _speed;                  // the average of all birds, in meters per second
    readonly Formation _formation;
    readonly ParadeHabit? _parades;         // only for birds that do such a thing
    readonly HuddleHabit? _huddles;         // the same
    readonly SeatThieves? _thieves;         // the same
    readonly Choir? _choir;                 // only where there is a stave to sit on
    readonly List<Bird> _visitors = [];     // those who come close to the camera on this crossing
    readonly List<Bird> _others = [];
    Crossing? _crossing;
    Crossing? _visit;                       // the way of the visitors
    float _time;

    public List<Bird> Birds { get; }

    /// <summary>The side the flock is resting on or leaving from: 0 or 1.</summary>
    public int Side { get; private set; }
    public bool Traveling => _crossing != null;
    public int Crossings { get; private set; }
    public float RestLeft { get; private set; }

    /// <summary>Duration of the current crossing, or of the last one while resting.</summary>
    public float TravelTime { get; private set; }

    /// <summary>True while the birds are playing a song. A cameo waits until it is over.</summary>
    public bool IsPerforming => _choir is { IsPerforming: true };

    /// <summary>Whose note has come in this step, see <see cref="Choir"/>.</summary>
    internal (Bird Singer, float Beats)? JustSung => _choir?.JustSung;

    /// <summary>Set to stop the flock leaving again, so a scene (or cameo) can finish on a quiet moment.</summary>
    public bool Hold { get; set; }

    /// <summary>When set, resting birds turn their heads to follow this point.</summary>
    public Vector3? Watch { get; set; }

    /// <param name="sizeFactor">Multiplies the number of birds the scene asks for.</param>
    public Flock(Stage stage, Random rng, float sizeFactor)
    {
        _stage = stage;
        _rng = rng;
        _perches = new PerchMap(stage.SideA, stage.SideB, rng);
        _planner = new RoutePlanner(stage, rng);
        _animator = new BirdAnimator(stage, rng);
        Birds = new FlockGathering(stage, _perches, rng).Gather(sizeFactor);

        _averageSize = Birds.Average(bird => bird.Size);
        // To the birds the camera is something in the air that they fly around, like a tree.
        if (stage.Flight.CloseVisitors > 0)
        {
            float room = RoomForCamera * RoutePlanner.RoomFor(_averageSize);
            stage.Obstacles.Add(new Obstacle(stage.View.Eye, new Vector3(room)));
        }

        _speed = Birds.Average(bird => bird.Species.Flight.Speed);
        _formation = Birds[0].Species.Flight.Formation;
        var steering = new Steering(stage, Birds, _speed, _formation);
        _pilot = new Pilot(stage, _perches, steering, rng, _speed, _formation);
        RestLeft = 4 + 3 * rng.NextSingle();
        if (Birds.Any(bird => bird.Species.Flight.Marches)) _parades = new ParadeHabit(stage, rng);
        if (Birds.Any(bird => bird.Species.Flight.Huddles)) _huddles = new HuddleHabit(rng);
        if (Birds.Any(bird => bird.Species.Flight.StealsSeats)) _thieves = new SeatThieves(_perches, rng);
        if (stage.Tune is { } tune) _choir = new Choir(tune, _perches, rng);
    }

    // ---- The journey --------------------------------------------------------------------------------------

    public void Update(float dt)
    {
        _time += dt;
        _choir?.Update(dt);
        if (_crossing != null)
        {
            TravelTime += dt;
            _crossing.MoveLeader(_others, TravelTime, dt);
            _visit?.MoveLeader(_visitors, TravelTime, dt);
            if (Birds.All(bird => bird.Mode == BirdMode.Perched && bird.Side != Side)) Arrive();
        }
        else
        {
            RestLeft -= dt;
            _huddles?.Update(Birds, dt);
            _thieves?.Update(Birds, mayBegin: !Hold && RestLeft > TimeForAQuarrel, dt);
            bool isParade = _parades is { IsOn: true };
            if (!Hold || isParade) _parades?.Update(Birds, Side, RestLeft, dt);
            if (RestLeft <= 0 && !Hold && !isParade && Birds.All(bird => bird.Mode == BirdMode.Perched))
                Depart(isCalm: true);
        }

        var watched = Watch ?? _choir?.Soloist;
        var moment = new FlockMoment(_time, Side, _crossing, watched, MayHop: Traveling || RestLeft > 1.5f);
        foreach (var bird in Birds)
        {
            bird.ModeTime += dt;
            _pilot.Move(bird, _visitors.Contains(bird) ? moment with { Crossing = _visit } : moment, dt);
            _animator.Animate(bird, dt);
        }
    }

    /// <summary>Ends whatever they were doing together, so that a cameo finds every bird on its own perch.</summary>
    public void EndParade() => _parades?.End();

    /// <param name="isCalm">False if something frightened them. Nobody goes visiting then.</param>
    void Depart(bool isCalm)
    {
        _parades?.Forget();
        _huddles?.Disband(Birds);
        _thieves?.Forget();
        _choir?.Disband();
        TravelTime = 0;
        var route = _planner.Plan(_perches.MiddleOf(Side), _perches.MiddleOf(1 - Side));
        _crossing = new Crossing(route, _formation, _speed);

        // One bird decides; the news travels outward.
        var first = Birds[_rng.Next(Birds.Count)].Position;
        float averageSpacing = Birds.Average(bird => bird.Species.Flight.Spacing);
        float cloudRadius = MathF.Cbrt(Birds.Count) * averageSpacing * 0.75f;
        var order = Birds.OrderBy(bird => Vector3.Distance(bird.Position, first)).ToList();
        for (int i = 0; i < order.Count; i++)
        {
            var bird = order[i];
            bird.PlaceInLine = i;
            bird.DepartureDelay = _formation != Formation.Cloud
                ? _crossing.BehindLeader(i, bird.Species.Flight.Spacing) / _speed * 1.05f + _rng.NextSingle() * 0.25f
                : Vector3.Distance(bird.Position, first) * 0.09f + _rng.NextSingle() * 1.3f;
            bird.AirTime = 0;
            bird.PlaceInCloud = RandomInUnitBall() * new Vector3(1.35f, 0.6f, 1f) * cloudRadius;
        }
        SendVisitors(order, isCalm);
        if (isCalm) _choir?.Audition(_others, from: Side, Birds.Count);
        foreach (var bird in Birds)
        {
            // Nobody leaves without the other.
            if (bird.Partner is { } partner) bird.DepartureDelay = partner.DepartureDelay + 0.2f;
        }
    }

    /// <summary>The first few of the line take the way past the camera, one behind the other.</summary>
    void SendVisitors(List<Bird> order, bool isCalm)
    {
        // Two crossings out of three. With every second one they would always come from the same side.
        bool isTheirTurn = isCalm && Crossings % 3 != 1;
        // Birds of their real size are hard to see from afar, so more of them drop by.
        int wanted = _stage.Flight.CloseVisitors * (_stage.HasRealSizes ? 2 : 1);
        int count = isTheirTurn ? Math.Min(wanted, order.Count / 2) : 0;
        _visitors.Clear();
        _visitors.AddRange(order.Take(count));
        _others.Clear();
        _others.AddRange(Birds.Except(_visitors));
        if (count == 0) return;
        var route = _planner.PlanCloserLook(_perches.MiddleOf(Side), _perches.MiddleOf(1 - Side), _averageSize);
        _visit = new Crossing(route, Formation.Line, _speed, audience: _stage.View.Eye);
    }

    /// <summary>Picks points in a box until one falls inside the ball; that spreads them evenly.</summary>
    Vector3 RandomInUnitBall()
    {
        while (true)
        {
            var point = new Vector3(_rng.NextSingle(), _rng.NextSingle(), _rng.NextSingle()) * 2 - Vector3.One;
            if (point.LengthSquared() <= 1) return point;
        }
    }

    /// <summary>
    /// Something frightening happens at a point: every bird that is still sitting on this side bursts away from it,
    /// all at once instead of in a ripple. Then the flock gathers and crosses as usual, even if it was told to Hold.
    /// </summary>
    public void Scare(Vector3 danger)
    {
        if (_crossing == null) Depart(isCalm: false);
        foreach (var bird in Birds)
        {
            bool isResting = bird.Side == Side && bird.Mode is BirdMode.Perched or BirdMode.Hop;
            bool isOnItsWayToASeat = bird.Side == Side && bird.Mode == BirdMode.Land;
            if (isOnItsWayToASeat) _pilot.BreakOffLanding(bird);
            if (!isResting) continue;
            var away = (bird.Position - danger) with { Y = 0 };
            // Fright spreads much faster than a bird can fly, but the nearest are still just ahead.
            bird.DepartureDelay = away.Length() * 0.012f + _rng.NextSingle() * 0.15f;
            var direction = Vector3.Normalize(away + new Vector3(1e-3f, 0, 0));
            var outward = bird.Perch.Outward with { Y = 0 };
            float climb = 0.75f + 0.4f * _rng.NextSingle();
            bird.Escape = (direction * 0.55f + outward * 0.25f + Vector3.UnitY * climb) * _speed;
        }
    }

    void Arrive()
    {
        _crossing = null;
        _visit = null;
        _visitors.Clear();
        Side = 1 - Side;
        Crossings++;
        var plan = _stage.Flight;
        RestLeft = plan.MinRest + (plan.MaxRest - plan.MinRest) * _rng.NextSingle();
        _choir?.Begin();
        if (_choir is { IsPerforming: true } choir) RestLeft = MathF.Max(RestLeft, choir.Length + AfterSong);
    }
}
