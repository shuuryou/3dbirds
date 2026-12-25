using Birds3D.TimeOfDay;

namespace Birds3D.Tools;

/// <summary>
/// Uses Central European time for explicit dates and supports accelerated playback in windowed mode.
/// </summary>
static class ClockSwitches
{
    const double SecondsPerDay = 24 * 60 * 60;

    /// <summary>For pictures and measurements. Without the switch it is <see cref="LocalTime.OfPictures"/>.</summary>
    public static LocalTime FixedTime(Switches switches) => switches.Moment("--time") is { } wall
        ? LocalTime.At(wall, LocalTime.ZoneOfPictures)
        : LocalTime.OfPictures;

    /// <summary>For a window that stays open. Without any switch it is the clock of this computer.</summary>
    public static Clock RunningClock(Switches switches)
    {
        var start = switches.Moment("--time");
        float dayIn = switches.Number("--day-in", fallback: 0);
        if (dayIn < 0) throw new ArgumentException("--day-in is a number of seconds, more than 0.");
        if (start == null && dayIn == 0) return Clock.OfThisComputer();
        double speed = dayIn > 0 ? SecondsPerDay / dayIn : 1;
        var zone = start == null ? TimeZoneInfo.Local : LocalTime.ZoneOfPictures;
        return Clock.SetTo(start ?? Clock.OfThisComputer().Now.Wall, zone, speed);
    }
}
