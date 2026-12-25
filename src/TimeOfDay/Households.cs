namespace Birds3D.TimeOfDay;

/// <summary>
/// Who lives behind the windows of a town, and what hours they keep. There are more windows than switches, so a few
/// families have to do for all of them. The windows of one family are streets apart, and nobody has ever noticed.
/// </summary>
public sealed class Households
{
    const int NightOwls = 52;               // still up at nine in the evening
    const int EarlyBirds = 34;              // in bed by then, or not at home

    readonly LightSwitch[] _nightOwls;
    readonly LightSwitch[] _earlyBirds;
    int _owlsUsed;
    int _birdsUsed;

    public Households(Switchboard lights)
    {
        // Chance of its own: how people live here must not depend on what else is built.
        var rng = new Random(24);
        float Between(float low, float high) => low + (high - low) * rng.NextSingle();

        _nightOwls = [.. Enumerable.Range(0, NightOwls).Select(i => lights.Add(new LightHours
        {
            DuskHeight = Between(2.8f, -5.5f),
            DawnHeight = Between(-5.5f, 1),
            // And one in thirteen hardly sleeps at all: a baker, or a student.
            Bedtime = Between(9.6f, 13.8f) + (i % 13 == 5 ? 6 : 0),
            GetsUp = Between(17.4f, 19.8f),
        }))];
        _earlyBirds = [.. Enumerable.Range(0, EarlyBirds).Select(i => lights.Add(new LightHours
        {
            DuskHeight = Between(2, -6.5f),
            DawnHeight = Between(-5, 1),
            // Every third window belongs to a room that is only used in the morning.
            Bedtime = i % 3 == 0 ? 0 : Between(5.5f, 8.7f),
            GetsUp = Between(16.4f, 19),
        }))];
        Shop = lights.Add(new LightHours { DuskHeight = 3.1f, DawnHeight = 1, Bedtime = 12.4, GetsUp = 18.2 });
        Watchman = lights.Add(new LightHours { DuskHeight = -3.4f, DawnHeight = -3 });
        Floodlights = lights.Add(new LightHours { DuskHeight = 0, DawnHeight = 0, Slowness = 6 });
    }

    /// <summary>For a window.</summary>
    /// <param name="isUpLate">If there is still light at nine in the evening.</param>
    public LightSwitch Next(bool isUpLate) => isUpLate
        ? _nightOwls[_owlsUsed++ * 23 % NightOwls]          // in steps, so that neighbors do not come after each other
        : _earlyBirds[_birdsUsed++ * 13 % EarlyBirds];

    /// <summary>For the shops on the ground floor, which close late in this season.</summary>
    public LightSwitch Shop { get; }

    /// <summary>For the only one who has to stay awake, up in the tower.</summary>
    public LightSwitch Watchman { get; }

    /// <summary>For the glow on the walls. It is the light of the whole town, so it grows as the day goes.</summary>
    public LightSwitch Floodlights { get; }
}
