using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos;

/// <summary>
/// The starlings have looked at that mill for years. This evening they show it how it is done: they rise, and hang in
/// the sky as a mill of starlings, with sails that turn. One of them is late, as always. Then they get carried away.
/// <para>
/// There is no mesh in here at all; the flock is the drawing. The mill is a handful of lines, and the birds spread
/// themselves evenly over all of them, so it works with sixty birds as well as with two hundred.
/// </para>
/// </summary>
public sealed class MillOfStarlings : Cameo
{
    static readonly Vector3 Foot = new(2.5f, 4.2f, -7);     // of the mill in the sky, in meters
    static readonly Vector2 Hub = new(0, 8.6f);             // above the foot; the sails turn about it
    const float Size = 0.97f;

    const float TopSpeed = 14;              // meters per second
    const float UsualTurning = 0.48f;       // radians per second, the same as the real one next door
    const float WildTurning = 2.5f;
    const float ShortestTakeOff = 0.9f;     // seconds

    /// <summary>One line of the drawing, as (x, height). The lines of the sails are seen from the hub.</summary>
    readonly record struct Line(Vector2 From, Vector2 To, bool IsSail)
    {
        public float Length => Vector2.Distance(From, To);
    }

    /// <summary>A bird, its place in the drawing, and the seconds until it gets the idea.</summary>
    sealed class Artist(Bird bird, Vector2 place, bool isOnSail, float delay)
    {
        public Bird Bird => bird;
        public Vector2 Place => place;
        public bool IsOnSail => isOnSail;
        public float Delay { get; set; } = delay;
    }

    static readonly Line[] Drawing = [.. Tower(), .. Sails()];

    readonly List<Artist> _artists = [];
    Random _rng = new(0);
    Flock? _flock;
    Screenplay? _script;
    float _angle;                           // of the sails, in radians; clockwise, as the real ones
    float _turning = UsualTurning;
    bool _isFlungAway;

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => Foot;

    /// <summary>Nobody watches it. They are all in it.</summary>
    public override bool IsNoticed => false;

    // ---- The drawing --------------------------------------------------------------------------------------

    static IEnumerable<Line> Tower()
    {
        Vector2[] outline =
        [
            new(-2.6f, 0), new(-1.45f, 7.7f), new(-1.2f, 8.9f), new(0, 9.7f), new(1.2f, 8.9f), new(1.45f, 7.7f),
            new(2.6f, 0), new(-2.6f, 0),
        ];
        for (int i = 1; i < outline.Length; i++)
            yield return new Line(outline[i - 1], outline[i], IsSail: false);
        yield return new Line(new(-3.7f, 2.5f), new(3.7f, 2.5f), IsSail: false);        // the gallery
    }

    /// <summary>A spar and the outer edge of the cloth, four times. The last line ends at the tip of a sail.</summary>
    static IEnumerable<Line> Sails()
    {
        for (int sail = 0; sail < 4; sail++)
        {
            float turn = sail * MathF.PI / 2;
            yield return new Line(Turn(new(1.0f, 1.6f), turn), Turn(new(1.0f, 5.6f), turn), IsSail: true);
            yield return new Line(Turn(new(0, 0.7f), turn), Turn(new(0, 6.0f), turn), IsSail: true);
        }
    }

    static Vector2 Turn(Vector2 point, float angle) =>
        Vector2.Transform(point, Matrix3x2.CreateRotation(-angle));

    // ---- The cast -----------------------------------------------------------------------------------------

    public override void Start(Stage stage, Random rng) => _rng = rng;

