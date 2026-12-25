using System.Numerics;
using Birds3D.Cameos.People;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species;

namespace Birds3D.Cameos.BreadTime;

/// <summary>
/// The birds of the flock that have come to eat. Each has a place of its own around the old lady, and she throws to
/// everybody: that is not only fair, it also keeps ten pigeons from standing in the same spot. When there is nothing
/// left, they see her home.
/// <para>
/// Every distance that has to do with a bird is in body lengths, and multiplied by the size of the birds that really
/// came. So the scene still fits if somebody decides one day that a pigeon is smaller.
/// </para>
/// </summary>
sealed class HungryGuests(Stage stage, Flock flock, BreadCrumbs crumbs, Random rng)
{
    const float WalkingDistance = 2;        // meters; whoever sits further away flies
    const float LongestDelay = 1.8f;        // seconds until the last of them has got the message
    const float FreeAroundHer = 0.90f;      // meters that they leave between themselves and her
    const float PeckTime = 0.27f;           // seconds until the bill is down
    const float SwallowTime = 0.55f;        // and until it is empty again
    const float StepsPerSecond = 3.4f;      // on the way home; each of them is a nod

    // Body lengths
    const float Reach = 1.7f;               // from its own place to a crumb
    const float FeetToCrumb = 0.55f;        // from there it hits the crumb with its bill
    const float InFrontOfBill = 0.62f;      // where she throws
    const float Scatter = 0.32f;            // how well she throws
    const float Gap = 0.97f;                // between two birds in the line
    const float LineBehind = 1.5f;          // the first of them, behind the little friend

    /// <summary>
    /// Where they stand: degrees from the side of the birds toward us, and body lengths from the edge of the space
    /// that they leave her. The other side is for her little friend, and nobody stands right in front of her.
    /// </summary>
    static readonly (float Angle, float Distance)[] Places =
    [
        (-10, 0.9f), (28, 0.9f), (68, 1.1f),
        (5, 2.3f), (38, 2.3f), (-21, 2.5f), (-6, 3.75f), (14, 3.75f), (32, 3.8f), (2, 5.1f),
    ];

    sealed class Guest
    {
        public required Bird Bird { get; init; }
        public required Vector3 Place { get; init; }
        public float LeavesIn;              // seconds
        public float Pause;                 // seconds until it looks for the next crumb
        public Crumb? Crumb;                // the one it is after
        public float Pecking = -1;          // seconds since it bowed; below zero it has not
    }

    readonly float _size = flock.Birds.Average(bird => bird.Size);      // meters, of a bird like these
    readonly List<Guest> _guests = [];
    Vector3 _host;
    Bird? _onHat;
    Parade? _parade;
    bool _isInLine;

    public bool IsSomebodyOnHat => _onHat is { Mode: BirdMode.Perched };

    // ---- Coming -------------------------------------------------------------------------------------------

    /// <param name="host">Where she is going to stand.</param>
    /// <param name="side">1 if the birds are to the right of her on the screen, -1 for the left.</param>
    public void Invite(Vector3 host, float side)
    {
        _host = host;
        var places = Places
            .Select(place => host + new Vector3(side, 1, 1)
                * Mathematics.OnCircle(place.Angle * MathF.PI / 180, FreeAroundHer + place.Distance * _size))
            .ToList();
        var nearest = flock.Birds
            .Where(bird => bird.Mode == BirdMode.Perched)
            .OrderBy(bird => Vector3.Distance(bird.Position, host))
            .Take(places.Count);
        foreach (var bird in nearest)
        {
            var place = places.MinBy(place => Vector3.Distance(place, bird.Position));
            places.Remove(place);
            bird.IsUnderOrders = true;
            // The first ones sit closest. The news travels, and so do they.
            float delay = LongestDelay * _guests.Count / Places.Length + 0.3f * rng.NextSingle();
            _guests.Add(new Guest { Bird = bird, Place = place, LeavesIn = delay });
        }
    }

