using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// One member of a family that runs across a road in single file, and after a while comes back. They know how it is
/// done: stop at the edge, look left, look right, look left again, and only then go, without stopping on the way.
/// <para>
/// Nobody follows anybody. Every bird runs the same path by the same timetable, only a little later than the one in
/// front, and that cannot go wrong: they never bump into each other and never get lost.
/// </para>
/// </summary>
public sealed class RunningFamily : SoloBird
{
    const float PauseBetweenRuns = 22;      // seconds out of sight
    const float Speed = 1.7f;               // meters per second
    const float SizeOfFamily = 0.62f;       // a quail reaches up to a knee, not to a belt
    const float MostSteps = 16;             // per second; with more the legs of a real chick seem to stand still

    // At the edge of the road
    const float OneLook = 0.8f;             // seconds
    const float HaltSeconds = 4 * OneLook;  // three looks, and a moment to be sure
    const float LookAside = 1.3f;           // radians

    /// <summary>The way, and where on it the leader stops: on the way there, and on the way back.</summary>
    sealed record Trip(Footpath Path, float HaltThere, float HaltBack, float LengthOfFamily);

    readonly Trip _trip;
    readonly float _behind;                 // meters behind the one in front
    float _time;
    float _along;                           // meters it has run

    /// <param name="behind">How far it runs behind the leader, in meters.</param>
    /// <param name="start">Seconds until the leader sets off for the first time.</param>
    RunningFamily(Stage stage, BirdSpecies species, Trip trip, float behind, float start)
        : base(stage, species, stage.Rng, SizeOfFamily)
    {
        _trip = trip;
        _behind = behind;
        _time = -start;
        Vanish();
    }

    /// <param name="chicks">They run between the two parents.</param>
    /// <param name="path">Both ends should be out of the picture, because there they appear and vanish.</param>
    /// <param name="nearEdge">Which point of the path is at the edge of the road, on this side.</param>
    /// <param name="farEdge">And on the other side, for the way back.</param>
    public static void Add(Stage stage, BirdSpecies parent, BirdSpecies chick, int chicks, Vector3[] path,
        int nearEdge, int farEdge, float start)
    {
        List<(BirdSpecies Species, float Behind)> family = [(parent, 0)];
        float behind = 0.95f;
        for (int i = 0; i < chicks; i++)
        {
            family.Add((chick, behind));
            behind += stage.Between(0.42f, 0.62f);
        }
        behind += 0.35f;
        family.Add((parent, behind));

        float size = SizeOfFamily * stage.ShrinkageOf(parent, SizeOfFamily);
        var footpath = new Footpath(stage, path);
        var trip = new Trip(footpath, footpath.DistanceTo(nearEdge), footpath.Length - footpath.DistanceTo(farEdge),
            behind * size);
        foreach (var (species, place) in family)
            stage.Loners.Add(new RunningFamily(stage, species, trip, place * size, start));
    }

    public override void Update(float dt)
    {
        _time += dt;
        float length = _trip.Path.Length;
        float runSeconds = (length + _trip.LengthOfFamily) / Speed + HaltSeconds;
        float roundSeconds = runSeconds + PauseBetweenRuns;
        int round = (int)MathF.Floor(_time / roundSeconds);
        float sinceStart = _time - round * roundSeconds;
        bool goesBack = round % 2 == 1;
        float untilHalt = (goesBack ? _trip.HaltBack : _trip.HaltThere) / Speed;

        // The timetable: run, stand, run.
        float halted = Math.Clamp(sinceStart - untilHalt, 0, HaltSeconds);
        float along = (sinceStart - halted) * Speed - _behind;
        if (_time < 0 || along <= 0 || along >= length)
        {
            _along = 0;
            Vanish();
            return;
        }
        Run(goesBack, along, dt);
        Bird.HeadYawGoal = halted is > 0 and < HaltSeconds ? LookForCars(halted) : 0;
        base.Update(dt);
    }

    void Run(bool goesBack, float along, float dt)
    {
        Vector3 PlaceAt(float meters) => _trip.Path.PlaceAt(goesBack ? _trip.Path.Length - meters : meters);

        float step = _along == 0 ? 0 : MathF.Max(along - _along, 0);
        _along = along;
        var place = PlaceAt(along);
        var ahead = PlaceAt(along + 0.1f) - PlaceAt(along - 0.1f);
        Appear(place, MathF.Atan2(ahead.X, ahead.Z));

        Bird.WalkShare = Mathematics.EaseToward(Bird.WalkShare, step > 0 ? 1 : 0, rate: 12, dt);
        Bird.Stride = 1.25f;
        Bird.Running = 1;
        Bird.StepsWalked += MathF.Min(step / (Gait.StepLength * Bird.Stride * Bird.Size), MostSteps * dt);
    }

    /// <summary>
    /// Left, right, left. The leader begins, and the others do as they see it done, each a little later than the one in
    /// front.
    /// </summary>
    /// <param name="halted">Seconds since they stopped.</param>
    float LookForCars(float halted)
    {
        const float laterPerMeter = 0.15f;  // seconds
        float look = (halted - _behind * laterPerMeter) / OneLook;
        return look switch
        {
            < 0.15f => 0,
            < 1 => LookAside,
            < 2 => -LookAside,
            < 3 => LookAside,
            _ => 0,
        };
    }
}
