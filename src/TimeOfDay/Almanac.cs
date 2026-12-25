using static System.Math;

namespace Birds3D.TimeOfDay;

/// <summary>
/// Where the sun and the moon stand, from nothing but the date and the time. No network and no tables: people could do
/// this by hand long before there were computers, and the sun comes out right to within a minute or so.
/// <para>
/// It takes three steps. First: where is it among the stars? Seen from here, the sun walks once around the sky in a
/// year, along a line called the ecliptic, and the moon does it in a month. Second: the axis of the earth leans over by
/// 23 degrees, so half the year that walk leads high above the equator, and half the year below it. That is all there
/// is to summer and winter. Third: how far has the earth itself turned? That swings the whole sky over our heads once a
/// day, and it depends on where we stand.
/// </para>
/// </summary>
public static class Almanac
{
    /// <summary>
    /// Degrees north. We do not ask where the computer stands, that is nobody's business. This is Frankfurt, Prague,
    /// Kyiv or Vancouver. Further north the winter days are shorter than here.
    /// </summary>
    const double Latitude = 50;

    /// <summary>Tabulated from noon in Greenwich on this day, as astronomers have agreed.</summary>
    static readonly DateTime Epoch = new(2000, 1, 1, 12, 0, 0);

    public static SkyPlace Sun(LocalTime time)
    {
        double days = DaysSinceEpoch(time);
        return AboveHorizon(SunOnEcliptic(days), offEcliptic: 0, days, East(time));
    }

    public static SkyPlace Moon(LocalTime time)
    {
        double days = DaysSinceEpoch(time);
        // The sun pulls at the moon from all sides in turn, so it wobbles on its way. These are the largest wobbles,
        // each as wide as the number in front of it, in degrees. Four hundred years ago the first was already known.
        double sun = 357.529 + 0.98560028 * days;       // how far the earth is in its own round
        double moon = 134.963 + 13.064993 * days;       // the moon since it was nearest to us
        double fromSun = 297.850 + 12.190749 * days;    // the moon since it was new
        double fromNode = 93.272 + 13.229350 * days;    // the moon since it crossed the ecliptic
        double along = 218.316 + 13.176396 * days
            + 6.289 * Sine(moon)
            + 1.274 * Sine(2 * fromSun - moon)
            + 0.658 * Sine(2 * fromSun)
            + 0.214 * Sine(2 * moon)
            - 0.186 * Sine(sun)
            - 0.114 * Sine(2 * fromNode);
        double off = 5.128 * Sine(fromNode) + 0.281 * Sine(moon + fromNode) + 0.278 * Sine(moon - fromNode);
        var place = AboveHorizon(along, off, days, East(time));
        // All this is seen from the middle of the earth. We stand on top of it, and the moon is so close that this
        // makes a difference: up to two moons lower.
        return place with { Height = place.Height - 0.95 * Cosine(place.Height) };
    }

    static double DaysSinceEpoch(LocalTime time) => (time.Universal - Epoch).TotalDays;

    /// <summary>Degrees east of Greenwich: the earth turns fifteen degrees in an hour.</summary>
    static double East(LocalTime time) => time.AheadInWinter.TotalHours * 15;

    /// <summary>
    /// Degrees along the ecliptic, from the point where the sun stands when spring begins. If the orbit of the earth
    /// were a circle, the first line would do. It is an oval, and we go faster where it is closer to the sun, in
    /// January.
    /// </summary>
    static double SunOnEcliptic(double days)
    {
        double steady = 280.459 + 0.98564736 * days;
        double sinceNearest = 357.529 + 0.98560028 * days;
        return steady + 1.915 * Sine(sinceNearest) + 0.020 * Sine(2 * sinceNearest);
    }

    static SkyPlace AboveHorizon(double alongEcliptic, double offEcliptic, double days, double east)
    {
        // From the ecliptic to the equator: turn the whole picture by the lean of the axis. "Declination" is how far
        // above the equator something stands, and "ascension" is how far around it.
        const double lean = 23.439;
        double declination = Asin(Sine(offEcliptic) * Cosine(lean)
            + Cosine(offEcliptic) * Sine(lean) * Sine(alongEcliptic));
        double ascension = Atan2(
            Sine(alongEcliptic) * Cosine(lean) - Tan(double.DegreesToRadians(offEcliptic)) * Sine(lean),
            Cosine(alongEcliptic));

        // A little more than one turn a day, because the stars do not wait for the sun: 361 degrees.
        double earthHasTurned = 280.4606 + 360.98564737 * days + east;
        double pastSouth = double.DegreesToRadians(earthHasTurned) - ascension;

        double latitude = double.DegreesToRadians(Latitude);
        double height = Asin(Sin(latitude) * Sin(declination)
            + Cos(latitude) * Cos(declination) * Cos(pastSouth));
        double compass = Atan2(
            -Cos(declination) * Sin(pastSouth),
            Sin(declination) * Cos(latitude) - Cos(declination) * Sin(latitude) * Cos(pastSouth));
        double heightInDegrees = double.RadiansToDegrees(height);
        return new SkyPlace(heightInDegrees + Refraction(heightInDegrees),
            (double.RadiansToDegrees(compass) + 360) % 360);
    }

    /// <summary>
    /// Air bends light, most of all close to the horizon. What we see of a setting sun is a picture of one that has
    /// already gone, half a degree further down, and that gives us a few more minutes of day.
    /// </summary>
    static double Refraction(double height)
    {
        if (height < -1) height = -1;       // the formula is not meant for what nobody can see
        return 0.0167 / Tan(double.DegreesToRadians(height + 7.31 / (height + 4.4)));
    }

    static double Sine(double degrees) => Sin(double.DegreesToRadians(degrees));

    static double Cosine(double degrees) => Cos(double.DegreesToRadians(degrees));
}
