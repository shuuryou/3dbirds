namespace Birds3D.TimeOfDay;

/// <summary>Shared brightness control for emissive surfaces and lamps.</summary>
/// <param name="Number">Its place on the <see cref="Switchboard"/>, which is what a mesh remembers.</param>
public sealed record LightSwitch(int Number, LightHours Hours)
{
    /// <summary>0 is off, 1 is on.</summary>
    public float Level { get; internal set; } = 1;
}

/// <summary>
/// Opaque vertices store the switch index in the color alpha byte. Updating uSwitches in world.vert changes
/// lighting without rebuilding static meshes.
/// </summary>
public sealed class Switchboard
{
    /// <summary>The same number is in world.vert. It is what fits in seven bits, less one for "no switch".</summary>
    public const int Most = 127;

    /// <summary>What the fourth byte says for whatever has no switch, and always shines as it is.</summary>
    public const byte NoSwitch = 255;

    /// <summary>Added to the number for a window pane, which turns into dark glass without its lamp.</summary>
    public const byte Pane = 128;

    readonly List<LightSwitch> _switches = [];

    /// <summary>One per switch, in the order of their numbers.</summary>
    public float[] Levels { get; } = new float[Most];

    public LightSwitch Add(LightHours hours)
    {
        if (_switches.Count == Most) throw new InvalidOperationException($"There are only {Most} light switches.");
        var added = new LightSwitch(_switches.Count, hours);
        _switches.Add(added);
        return added;
    }

    /// <param name="mainSwitch">
    /// For a moment when everything has to shine, whatever the hour. From 0 to 1 it turns on one after the other, in
    /// the order in which they were added.
    /// </param>
    public void Update(LocalTime time, float sunHeight, float mainSwitch = 0)
    {
        float turnedOn = mainSwitch * _switches.Count;
        foreach (var one in _switches)
        {
            float byMainSwitch = Math.Clamp(turnedOn - one.Number, 0, 1);
            one.Level = MathF.Max(one.Hours.LevelAt(time, sunHeight), byMainSwitch);
            Levels[one.Number] = one.Level;
        }
    }
}
