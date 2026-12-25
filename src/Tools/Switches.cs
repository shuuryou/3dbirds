using System.Globalization;

namespace Birds3D.Tools;

/// <summary>Parses Debug command-line options using invariant culture. See ARCHITECTURE.md.</summary>
sealed class Switches(string[] args)
{
    static readonly string[] Flags = ["--window", "--cameo", "--wish", "--real-sizes", "--plane"];
    static readonly string[] SwitchesWithValue =
    [
        "--shots", "--portraits", "--check", "--bench", "--soak",
        "--scene", "--species", "--seed", "--seeds", "--minutes", "--at", "--after", "--size", "--zoom", "--look",
        "--time", "--day-in", "--banner",
    ];

    /// <summary>Reject unknown options and missing values before dispatch.</summary>
    public void Validate()
    {
        int index = 0;
        while (index < args.Length)
        {
            string name = args[index];
            bool needsValue = SwitchesWithValue.Contains(name, StringComparer.OrdinalIgnoreCase);
            if (!needsValue && !Flags.Contains(name, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"Unknown option '{name}'.");
            if (needsValue && args.ElementAtOrDefault(index + 1)?.StartsWith("--", StringComparison.Ordinal) != false)
                throw new ArgumentException($"{name} needs a value.");
            index += needsValue ? 2 : 1;
        }
    }

    public bool Has(string name) => args.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>The argument after the switch, or null if the switch is not there.</summary>
    public string? Text(string name)
    {
        int index = Array.FindIndex(args, arg => arg.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 ? args.ElementAtOrDefault(index + 1) : null;
    }

    public int Integer(string name, int fallback) =>
        Text(name) is { } text ? Parse<int>(name, text) : fallback;

    public float Number(string name, float fallback) =>
        Text(name) is { } text ? ParseFinite(name, text) : fallback;

    /// <summary>Numbers separated by commas, such as "6,14.5".</summary>
    public float[]? Numbers(string name) =>
        Text(name)?.Split(',').Select(part => ParseFinite(name, part)).ToArray();

    /// <summary>A size in pixels, such as "1600x900".</summary>
    public (int Width, int Height) Size(string name, int width, int height)
    {
        if (Text(name) is not { } text) return (width, height);
        string[] parts = text.Split('x');
        if (parts.Length != 2) throw Invalid(name, text);
        int parsedWidth = Parse<int>(name, parts[0]);
        int parsedHeight = Parse<int>(name, parts[1]);
        if (parsedWidth <= 0 || parsedHeight <= 0) throw Invalid(name, text);
        return (parsedWidth, parsedHeight);
    }

    /// <summary>A date and a time, such as "2026-12-24T16:20".</summary>
    public DateTime? Moment(string name) =>
        Text(name) is { } text ? Parse<DateTime>(name, text) : null;

    static float ParseFinite(string name, string text)
    {
        float value = Parse<float>(name, text);
        return float.IsFinite(value) ? value : throw Invalid(name, text);
    }

    static T Parse<T>(string name, string text) where T : IParsable<T> =>
        T.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : throw Invalid(name, text);

    static ArgumentException Invalid(string name, string text) => new($"'{text}' is not a valid value for {name}.");
}