    /// <summary>Where to throw: one for everybody, right in front of the bill, and none for the little one.</summary>
    public IEnumerable<Vector3> WhereToThrow()
    {
        foreach (var guest in _guests)
        {
            var towardHer = Vector3.Normalize((_host - guest.Place) with { Y = 0 });
            var aside = Mathematics.OnCircle(rng.NextSingle() * MathF.Tau, Scatter * _size * rng.NextSingle());
            yield return guest.Place + towardHer * InFrontOfBill * _size + aside;
        }
    }

    // ---- Every frame --------------------------------------------------------------------------------------

    /// <summary>For as long as they are at table.</summary>
    public void Update(float dt, Vector3 herHead)
    {
        if (_parade != null) return;
        foreach (var guest in _guests)
        {
            if (guest.LeavesIn > 0)
            {
                RestingBehavior.LookAt(guest.Bird, herHead);
                guest.LeavesIn -= dt;
                if (guest.LeavesIn <= 0) SetOff(guest);
            }
            else if (guest.Bird.Mode == BirdMode.Perched)
            {
                Dine(guest, herHead, dt);
            }
        }
    }

    void SetOff(Guest guest)
    {
        var bird = guest.Bird;
        bool isOnGround = MathF.Abs(bird.Perch.Position.Y - stage.Ground(bird.Position.X, bird.Position.Z)) < 0.05f;
        if (isOnGround && Vector3.Distance(bird.Perch.Position, guest.Place) < WalkingDistance)
            bird.Perch = new Perch(guest.Place, Vector3.UnitY);
        else
            bird.FlyTo(guest.Place);
        Face(bird, _host);
    }

    static void Face(Bird bird, Vector3 point) =>
        bird.SittingYaw = MathF.Atan2(point.X - bird.Position.X, point.Z - bird.Position.Z);

    /// <summary>Look for a crumb, go there, peck, swallow, look for a crumb.</summary>
    void Dine(Guest guest, Vector3 herHead, float dt)
    {
        var bird = guest.Bird;
        var way = (bird.Seat - bird.Position) with { Y = 0 };
        bool isWalking = way.Length() > 0.06f;
        if (guest.Pecking >= 0) Peck(guest, dt);
        else if (isWalking)
        {
            bird.HeadYawGoal = 0;
            Face(bird, bird.Seat);
        }
        else if (guest.Crumb is { } crumb)
        {
            Face(bird, crumb.Position);
            bird.HeadYawGoal = 0;
            bird.Peck = 1;
            guest.Pecking = 0;
        }
        else
        {
            RestingBehavior.LookAt(bird, herHead);
            guest.Pause -= dt;
            if (guest.Pause <= 0) LookForCrumb(guest);
        }
    }

    void LookForCrumb(Guest guest)
    {
        guest.Crumb = crumbs.Take(guest.Place, Reach * _size);
        if (guest.Crumb is not { } crumb) return;
        var bird = guest.Bird;
        var feet = bird.Perch.Position;
        var way = (crumb.Position - feet) with { Y = 0 };
        float distance = way.Length();
        float walk = distance - FeetToCrumb * bird.Size;
        // Forward only. For a crumb between its toes a bow will do.
        if (walk <= 0.06f) return;
        var stop = feet + way / distance * walk;
        bird.Perch = new Perch(stage.OnGround(stop.X, stop.Z), Vector3.UnitY);
    }

    void Peck(Guest guest, float dt)
    {
        guest.Pecking += dt;
        if (guest.Crumb is { } crumb && guest.Pecking > PeckTime) crumb.Position = guest.Bird.BillTip;
        if (guest.Pecking < SwallowTime) return;
        if (guest.Crumb is { } eaten) crumbs.Eat(eaten);
        guest.Crumb = null;
        guest.Pecking = -1;
        guest.Pause = 0.25f + 0.5f * rng.NextSingle();
    }

    // ---- The one on the hat -------------------------------------------------------------------------------

