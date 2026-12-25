using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;

namespace Birds3D.Flocking;

/// <summary>
/// Birds that march up and down in step, all with their heads going left and right at the same moment. Flamingos do
/// this for weeks before they breed, by the hundred, and nobody laughs.
/// <para>
/// Every bird stays on its perch, so whoever moves the perches moves the birds. The perch that it claimed on the
/// scenery stays reserved, and <see cref="Dismiss"/> sends everybody back to it on foot.
/// </para>
/// </summary>
public sealed class Parade
{
    const float FlagSeconds = 0.95f;        // for one look to the left and one to the right
    const float FlagAngle = 1.15f;          // radians
    const float Arrived = 0.04f;            // meters
    const float CatchUpSpeed = 0.5f;        // meters per second, on top of the marching speed
    const float LongestStride = 1.7f;       // compared with an ordinary step

    readonly record struct Member(Bird Bird, Perch Home, Vector3 Place);

    readonly Stage _stage;
    readonly List<Member> _members = [];
    readonly Vector3[] _behind;             // meters from the place in the line to where the bird really is
    readonly Vector3 _along;                // length 1: the direction of the strip
    readonly float _stride;                 // meters per step; the same for all, whatever their size
    readonly float _longerSteps;            // compared with an ordinary step
    float _distance;                        // how far they have come from where they lined up
    float _share;                           // 0 stands, 1 marches
    float _time;
    bool _isMarching;

    /// <summary>1 or -1: along the strip, or back.</summary>
    public int Heading { get; private set; }

    /// <summary>How many steps they have made since the start; the feet of all of them follow from this.</summary>
    public float Steps { get; private set; }

    /// <summary>Radians that every head is turned aside: a sharp flick, then a moment of stillness.</summary>
    public float Flag => FlagAt(_time);

    /// <summary>The same as it was a moment ago, for somebody who has to look first how it is done.</summary>
    public float FlagAgo(float seconds) => FlagAt(_time - seconds);

    public IEnumerable<Bird> Birds => _members.Select(member => member.Bird);

    /// <summary>Calls the nearest birds to a strip of open ground, in one or more rows.</summary>
    /// <param name="start">Where the middle of the group lines up, as a share of the strip.</param>
    /// <param name="heading">1 faces along the strip, -1 back.</param>
    /// <param name="gap">Meters between neighbors.</param>
    public Parade(Stage stage, IEnumerable<Bird> flock, (Vector3 From, Vector3 To) strip, int count, int rows,
        float start, int heading, float gap)
    {
        _stage = stage;
        _along = Vector3.Normalize(strip.To - strip.From);
        Heading = heading;
        var middle = Vector3.Lerp(strip.From, strip.To, start);
        var birds = flock
            .Where(bird => bird.Species.Flight.WalkingSpeed > 0)
            .OrderBy(bird => Vector3.Distance(bird.Position, middle))
            .Take(count)
            .OrderBy(bird => Vector3.Dot(bird.Position, _along))        // nobody has to cross anybody else's path
            .ToList();
        // Smaller birds keep up by making longer steps, not more of them.
        float shrinkage = birds.Select(bird => bird.Shrinkage).DefaultIfEmpty(1).Average();
        _longerSteps = Math.Clamp(1 / shrinkage, 1, LongestStride);
        _stride = Gait.StepLength * _longerSteps * birds.Select(bird => bird.Size).DefaultIfEmpty(1).Average();

        int columns = (birds.Count + rows - 1) / rows;
        for (int i = 0; i < birds.Count; i++)
        {
            float column = i / rows - (columns - 1) / 2f + (i % rows) * 0.4f;   // the rows are staggered a little
            float row = i % rows - (rows - 1) / 2f;
            var place = middle + _along * (column * gap) + new Vector3(0, 0, row * gap);
            _members.Add(new Member(birds[i], birds[i].Perch, place));
        }
        _behind = new Vector3[_members.Count];
    }

    float FlagAt(float time) => FlagAngle * Math.Clamp(2.5f * MathF.Sin(time * MathF.Tau / FlagSeconds), -1, 1);

    static float YawOf(Vector3 direction) => MathF.Atan2(direction.X, direction.Z);

    /// <summary>Where the last one stands, seen from the start of the strip.</summary>
    public Vector3 EndOfLine => PlaceOf(_members.Count - 1);

    Vector3 PlaceOf(int number) => OnBed(_members[number].Place + _along * _distance);

    Vector3 OnBed(Vector3 point) => _stage.OnGround(point.X, point.Z);

    // ---- Orders -------------------------------------------------------------------------------------------

    /// <summary>
    /// Everybody walks to its place in the line. Call every frame, until it answers that all are there.
    /// </summary>
    public bool Assemble()
    {
        bool isComplete = true;
        for (int i = 0; i < _members.Count; i++)
        {
            var bird = _members[i].Bird;
            bird.IsUnderOrders = true;
            bird.RestsLeg = false;
            bird.FeedingLeft = 0;
            bird.HeadYawGoal = 0;
            bird.Perch = new Perch(PlaceOf(i), Vector3.UnitY);
            var way = (bird.Seat - bird.Position) with { Y = 0 };
            bool isThere = way.Length() < Arrived;
            bird.SittingYaw = YawOf(isThere ? _along * Heading : way);
            isComplete &= isThere;
        }
        return isComplete;
    }

    /// <summary>
    /// All feet and all heads at once. A speed of 0 lets them come to a halt. Nobody has to wait for
    /// <see cref="Assemble"/> to finish: whoever is still on the way closes the gap while marching.
    /// </summary>
    /// <param name="speed">Meters per second.</param>
    /// <param name="flags">Whether the heads go left and right as well.</param>
    public void March(float dt, float speed, bool flags = true)
    {
        if (!_isMarching) SeeWhoIsLate();
        _isMarching = true;
        _time += dt;
        _share = Mathematics.EaseToward(_share, speed > 0 ? 1 : 0, rate: 9, dt);
        float moved = speed * _share * dt;
        _distance += moved * Heading;
        Steps += moved / _stride;
        for (int i = 0; i < _members.Count; i++)
        {
            var bird = _members[i].Bird;
            _behind[i] = Shorten(_behind[i], CatchUpSpeed * dt);
            bird.Perch = new Perch(OnBed(PlaceOf(i) + _behind[i]), Vector3.UnitY);
            bird.Position = bird.Seat;
            bird.StepsWalked = Steps;
            bird.Stride = _longerSteps;
            bird.WalkShare = _share;
            bird.SittingYaw = YawOf(_along * Heading);
            bird.HeadYawGoal = flags ? Flag : 0;
        }
    }

    void SeeWhoIsLate()
    {
        for (int i = 0; i < _members.Count; i++)
            _behind[i] = (_members[i].Bird.Position - PlaceOf(i)) with { Y = 0 };
    }

    static Vector3 Shorten(Vector3 way, float meters)
    {
        float length = way.Length();
        return length <= meters ? Vector3.Zero : way * (1 - meters / length);
    }

    public void TurnAround() => Heading = -Heading;

    /// <summary>Everybody at the same moment, though not everybody the same leg.</summary>
    public void StandOnOneLeg(bool isOn)
    {
        foreach (var bird in Birds)
            bird.RestsLeg = isOn;
    }

    /// <summary>Everybody back to its own place, on foot.</summary>
    public void Dismiss()
    {
        foreach (var (bird, home, _) in _members)
        {
            bird.IsUnderOrders = false;
            bird.Stride = 1;
            bird.Perch = home;
            bird.HeadYawGoal = 0;
            bird.SittingYaw = YawOf(bird.Seat - bird.Position);
        }
    }
}
