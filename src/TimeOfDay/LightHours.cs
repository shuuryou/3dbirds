using Birds3D.Engine;

namespace Birds3D.TimeOfDay;

/// <summary>Lighting schedule based on solar elevation at dusk and dawn, with clock-based sleep hours.</summary>
public sealed record LightHours
{
    /// <summary>
    /// Degrees; negative is below the horizon. At -1 the sun has just set, at -6 one can no longer read outside. That
    /// takes about forty minutes.
    /// </summary>
    public float DuskHeight { get; init; } = -2;

    /// <summary>The same in the morning, for when it goes off.</summary>
    public float DawnHeight { get; init; } = -2;

    /// <summary>
    /// Over how many degrees it gets bright. An ordinary bulb needs none; 5 is not a lamp but all lamps together.
    /// </summary>
    public float Slowness { get; init; } = 0.004f;

    /// <summary>Hours since noon: 10.5 is half past ten in the evening. Null for whatever is on all night.</summary>
    public double? Bedtime { get; init; }

    /// <summary>Also since noon: 18 is six in the morning. Null for whoever sleeps until it is light.</summary>
    public double? GetsUp { get; init; }

    /// <summary>How bright it is, 0..1.</summary>
    /// <param name="sunHeight">In degrees.</param>
    public float LevelAt(LocalTime time, float sunHeight)
    {
        double hours = time.HoursSinceNoon;
        bool isAsleep = hours > (Bedtime ?? 24) && hours < (GetsUp ?? 24);
        if (isAsleep) return 0;
        float threshold = hours < 12 ? DuskHeight : DawnHeight;
        return Mathematics.SmoothStep(threshold, threshold - Slowness, sunHeight);
    }
}