    /// <summary>How much of a hat is left under it: a real pigeon weighs next to nothing, ours are a handful.</summary>
    public float WeightOnHat => Math.Clamp((_onHat?.Size ?? 0) * 1.45f, 0, 1);

    /// <summary>
    /// One of them has found a better view of the bread. Ask again until <see cref="IsSomebodyOnHat"/>: at first they
    /// may all have their mouths full. Always answers false, which in a script means "not yet".
    /// </summary>
    public bool SendOneToHat(Person lady)
    {
        if (_onHat != null) return false;
        var guest = _guests
            .Where(guest => guest.Bird.Mode == BirdMode.Perched && guest.LeavesIn <= 0 && guest.Crumb == null)
            .MinBy(guest => guest.Bird.Size);
        if (guest == null) return false;
        _guests.Remove(guest);
        _onHat = guest.Bird;
        _onHat.HeadYawGoal = 0;
        _onHat.FlyTo(lady.TopOfHat);
        return false;
    }

    /// <summary>
    /// Whoever moves the perch moves the bird. Its position goes along at once, because a pigeon that is not where its
    /// perch is would start to walk there, and there is no pavement up here.
    /// </summary>
    public void CarryOnHat(Person lady)
    {
        if (_onHat is not { } bird) return;
        bird.Perch = new Perch(lady.TopOfHat, Vector3.UnitY);
        if (bird.Mode == BirdMode.Perched)
        {
            bird.Position = bird.Seat;
            bird.SittingYaw = lady.Yaw;
        }
        else
        {
            bird.Curve = bird.Curve with { End = bird.Seat };
            bird.SittingYaw = lady.Yaw;
        }
    }

    // ---- Going home ---------------------------------------------------------------------------------------

    /// <summary>They fall in behind her, in a line, without a word.</summary>
    /// <param name="home">The direction in which she is going to walk, length 1.</param>
    public void FallIn(Vector3 lady, Vector3 home)
    {
        const float halfStrip = 12;
        foreach (var guest in _guests)
        {
            if (guest.Crumb is { } crumb) crumbs.Eat(crumb);
            guest.Crumb = null;
        }
        float halfLine = (_guests.Count - 1) * Gap * _size / 2;
        float behindHer = FreeAroundHer + LineBehind * _size + halfLine;
        float start = 0.5f - behindHer / (2 * halfStrip);
        var strip = (lady - home * halfStrip, lady + home * halfStrip);
        _parade = new Parade(stage, _guests.Select(guest => guest.Bird), strip,
            _guests.Count, rows: 1, start, heading: 1, Gap * _size);
    }

    /// <summary>Until all of them stand in the line, but not for ever. Slow legs need a moment.</summary>
    public Beat WaitForLine(float longest) => dt =>
    {
        longest -= dt;
        return longest <= 0 || _parade is not { } parade || parade.Assemble();
    };

    /// <summary>
    /// In meters per second. Short legs make short steps, so for small birds she goes slower. She would.
    /// </summary>
    public float ComfortableSpeed => MathF.Min(StepsPerSecond * Gait.StepLength * _size, 1.1f);

    /// <summary>Call every frame from then on, with the speed at which she walks.</summary>
    public void Follow(float dt, float speed)
    {
        if (_parade is not { } parade) return;
        if (!_isInLine && speed == 0)
        {
            parade.Assemble();
            return;
        }
        _isInLine = true;               // or nearly; whoever is late closes the gap on the way
        parade.March(dt, speed, flags: false);
    }

    /// <summary>That was it for today. The whole flock leaves for the other side, over her head.</summary>
    /// <param name="home">The direction in which she walks; they go the same way.</param>
    public void FlyAway(Vector3 lady, Vector3 home)
    {
        flock.Scare(lady - home * 12);
        _guests.Clear();
        _onHat = null;
        _parade = null;
    }

    /// <summary>The middle of the flock, for whoever looks after them.</summary>
    public Vector3 MiddleOfFlock =>
        flock.Birds.Aggregate(Vector3.Zero, (sum, bird) => sum + bird.Position) / flock.Birds.Count;
}
