using System.Numerics;

namespace Birds3D.Flocking;

/// <summary>
/// For birds with <see cref="Species.FlightStyle.StealsSeats"/>. There is always one seat that is better than all
/// others, and there is always somebody on it. So now and then one of them takes off, comes down on a
/// <see cref="Perch.IsPrized"/> place as if nobody were there, and at the last moment nobody is. The loser gets the
/// seat that has just become free.
/// </summary>
sealed class SeatThieves(PerchMap perches, Random rng)
{
    const float FurthestFlight = 13;        // meters
    const float LosesNerve = 0.68f;         // the share of the approach after which the one on the seat gives way
    const float SizeThatImpresses = 0.9f;   // nobody makes way for somebody much smaller
    const float LaughSeconds = 2.2f;
    const float SecondsToThinkAgain = 0.4f;

    Bird? _thief;
    Bird? _loser;
    bool _hasGivenWay;
    float _untilNext = 3;                   // seconds

    /// <param name="mayBegin">False just before departure, and as long as there is something more important.</param>
    public void Update(List<Bird> birds, bool mayBegin, float dt)
    {
        if (_thief is { } thief && _loser is { } loser)
        {
            Quarrel(thief, loser);
            return;
        }
        _untilNext -= dt;
        if (_untilNext > 0 || !mayBegin) return;
        bool hasBegun = TryToBegin(birds);
        _untilNext = hasBegun ? 1.5f + 3 * rng.NextSingle() : SecondsToThinkAgain;
    }

    /// <summary>They are leaving, and there will be other seats.</summary>
    public void Forget() => _thief = _loser = null;

    /// <summary>Asks one bird at random. Most of them are content, or too small, or have nobody to envy.</summary>
    bool TryToBegin(List<Bird> birds)
    {
        var thief = birds[rng.Next(birds.Count)];
        if (!thief.Species.Flight.StealsSeats || !IsAtRest(thief) || thief.Perch.IsPrized) return false;

        Bird? loser = null;
        float nearest = FurthestFlight;
        foreach (var other in birds)
        {
            if (!other.Perch.IsPrized || !IsAtRest(other) || other.Size * SizeThatImpresses > thief.Size) continue;
            float distance = Vector3.Distance(other.Position, thief.Position);
            if (distance >= nearest) continue;
            nearest = distance;
            loser = other;
        }
        if (loser == null) return false;

        // On paper they change places at once, so that nobody else can claim either seat while they are at it.
        PerchMap.Swap(thief, loser);
        thief.FlyTo(loser.Perch);
        _thief = thief;
        _loser = loser;
        _hasGivenWay = false;
        return true;
    }

    static bool IsAtRest(Bird bird) =>
        bird.Mode == BirdMode.Perched && bird.WalkShare < 0.1f && !bird.IsUnderOrders && !bird.IsHeadDown;

    void Quarrel(Bird thief, Bird loser)
    {
        if (thief.Mode == BirdMode.Land)
        {
            if (_hasGivenWay || loser.Mode != BirdMode.Perched) return;
            RestingBehavior.LookAt(loser, thief.Position);
            if (thief.ModeTime / thief.Curve.Duration > LosesNerve) GiveWay(thief, loser);
            return;
        }
        bool isSettled = thief.Mode == BirdMode.Perched && loser.Mode == BirdMode.Perched;
        if (!isSettled) return;

        // One throws back its head and laughs. The other sits there, and looks at it.
        thief.FeedingLeft = thief.Species.Flight.CallsOut ? LaughSeconds : 0;
        thief.IdleTimer = LaughSeconds + 1;
        loser.IdleTimer = LaughSeconds + 1;
        RestingBehavior.LookAt(loser, thief.Position);
        Forget();
    }

    /// <summary>Off the seat, sideways and in a hurry: straight up is where the other one comes from.</summary>
    void GiveWay(Bird thief, Bird loser)
    {
        _hasGivenWay = true;
        var away = Vector3.Normalize(thief.Velocity with { Y = 0 } + new Vector3(1e-3f, 0, 0));
        loser.FlyTo(perches.PerchOf(loser), jump: away * 3.2f + new Vector3(0, 0.6f, 0));
    }
}
