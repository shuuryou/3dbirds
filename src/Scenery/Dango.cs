using System.Numerics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Three rice dumplings on a stick, as they are eaten under the cherry trees: pink for the blossom, white for the snow
/// that has just gone, and green for the grass that is coming.
/// </summary>
public static class Dango
{
    public const float Radius = 0.092f;     // meters
    public const float Length = 0.68f;      // of the stick

    public static readonly Vector3 StickColor = Hex(0xC9A878);

    /// <summary>From the end that one holds to the end that one eats first.</summary>
    static readonly Vector3[] Colors = [Hex(0x9DBB5C), Hex(0xF8F3E8), Hex(0xF08FA8)];

    public static int Count => Colors.Length;

    /// <summary>Where the dumplings are on a stick that begins at <paramref name="near"/>.</summary>
    public static IEnumerable<(Vector3 Spot, Vector3 Color)> Dumplings(Vector3 near, Vector3 direction)
    {
        direction = Vector3.Normalize(direction);
        for (int i = 0; i < Colors.Length; i++)
            yield return (near + direction * (0.20f + i * Radius * 1.95f), Colors[i]);
    }
}
