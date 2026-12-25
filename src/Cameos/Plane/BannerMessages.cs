using System.Globalization;
using System.Text;

namespace Birds3D.Cameos.Plane;

/// <summary>What the plane may write into the sky: the lines from the settings, and one that is always there.</summary>
public static class BannerMessages
{
    /// <summary>In characters as people count them. More would have to be too small to read from the ground.</summary>
    public const int Longest = 40;

    const float ChanceOfBuiltIn = 0.15f;    // for every plane that could come

    static ReadOnlySpan<byte> BuiltInMessage =>
    [
        0xEC, 0xC3, 0x85, 0xDC, 0xCA, 0xD0, 0x85, 0xD5, 0xC4, 0xCC,
        0xC1, 0x85, 0xC3, 0xCA, 0xD7, 0x85, 0xD1, 0xCD, 0xCC, 0xD6,
        0x89, 0x85, 0xC4, 0xD6, 0xCE, 0x85, 0xC3, 0xCA, 0xD7, 0x85,
        0xC4, 0x85, 0xD7, 0xC0, 0xC3, 0xD0, 0xCB, 0xC1, 0x8B,
    ];

    public static string BuiltIn { get; } = DecodeBuiltIn();

    static string DecodeBuiltIn()
    {
        var bytes = BuiltInMessage.ToArray();
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] ^= 0xA5;
        return Encoding.ASCII.GetString(bytes);
    }

    /// <param name="own">From the settings; may be empty.</param>
    /// <returns>Null if the plane has nothing to say this time, and need not come.</returns>
    public static string? Pick(IReadOnlyList<string> own, Random rng)
    {
        if (rng.NextSingle() < ChanceOfBuiltIn) return BuiltIn;
        return own.Count == 0 ? null : own[rng.Next(own.Count)];
    }

    /// <summary>Without empty lines, and none longer than a plane can pull.</summary>
    public static List<string> Clean(IEnumerable<string> lines) =>
        [.. lines.Select(Tidy).Where(line => line.Length > 0).Select(Shorten)];

    public static bool IsTooLong(string line) => CountCharacters(Tidy(line)) > Longest;

    /// <summary>A flag or an emoji can be made of many parts, but it is one character for whoever types it.</summary>
    static int CountCharacters(string text) => new StringInfo(text).LengthInTextElements;

    static string Tidy(string line) => new string([.. line.Where(letter => !char.IsControl(letter))]).Trim();

    static string Shorten(string line) =>
        CountCharacters(line) <= Longest ? line : new StringInfo(line).SubstringByTextElements(0, Longest).TrimEnd();
}
