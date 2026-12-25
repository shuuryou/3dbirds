using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species.Families;

namespace Birds3D.Flocking;

/// <summary>
/// A pigeon at a table laid for one. It lived here before there was a single parakeet, and it would like that to be
/// known. Between disapproving looks it walks up and down on the tablecloth.
/// </summary>
public sealed class IndignantPigeon : SoloBird
{
    const float WalkSpeed = 0.25f;          // meters per second; it has all day
    const float LongestWalk = 0.22f;        // meters from the middle of the table
    const float ShoutSeconds = 1.5f;

    readonly Random _rng;
    readonly Vector3 _table;
    Vector3 _goal;
    float _untilNextIdea = 2;
    float _shoutLeft;

    /// <param name="table">The middle of the table top.</param>
    public IndignantPigeon(Stage stage, Vector3 table, Random rng)
        : base(stage, Pigeons.FeralPigeon, rng)
    {
        _rng = rng;
        _table = _goal = table;
        Appear(table, yaw: -0.9f);
    }

    /// <summary>While it is set, the pigeon stands still and looks at that point.</summary>
    public Vector3? Stare { get; set; }

    Vector3 Feet => Bird.Position - new Vector3(0, Bird.FootDrop, 0);

    /// <summary>It makes itself large: wings up, straight at whoever it may concern.</summary>
    public void Shout()
    {
        _shoutLeft = ShoutSeconds;
        Bird.Peck = 0;
    }

    public override void Update(float dt)
    {
        _untilNextIdea -= dt;
        if (Stare is { } point) FaceSlowly(point);
        else if (_untilNextIdea <= 0) HaveAnIdea();
        Walk(dt);
        base.Update(dt);

        // The animator folds the wings of every bird that sits. This one is making a point.
        _shoutLeft = MathF.Max(0, _shoutLeft - dt);
        if (_shoutLeft <= 0)
        {
            Bird.Position.Y = _table.Y + Bird.FootDrop;
            return;
        }
        float elapsed = ShoutSeconds - _shoutLeft;
        float share = Mathematics.SmoothStep(0, 0.12f, elapsed) * Mathematics.SmoothStep(0, 0.35f, _shoutLeft);
        Bird.WingOpenness = share;
        Bird.FlapPower = share;
        Bird.FlapPhase = elapsed * 5.5f * MathF.Tau;
        float jump = MathF.Max(0, MathF.Sin(elapsed / ShoutSeconds * MathF.PI * 2)) * 0.28f;
        Bird.Position.Y = _table.Y + Bird.FootDrop + jump;
    }

    /// <summary>First the head, and if that is not enough, the rest of the bird.</summary>
    void FaceSlowly(Vector3 point)
    {
        _goal = Feet with { Y = _table.Y };
        LookAt(point);
        bool isBehindIt = MathF.Abs(Bird.HeadYawGoal) > 1.2f;
        if (isBehindIt) Bird.SittingYaw += Bird.HeadYawGoal * 0.8f;
        _untilNextIdea = 2;
    }

    void HaveAnIdea()
    {
        _untilNextIdea = 1.2f + 2.6f * _rng.NextSingle();
        float choice = _rng.NextSingle();
        if (choice < 0.45f)
            Bird.HeadYawGoal = (_rng.NextSingle() - 0.5f) * 2.8f;
        else if (choice < 0.60f)
            Bird.Peck = 1;                  // not a crumb
        else
            _goal = _table + Mathematics.OnCircle(_rng.NextSingle() * MathF.Tau, LongestWalk * _rng.NextSingle());
    }

    void Walk(float dt)
    {
        var way = (_goal - Feet) with { Y = 0 };
        float left = way.Length();
        bool isWalking = left > 0.02f;
        Bird.WalkShare = Mathematics.EaseToward(Bird.WalkShare, isWalking ? 1 : 0, rate: 9, dt);
        if (!isWalking) return;
        Bird.HeadYawGoal = 0;
        Bird.SittingYaw = MathF.Atan2(way.X, way.Z);
        // Turns first, and walks only as far as it is facing the right way.
        float facing = MathF.Max(Vector3.Dot(Vector3.Transform(Vector3.UnitZ, Bird.Rotation), way / left), 0);
        float distance = MathF.Min(WalkSpeed * Bird.Shrinkage * facing * dt, left);
        Bird.Position += way / left * distance;
        Bird.StepsWalked += distance / (Species.Gait.StepLength * Bird.Size);
    }
}
