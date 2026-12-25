namespace Birds3D.TimeOfDay;

/// <summary>
/// Wall time and UTC offsets supplied by the simulation clock. Fixed values make lighting reproducible.
/// </summary>
/// <param name="Wall">Date and time on the wall, daylight saving included.</param>
/// <param name="AheadOfGreenwich">What to subtract to get universal time.</param>
/// <param name="AheadInWinter">
/// The same without daylight saving. Time zones are fifteen degrees wide, so this also says roughly how far east we
/// are.
/// </param>
public readonly record struct LocalTime(DateTime Wall, TimeSpan AheadOfGreenwich, TimeSpan AheadInWinter)
{
    const string CentralEurope = "W. Europe Standard Time";     // what Windows calls the zone of Berlin and Amsterdam

    /// <summary>
    /// The time in all pictures, checks and measurements, unless --time says otherwise. It never moves on by itself, so
    /// a picture of last year can be compared with one of today. By then it is quite dark, and everything is lit.
    /// </summary>
    public static readonly LocalTime OfPictures = At(new DateTime(2026, 12, 24, 21, 0, 0), ZoneOfPictures);

    /// <summary>Not the zone of this computer, or the same picture would look different elsewhere.</summary>
    public static TimeZoneInfo ZoneOfPictures => TimeZoneInfo.FindSystemTimeZoneById(CentralEurope);

    public DateTime Universal => Wall - AheadOfGreenwich;

    /// <summary>Since midnight: 16.5 is half past four in the afternoon.</summary>
    public double Hours => Wall.TimeOfDay.TotalHours;

    /// <summary>Hours since noon, for everything that happens in one night: 11 is eleven in the evening, 14 is two in
    /// the morning.</summary>
    public double HoursSinceNoon => (Hours + 12) % 24;

    /// <summary>The day for things that are too odd for every day.</summary>
    public bool IsFirstOfApril => Wall is { Month: 4, Day: 1 };

    /// <summary>When the clocks in this zone show the given time.</summary>
    public static LocalTime At(DateTime wall, TimeZoneInfo zone) =>
        new(wall, zone.GetUtcOffset(DateTime.SpecifyKind(wall, DateTimeKind.Unspecified)), zone.BaseUtcOffset);

    /// <summary>What the clocks in this zone show at a moment that is the same all over the world.</summary>
    public static LocalTime In(TimeZoneInfo zone, DateTime universal)
    {
        var ahead = zone.GetUtcOffset(DateTime.SpecifyKind(universal, DateTimeKind.Utc));
        return new LocalTime(universal + ahead, ahead, zone.BaseUtcOffset);
    }

    public LocalTime Plus(double seconds) => this with { Wall = Wall.AddSeconds(seconds) };
}
