namespace Birds3D.Flocking;

/// <summary>
/// For birds with <see cref="Species.FlightStyle.Huddles"/>: whoever lands on a <see cref="PerchRow"/> joins the
/// <see cref="Huddle"/> on it. It begins when all have landed, and ends when the first one leaves.
/// </summary>
sealed class HuddleHabit(Random rng)
{
    readonly List<Huddle> _huddles = [];

    public void Update(List<Bird> birds, float dt)
    {
        foreach (var bird in birds)
        {
            if (bird.Huddle != null || bird.Mode != BirdMode.Perched || !bird.Species.Flight.Huddles) continue;
            if (bird.Perch.Row is { } row) HuddleOn(row).Join(bird);
        }
        foreach (var huddle in _huddles)
            huddle.Update(dt);
    }

    Huddle HuddleOn(PerchRow row)
    {
        foreach (var huddle in _huddles)
        {
            if (ReferenceEquals(huddle.Row, row)) return huddle;
        }
        var newHuddle = new Huddle(row, rng);
        _huddles.Add(newHuddle);
        return newHuddle;
    }

    public void Disband(List<Bird> birds)
    {
        _huddles.Clear();
        foreach (var bird in birds)
            bird.Huddle = null;
    }
}
