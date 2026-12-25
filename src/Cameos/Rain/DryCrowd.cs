using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Species;

namespace Birds3D.Cameos.Rain;

/// <summary>
/// The crows under the umbrella. They stand in an arc around the stick and look out, shoulder to shoulder, and whoever
/// is there already moves up half a step for everybody who comes in. That works for a while.
/// <para>
/// Every bird of a flock has a perch and stays on it. So whoever moves the perch moves the bird, and its own place on
/// the scenery stays reserved until <see cref="Flock.Scare"/> sends everybody off.
/// </para>
/// </summary>
/// <param name="middle">The foot of the stick, on the roof.</param>
/// <param name="side">Where the flock rests: -1 is on the left, 1 on the right. All of them come from there.</param>
sealed class DryCrowd(Stage stage, Flock flock, Vector3 middle, int side)
{
    // Meters, all of them from the stick
    const float Dry = 0.76f;
    const float AtTheEdge = 1.24f;          // exactly where the drops come down
    const float InTheRain = 2.1f;

    const float ShoulderToShoulder = 0.28f; // meters
    const float ShuffleSpeed = 0.32f;       // meters per second
    const float LongestWalk = 4.5f;         // meters; for anything further a crow has wings
    const float OnRoof = 0.05f;             // a perch lower than this is the roof itself

    sealed class Member(Bird bird)
    {
        public Bird Bird { get; } = bird;
        public float Angle { get; set; }    // on the arc, in radians: 0 is toward the viewer
        public bool IsInside { get; set; }
    }

    readonly List<Bird> _onTheWay = [];     // they come to the edge first
    readonly List<Member> _arc = [];        // from left to right
    readonly HashSet<Bird> _invited = [];

    /// <summary>What everybody who came for the umbrella looks at; without it, each looks where it likes.</summary>
    public Func<Vector3>? Attraction { get; set; }

    public bool IsEverybodyIn => _onTheWay.Count == 0 && _arc.All(member => member.IsInside);

    Vector3 PlaceAt(float angle, float distance) =>
        stage.OnGround(middle.X + MathF.Sin(angle) * distance, middle.Z + MathF.Cos(angle) * distance);

    // ---- Orders for one bird ------------------------------------------------------------------------------

    /// <summary>The nearest bird that has nothing to do here yet. From now on it does as it is told.</summary>
    public Bird? Pick()
    {
        var bird = flock.Birds
            .Where(bird => bird.Mode == BirdMode.Perched && !_invited.Contains(bird))
            .MinBy(bird => Vector3.Distance(bird.Position, middle));
        if (bird == null) return null;
        _invited.Add(bird);
        bird.IsUnderOrders = true;
        bird.HeadYawGoal = 0;
        return bird;
    }

    /// <summary>To a place in the rain near the umbrella: on foot if it is on the roof already.</summary>
    /// <param name="angle">Seen from the stick, on the side where the flock is: 0 is toward the viewer.</param>
    public void Approach(Bird bird, float angle)
    {
        var place = PlaceAt(side * angle, InTheRain);
        bool isNearby = Vector3.Distance(bird.Position, place) < LongestWalk && bird.Perch.Position.Y < OnRoof;
        if (isNearby) Walk(bird, place);
        else bird.FlyTo(place);
    }

    /// <summary>Close enough to look, and to be dripped on.</summary>
    public void StepUp(Bird bird, float angle) => Walk(bird, PlaceAt(side * angle, AtTheEdge));

    static void Walk(Bird bird, Vector3 place)
    {
        bird.Perch = new Perch(place, Vector3.UnitY);
        Face(bird, place);
    }

    static void Face(Bird bird, Vector3 point) =>
        bird.SittingYaw = MathF.Atan2(point.X - bird.Position.X, point.Z - bird.Position.Z);

    public void FaceStick(Bird bird) => Face(bird, middle);

    public static bool HasArrived(Bird bird) =>
        bird.Mode == BirdMode.Perched && Vector3.Distance(bird.Position, bird.Seat) < 0.04f;

    // ---- The arc ------------------------------------------------------------------------------------------

    /// <summary>One more. It goes to the end of the arc on its own side, so nobody has to cross anybody's path.
    /// </summary>
    public void Invite()
    {
        if (Pick() is not { } bird) return;
        int count = _arc.Count + _onTheWay.Count + 1;
        Approach(bird, AngleOf(count - 1, count));
        _onTheWay.Add(bird);
    }

    public void StepUnder(Bird bird)
    {
        _onTheWay.Remove(bird);
        _arc.Insert(side < 0 ? 0 : _arc.Count, new Member(bird));
    }

    static float AngleOf(int number, int count) => (number - (count - 1) / 2f) * ShoulderToShoulder / Dry;

    public void Update(float time, float dt)
    {
        foreach (var bird in _onTheWay.Where(HasArrived).ToList())
            StepUnder(bird);
        for (int i = 0; i < _arc.Count; i++)
        {
            var member = _arc[i];
            float goal = AngleOf(i, _arc.Count);
            if (member.IsInside) Shuffle(member, goal, dt);
            else ComeIn(member, goal);
            LookAround(member.Bird, time);
        }
        if (Attraction == null) return;
        foreach (var bird in _invited)
            RestingBehavior.LookAt(bird, Attraction());
    }

    static void LookAround(Bird bird, float time) =>
        // Look left, look right, each in its own time. Whoever is dry can afford to take an interest.
        bird.HeadYawGoal = MathF.Round(1.4f * MathF.Sin(time * 0.8f + bird.Character)) * 0.8f;

    void ComeIn(Member member, float goal)
    {
        var bird = member.Bird;
        member.Angle = goal;
        Walk(bird, PlaceAt(goal, Dry));
        if (!HasArrived(bird)) return;
        member.IsInside = true;
        bird.SittingYaw = goal;
    }

    /// <summary>
    /// Sideways, in small steps. A bird that walks by itself always goes where it is looking, so this one is moved, and
    /// its feet are told how far.
    /// </summary>
    void Shuffle(Member member, float goal, float dt)
    {
        var bird = member.Bird;
        float left = (goal - member.Angle) * Dry;               // meters
        float step = Math.Clamp(left, -ShuffleSpeed * dt, ShuffleSpeed * dt);
        member.Angle += step / Dry;
        bird.Perch = new Perch(PlaceAt(member.Angle, Dry), Vector3.UnitY);
        bird.Position = bird.Seat;
        bird.SittingYaw = member.Angle;
        bird.StepsWalked += MathF.Abs(step) / (Gait.StepLength * bird.Size * 0.5f);
        bird.WalkShare = Mathematics.EaseToward(bird.WalkShare, MathF.Abs(left) > 0.01f ? 1 : 0, rate: 12, dt);
    }
}
