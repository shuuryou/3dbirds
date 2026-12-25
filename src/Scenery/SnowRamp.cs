using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Scenery;

/// <summary>
/// A ski jump of packed snow that ends in mid-air, for somebody with plans. It runs along X, and sweeps up toward the
/// lip.
/// </summary>
/// <param name="Foot">Where it begins, on the ground.</param>
/// <param name="Lip">The end of the track, up in the air.</param>
/// <param name="Width">In meters.</param>
public sealed record SnowRamp(Vector3 Foot, Vector3 Lip, float Width)
{
    /// <summary>1 if it leads to the right, -1 if to the left.</summary>
    public int Heading => MathF.Sign(Lip.X - Foot.X);

    /// <summary>A point on the track: 0 is the foot, 1 the lip.</summary>
    public Vector3 PointAt(float along)
    {
        float sweep = 0.45f * along + 0.55f * along * along;        // flat at first, and steeper and steeper
        return Vector3.Lerp(Foot, Lip, along) with { Y = float.Lerp(Foot.Y, Lip.Y, sweep) };
    }

    /// <summary>How steep the track is there, in radians.</summary>
    public float SlopeAt(float along)
    {
        var ahead = PointAt(along + 0.02f) - PointAt(along - 0.02f);
        return MathF.Atan2(ahead.Y, MathF.Abs(ahead.X));
    }

    public void Add(Stage stage)
    {
        // Meters below the surface: the nearest of the top, the two sides and the end. Round corners, as snow has.
        float Depth(Vector3 place)
        {
            float along = (place.X - Foot.X) / (Lip.X - Foot.X);
            float below = PointAt(Math.Clamp(along, 0, 1)).Y - place.Y;
            float slumped = 0.12f * below + 0.25f * (Noise(place.X * 1.3f, place.Y * 1.1f) - 0.4f);
            float fromSide = Width / 2 + slumped - MathF.Abs(place.Z - Foot.Z);
            float fromEnd = (Lip.X - place.X) * Heading - 0.38f * below * SmoothStep(0, 1.2f, below);
            // A low bank along both edges keeps the pilot on the track.
            below += 0.10f * SmoothStep(Width * 0.34f, Width * 0.46f, MathF.Abs(place.Z - Foot.Z));
            return Sculpture.SoftMin(Sculpture.SoftMin(below, fromSide, 0.25f), fromEnd, 0.2f);
        }

        var low = new Vector3(MathF.Min(Foot.X, Lip.X) - 0.6f, Foot.Y - 1.6f, Foot.Z - Width);
        var high = new Vector3(MathF.Max(Foot.X, Lip.X) + 0.6f, Lip.Y + 0.6f, Foot.Z + Width);
        Ice.Add(stage, Depth, low, high, cell: 0.19f, age: 0.25f);
    }
}
