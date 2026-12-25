using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Cameos.Beats;

namespace Birds3D.Cameos.Rain;

/// <summary>
/// Somewhere in this town somebody is getting wet. An umbrella comes down over the roofs, swinging in the wind, and
/// drops into the bucket of the gardener. The crows have been sitting in the rain all day, and nobody had ever thought
/// of this. It is a great success. Then the wind wants it back.
/// </summary>
/// <param name="bucket">The middle of its bottom. It stands on the roof with nothing around it.</param>
/// <param name="waterInBucket">How high it stands, in meters.</param>
public sealed class LostUmbrella(Vector3 bucket, float waterInBucket) : Cameo
{
    const int MostInside = 8;               // birds
    const float Hovering = 0.55f;           // meters above the bucket, before it drops

    /// <summary>What the gust does to loose drops, in meters per second.</summary>
    static readonly Vector3 Gust = new(4.5f, 0.6f, -1);

    readonly Umbrella _umbrella = new();
    Stage? _stage;
    UmbrellaInWind? _wind;
    RibDrops? _drops;
    DryCrowd? _crowd;
    Screenplay? _script;
    Bird? _passenger;
    float _time;
    bool _isStanding;
    bool _isNoticed;
    bool _isGone;

    public override bool Done => _script is { IsOver: true };
    public override Vector3 Position => _umbrella.Middle;
    public override bool IsNoticed => _isNoticed;

    /// <summary>For the end of the handle: just off the middle, so that the stick leans on the rim.</summary>
    Vector3 InBucket => bucket + new Vector3(-0.08f, 0.05f, -0.02f);

    /// <summary>Out of the clouds, and between the chimneys. It begins above the upper edge of the picture.</summary>
    Vector3[] WayDown =>
    [
        new(-16, 20.5f, -8), new(-11, 15.5f, -5), new(-7.5f, 11.5f, -1), new(-4.5f, 8, 4), new(-2, 4.8f, 9),
        InBucket + new Vector3(-0.4f, 2.1f, -0.2f), InBucket + new Vector3(0, Hovering, 0),
    ];

    /// <summary>Straight up at first, over the heads of the guests, and out of the picture at the top.</summary>
    Vector3[] WayUp =>
    [
        InBucket, InBucket + new Vector3(0.16f, 1.0f, 0), new(2.6f, 2.7f, 11), new(7, 5.6f, 6), new(12, 9.5f, 0),
        new(17, 14, -8), new(21, 19, -14), new(24, 25, -18),
    ];

    public override void Start(Stage stage, Random rng)
    {
        _stage = stage;
        _wind = new UmbrellaInWind(_umbrella) { RestingLean = new(0.12f, -0.14f) };
        _umbrella.Foot = WayDown[0];
        _drops = new RibDrops(stage, _umbrella, new Random(rng.Next()));
    }

    public override void Enter(Flock flock)
    {
        if (_stage is not { } stage || _wind is not { } wind || _drops is not { } drops)
            throw new InvalidOperationException("Start comes first.");
        int side = flock.Side == 0 ? -1 : 1;
        _crowd = new DryCrowd(stage, flock, bucket, side);
        _script = new Screenplay(Play(flock, wind, drops, _crowd));
    }

    // ---- The story ----------------------------------------------------------------------------------------

    IEnumerator<Beat> Play(Flock flock, UmbrellaInWind wind, RibDrops drops, DryCrowd crowd)
    {
        // It takes its time. After a while somebody looks up.
        yield return Together(
            wind.Sail(WayDown, seconds: 8.5f, swing: 0.42f, isLanding: true),
            After(2.2f, () => _isNoticed = true));
        yield return wind.Drop(InBucket.Y);
        _isStanding = true;
        wind.Nudge(new(1.5f, 0.5f));
        drops.Splash(bucket + new Vector3(0, waterInBucket, 0), crumbs: 16, speed: 2.1f);
        yield return Wait(1.5f);

        if (crowd.Pick() is { } scout) yield return Act(Inspect(scout, crowd));
        _isNoticed = false;                                     // the others have made up their minds
        yield return Act(FillUp(crowd));

        // Two are left. One of them hopes that somebody will move up.
        var latecomer = crowd.Pick();
        if (latecomer != null) yield return Act(ComeTooLate(latecomer, crowd));

        // The other one has an idea.
        var climber = crowd.Pick();
        if (climber != null)
        {
            climber.FlyTo(_umbrella.Top);
            yield return Until(() => climber.Mode == BirdMode.Perched);
            _passenger = climber;
            climber.SittingYaw = 0.25f;
            wind.Nudge(new(0.55f, 0.6f));
        }
        yield return Until(() => crowd.IsEverybodyIn);
        yield return Wait(4.5f);

        // Here comes the wind again.
        _isNoticed = true;
        yield return Together(Slide(1.6f, 0.1f, 0.7f, ShakeCloth), After(0.5f, () => wind.Nudge(new(1.3f, -0.5f))));
        drops.ShakeOff(Gust);
        wind.Nudge(new(1.6f, -0.4f));
        crowd.Attraction = () => _umbrella.Middle;
        yield return Slide(0.8f, 0.7f, 1, ShakeCloth);
        _isStanding = false;
        yield return Together(
            wind.Sail(WayUp, seconds: 9.5f, swing: 0.34f, isLanding: false),
            Slide(4, 1, 0.3f, ShakeCloth));
        _isGone = true;

        // They still stand there exactly as before. Only without an umbrella.
        yield return Wait(1.2f);
        crowd.Attraction = () => _stage?.View.Eye ?? default;
        yield return Wait(1.7f);
        _isNoticed = false;
        flock.Scare(bucket);
    }

