namespace Birds3D.TimeOfDay;

/// <summary>
/// The only place in the program that knows what time it is. Whoever runs the show has one, and hands the time on to
/// the scene in every frame. Either it is the clock of this computer, or one that was set by hand and may run faster.
/// </summary>
public sealed class Clock
{
    readonly TimeZoneInfo _zone;
    readonly double _speed;
    DateTime? _setTo;                       // universal time; null for a clock that simply asks the computer

    Clock(TimeZoneInfo zone, DateTime? setTo, double speed)
    {
        _zone = zone;
        _setTo = setTo;
        _speed = speed;
    }

    public static Clock OfThisComputer() => new(TimeZoneInfo.Local, setTo: null, speed: 1);

    /// <param name="wall">What it shows at first.</param>
    /// <param name="speed">1 is a clock; 1440 makes a whole day of every minute.</param>
    public static Clock SetTo(DateTime wall, TimeZoneInfo zone, double speed = 1) =>
        new(zone, LocalTime.At(wall, zone).Universal, speed);

    public LocalTime Now => LocalTime.In(_zone, _setTo ?? DateTime.UtcNow);

    /// <param name="dt">Seconds. The clock of the computer goes by itself.</param>
    public void Advance(double dt) => _setTo = _setTo?.AddSeconds(dt * _speed);
}