    /// <summary>
    /// Threads the birds on the lines like beads, all at the same distance. The one at the very end is the late one.
    /// </summary>
    public override void Enter(Flock flock)
    {
        _flock = flock;
        _script = new Screenplay(Play());
        float gap = Drawing.Sum(line => line.Length) / flock.Birds.Count;
        var places = new List<(Vector2 Place, bool IsOnSail)>();
        float along = gap / 2;
        foreach (var line in Drawing)
        {
            for (; along < line.Length; along += gap)
                places.Add((Vector2.Lerp(line.From, line.To, along / line.Length), line.IsSail));
            along -= line.Length;
        }

        // Rounding may lose a bead at the end; nobody will notice two birds in one place.
        var first = flock.Birds[_rng.Next(flock.Birds.Count)].Position;
        var order = flock.Birds.OrderBy(bird => bird.Position.Y).ToList();
        for (int i = 0; i < order.Count; i++)
        {
            var (place, isOnSail) = places[Math.Min(i, places.Count - 1)];
            float delay = Vector3.Distance(order[i].Position, first) * 0.07f + 1.2f * _rng.NextSingle();
            _artists.Add(new Artist(order[i], place, isOnSail, delay));
        }
        _artists[^1].Delay = 7.5f;
    }

    // ---- The script ---------------------------------------------------------------------------------------

    IEnumerator<Beat> Play()
    {
        yield return Beats.Wait(12.5f);                                         // everybody finds their place, bar one
        yield return Beats.Slide(4.5f, UsualTurning, WildTurning, speed => _turning = speed);
        yield return Beats.Wait(1.4f);                                          // whee
        _isFlungAway = true;
        yield return Beats.Wait(0.9f);
        ReturnToTheFlock();
    }

    public override void Update(float dt)
    {
        _script?.Play(dt);
        if (Done) return;
        _angle += _turning * dt;
        foreach (var artist in _artists)
            Move(artist, dt);
    }

    /// <summary>
    /// While a flock rests, nobody steers a bird that is in the air. So we may, as long as we move it ourselves. A
    /// spring pulls it to its place, and damping keeps it from swinging past. The damping compares its speed with that
    /// of its place, not with zero, because whoever is part of a sail has to keep up with it.
    /// </summary>
    void Move(Artist artist, float dt)
    {
        const float pull = 7;
        const float damping = 4.2f;
        var bird = artist.Bird;
        artist.Delay -= dt;
        if (artist.Delay > 0) return;
        if (bird.Mode is BirdMode.Perched or BirdMode.Hop) TakeOff(bird);
        if (bird.Mode == BirdMode.Launch && bird.ModeTime > ShortestTakeOff) bird.Enter(BirdMode.Fly);

        if (_isFlungAway)
        {
            bird.Acceleration = Vector3.Zero;               // straight on, the way it was going
        }
        else
        {
            var goal = PlaceInSky(artist, _angle);
            var goalVelocity = (goal - PlaceInSky(artist, _angle - _turning * 0.01f)) / 0.01f;
            float strength = SmoothStep(0, 1.6f, -artist.Delay);        // first up, and then there
            bird.Acceleration = strength * ((goal - bird.Position) * pull - (bird.Velocity - goalVelocity) * damping);
        }
        bird.Velocity += bird.Acceleration * dt;
        float speed = bird.Velocity.Length();
        if (speed > TopSpeed) bird.Velocity *= TopSpeed / speed;
        bird.Position += bird.Velocity * dt;
    }

    void TakeOff(Bird bird)
    {
        bird.Enter(BirdMode.Launch);
        bird.Peck = 0;
        bird.HeadYawGoal = 0;
        bird.Velocity = new Vector3(2 * _rng.NextSingle() - 1, 3.5f, 1.5f * _rng.NextSingle());
    }

    static Vector3 PlaceInSky(Artist artist, float angle)
    {
        var place = artist.IsOnSail ? Hub + Turn(artist.Place, angle) : artist.Place;
        // The sails turn in front of the tower. A flutter of a hand's breadth keeps it alive.
        float inFront = artist.IsOnSail ? 1.6f : 0;
        float flutter = 0.12f * MathF.Sin(angle * 9 + artist.Bird.Character);
        return Foot + Size * new Vector3(place.X, place.Y + flutter, inFront);
    }

    /// <summary>
    /// Their own perches are still reserved. A bird that breaks off its landing gives its perch back, and that is what
    /// Scare does with everybody who is about to land; so for one moment they all are.
    /// </summary>
    void ReturnToTheFlock()
    {
        foreach (var artist in _artists)
            artist.Bird.Enter(BirdMode.Land);
        _flock?.Scare(Foot);
    }

    public override void Draw(Renderer renderer) { }
    public override void Dispose() { }
}