    /// <summary>What is it, does it bite, and what does it do? Nothing. It is dry in there.</summary>
    IEnumerator<Beat> Inspect(Bird scout, DryCrowd crowd)
    {
        const float place = 0.55f;                              // radians: from the front, so that we can see it
        crowd.Approach(scout, place);
        yield return Until(() => DryCrowd.HasArrived(scout));
        crowd.FaceStick(scout);
        scout.HeadYawGoal = 0.8f;                               // first with one eye, and then with the other
        yield return Wait(0.8f);
        scout.HeadYawGoal = -0.8f;
        yield return Wait(0.8f);
        scout.HeadYawGoal = 0;
        crowd.StepUp(scout, place);
        yield return Until(() => DryCrowd.HasArrived(scout));
        scout.Peck = 1;
        yield return Wait(1.0f);
        crowd.StepUnder(scout);
        yield return Until(() => crowd.IsEverybodyIn);
        yield return Wait(1.6f);
        scout.Peck = 1;                                         // yes. This will do
        yield return Wait(0.7f);
    }

    static IEnumerator<Beat> FillUp(DryCrowd crowd)
    {
        float pause = 1.7f;                                     // seconds; good news travels faster and faster
        for (int i = 1; i < MostInside; i++)
        {
            crowd.Invite();
            yield return Wait(pause);
            pause = MathF.Max(pause * 0.82f, 0.7f);
        }
    }

    static IEnumerator<Beat> ComeTooLate(Bird latecomer, DryCrowd crowd)
    {
        const float place = 0.95f;                              // radians
        crowd.Approach(latecomer, place);
        yield return Until(() => DryCrowd.HasArrived(latecomer));
        crowd.StepUp(latecomer, place);
        yield return Until(() => DryCrowd.HasArrived(latecomer));
        crowd.FaceStick(latecomer);
        yield return Wait(1.3f);
    }

    // ---- Kinds of beats -----------------------------------------------------------------------------------

    static Beat Until(Func<bool> condition, float atMost = 12) => dt => (atMost -= dt) <= 0 || condition();

    static Beat After(float seconds, Action action) => dt =>
    {
        seconds -= dt;
        if (seconds > 0) return false;
        action();
        return true;
    };

    /// <summary>A script within the script.</summary>
    static Beat Act(IEnumerator<Beat> scene)
    {
        var screenplay = new Screenplay(scene);
        return dt =>
        {
            screenplay.Play(dt);
            return screenplay.IsOver;
        };
    }

    void ShakeCloth(float strength) => _umbrella.Shiver = strength;

    // ---- Every frame --------------------------------------------------------------------------------------

    public override void Update(float dt)
    {
        _time += dt;
        _script?.Play(dt);
        if (_isStanding) _wind?.Stand(dt);
        _umbrella.Update(dt);
        _drops?.Update(dt, wind: _umbrella.Shiver > 0.5f ? Gust * 0.5f : default);
        _crowd?.Update(_time, dt);
        if (_passenger is not { Mode: BirdMode.Perched } passenger) return;
        // Whoever moves the perch moves the bird. It has not noticed anything.
        passenger.Perch = new Perch(_umbrella.Top, Vector3.UnitY);
        passenger.Position = passenger.Seat;
        passenger.HeadYawGoal = MathF.Round(1.3f * MathF.Sin(_time * 0.7f)) * 0.7f;
    }

    public override void Draw(Renderer renderer)
    {
        if (_isGone) return;
        _umbrella.Draw(renderer);
        _drops?.Draw(renderer);
    }

    public override void Dispose()
    {
        _umbrella.Dispose();
        _drops?.Dispose();
    }
}
