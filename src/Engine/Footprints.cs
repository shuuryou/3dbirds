using System.Numerics;

namespace Birds3D.Engine;

/// <summary>Stores ground marks from Feet and RollingTrack. PrintMesh uploads them for prints.frag.</summary>
/// <param name="color">Of the ground, as in the scene.</param>
/// <param name="lasts">Seconds until a print has gone: short where it snows, long in mud.</param>
/// <param name="softness">
/// How well a print shows at (x, z): 1 in fresh snow, 0 on stone or grass. Without it the ground is soft everywhere.
/// </param>
public sealed class Footprints(Stage stage, Vector3 color, float lasts, Func<float, float, float>? softness = null)
{
    /// <summary>The most there can be at a time. After that the oldest makes room.</summary>
    public const int Most = 700;

    const float TooFaint = 0.06f;           // a softness below which nothing is left at all
    const float SamePlace = 0.55f;          // of the size of a print

    readonly Print[] _prints = new Print[Most];
    readonly List<Print> _old = [];
    int _pressed;                           // so far; the newest print has this number minus one

    public Vector3 Color => color;
    public float Lasts => lasts;

    /// <summary>Seconds since the scene began.</summary>
    public float Clock { get; private set; }

    /// <summary>How many have been pressed since then.</summary>
    public int Pressed => _pressed;

    /// <summary>A ring: when the last place is taken, the next print goes to the first place again.</summary>
    public IReadOnlyList<Print> Fresh => _prints;

    /// <summary>What was there before we came. Complete once the scene is built.</summary>
    public IReadOnlyList<Print> OldOnes => _old;

    /// <summary>Goes up with every change, so that <see cref="PrintMesh"/> can see that there is work to do.</summary>
    public int Changes { get; private set; }

    /// <summary>One bit of news per place in the ring, for <see cref="PrintMesh"/>, which also clears it.</summary>
    public bool[] IsChanged { get; } = new bool[Most];

    public void Update(float dt) => Clock += dt;

    /// <summary>Makes a print, if the ground is soft there.</summary>
    /// <returns>Its number, or null if the ground is too hard or under water.</returns>
    public int? Press(PrintShape shape, Vector3 place, float yaw, float size, float length = 0)
    {
        float strength = SoftnessAt(place);
        if (strength < TooFaint) return null;
        var print = new Print(shape, place, yaw, size, length, strength, Clock, _pressed);
        if (!print.IsLine) WipeOut(place, size * SamePlace);
        Store(print);
        return _pressed++;
    }

    /// <summary>For a line that is still getting longer. It stays as old as it was.</summary>
    /// <returns>False if it is not there any more.</returns>
    public bool Lengthen(int number, float yaw, float length)
    {
        var print = _prints[number % Most];
        if (print.Number != number) return false;
        Store(print with { Yaw = yaw, Length = length });
        return true;
    }

    /// <summary>For building a scene: a print from before we came, half snowed over or blown shut. It stays.</summary>
    public void PressOld(PrintShape shape, Vector3 place, float yaw, float size, float strength, float length = 0)
    {
        strength *= SoftnessAt(place);
        if (strength > TooFaint) _old.Add(new Print(shape, place, yaw, size, length, strength, Born: 0, Print.Old));
    }

    /// <summary>
    /// Whoever steps into a print replaces it. Otherwise a bird that hops about on one spot would dig a black hole.
    /// </summary>
    void WipeOut(Vector3 place, float radius)
    {
        for (int i = 0; i < Most; i++)
        {
            var print = _prints[i];
            if (print.Strength <= 0 || print.IsLine) continue;
            if (Vector3.DistanceSquared(print.Place, place) > radius * radius) continue;
            Store(print with { Strength = 0 });
        }
    }

    void Store(Print print)
    {
        int slot = print.Number % Most;
        _prints[slot] = print;
        IsChanged[slot] = true;
        Changes++;
    }

    float SoftnessAt(Vector3 place)
    {
        if (IsUnderWater(place)) return 0;
        return Math.Clamp(softness?.Invoke(place.X, place.Z) ?? 1, 0, 1);
    }

    bool IsUnderWater(Vector3 place)
    {
        if (stage.Water is not { } water || stage.Ground(place.X, place.Z) > water.Level) return false;
        return water.Area is not var (back, front)
            || place.X > back.X && place.X < front.X && place.Z > back.Y && place.Z < front.Y;
    }
}
