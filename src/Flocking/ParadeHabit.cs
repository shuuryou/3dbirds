using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// Once in most rests, if the flock is of a kind that <see cref="Species.FlightStyle.Marches"/>: a number of them
/// gather, go up and down a few times, and then everybody carries on as if nothing had happened.
/// </summary>
public sealed class ParadeHabit(Stage stage, Random rng)
{
    const float Speed = 0.75f;              // meters per second
    const float LegSeconds = 3.1f;          // from one turn to the next
    const float HaltSeconds = 0.55f;        // in which they turn
    const float LongestAssembly = 9;
    const float RestNeeded = 20;            // seconds that must be left before the flock wants to leave

    Parade? _parade;
    float _patience = 3;                    // seconds of calm before it occurs to anybody
    float _time;
    int _legsLeft;
    bool _isAssembled;

    public bool IsOn => _parade != null;

    /// <param name="side">Where the flock is resting.</param>
    public void Update(IReadOnlyList<Bird> flock, int side, float restLeft, float dt)
    {
        if (_parade is { } parade)
        {
            _time += dt;
            if (_isAssembled) Drill(parade, dt);
            else GatherFor(parade);
            return;
        }
        _patience -= dt;
        if (_patience > 0 || restLeft < RestNeeded || side >= stage.ParadeGrounds.Length) return;
        _patience = 60;
        if (rng.NextSingle() > 0.75f) return;
        const int rows = 2;
        _parade = new Parade(stage, flock, stage.ParadeGrounds[side], Math.Min(12, flock.Count / 2), rows, start: 0.4f,
            heading: 1, gap: 0.85f);
        _legsLeft = 3 + rng.Next(2);
        _time = 0;
        _isAssembled = false;
    }

    void GatherFor(Parade parade)
    {
        _isAssembled = parade.Assemble();
        if (_isAssembled) _time = 0;
        else if (_time > LongestAssembly) End();
    }

    void Drill(Parade parade, float dt)
    {
        bool isTurning = _time < HaltSeconds;
        parade.March(dt, isTurning ? 0 : Speed);
        if (_time < HaltSeconds + LegSeconds) return;
        _time = 0;
        if (--_legsLeft == 0) End();
        else parade.TurnAround();
    }

    /// <summary>In order: everybody walks back to its own place.</summary>
    public void End()
    {
        _parade?.Dismiss();
        _parade = null;
    }

    /// <summary>In disorder: they are about to take off from wherever they are.</summary>
    public void Forget()
    {
        _parade = null;
        _patience = 3;
    }
}
