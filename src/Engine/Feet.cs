using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// The feet of one animal, on their way over soft ground. Whoever has feet says every frame where each of them is. Here
/// it is noticed when one comes down, and that is the moment at which it leaves a print. So there is one rule for a
/// sparrow, a moose and an alien in slippers, and a leap needs no rule at all: the feet are up, and then they are down.
/// </summary>
/// <param name="count">How many it has.</param>
public sealed class Feet(int count)
{
    // Heights, as a share of the size of the foot. They differ, or a foot that drags along would press all the time.
    const float DownBelow = 0.13f;
    const float UpAbove = 0.26f;
    const float SlipsAfter = 1.1f;          // foot sizes: whoever shuffles on without lifting it leaves a print as well

    readonly bool[] _isDown = new bool[count];
    readonly Vector3[] _printedAt = new Vector3[count];
    Vector3 _spot;
    float _ground;

    /// <summary>Call first, every frame.</summary>
    /// <param name="spot">Where the animal is. The ground there counts as the ground for all of its feet.</param>
    public void StandAt(Stage stage, Vector3 spot)
    {
        if (spot == _spot) return;          // most birds sit still most of the time, and the ground costs some sums
        _spot = spot;
        _ground = stage.Ground(spot.X, spot.Z);
    }

    /// <param name="place">The middle of the sole, in the world.</param>
    /// <param name="yaw">Which way the toes point, in radians: 0 is toward the viewer.</param>
    /// <param name="size">The length of the print in meters.</param>
    public void Put(Stage stage, int foot, Vector3 place, float yaw, PrintShape shape, float size)
    {
        if (stage.Footprints is not { } prints) return;
        float height = place.Y - _ground;
        if (height > size * UpAbove) _isDown[foot] = false;
        bool isBuried = height < -size;     // a guest who waits below the ground until it is needed
        if (height > size * DownBelow || isBuried) return;

        bool hasSlipped = Vector3.DistanceSquared(place, _printedAt[foot]) > size * size * SlipsAfter * SlipsAfter;
        if (_isDown[foot] && !hasSlipped) return;
        _isDown[foot] = true;
        _printedAt[foot] = place;
        prints.Press(shape, stage.OnGround(place.X, place.Z), yaw, size);
    }

    /// <summary>It flies, swims, or has gone.</summary>
    public void LiftAll() => Array.Clear(_isDown);
}
