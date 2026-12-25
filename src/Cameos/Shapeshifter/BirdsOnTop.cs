using System.Numerics;
using Birds3D.Flocking;

namespace Birds3D.Cameos.Shapeshifter;

/// <summary>
/// The birds that find the new lantern rather comfortable. Whoever moves the perch moves the bird, so all it takes to
/// give them a ride is to tell every perch, in every frame, where the stone is now.
/// </summary>
sealed class BirdsOnTop(Flock flock)
{
    const float ShoulderToShoulder = 0.50f;     // body lengths between two neighbors

    readonly List<Bird> _riders = [];

    public int Count => _riders.Count;

    /// <summary>Where the riders sit, in meters from the middle of the cap: the next always beside the last.</summary>
    float PlaceOf(int number)
    {
        float width = ShoulderToShoulder * _riders[number].Size;
        // 0, then right, left, further right: whoever arrives finds the row full and sits down at an end.
        int step = (number + 1) / 2 * (number % 2 == 1 ? 1 : -1);
        return step * width;
    }

    /// <summary>The nearest bird that has nothing better to do comes over.</summary>
    /// <param name="seat">Turns meters from the middle of the cap into a place in the world.</param>
    public void Invite(Func<float, Vector3> seat)
    {
        var middle = seat(0);
        var bird = flock.Birds
            .Where(bird => bird.Mode == BirdMode.Perched && !_riders.Contains(bird))
            .MinBy(bird => Vector3.Distance(bird.Position, middle));
        if (bird == null) return;
        _riders.Add(bird);
        bird.IsUnderOrders = true;
        bird.HeadYawGoal = 0;
        bird.FlyTo(seat(PlaceOf(_riders.Count - 1)));
        bird.SittingYaw = 0.12f * (_riders.Count - 2);      // they look at us, more or less
    }

    public bool AreAllSitting => _riders.All(bird => bird.Mode == BirdMode.Perched);

    /// <summary>Call every frame while the lantern moves.</summary>
    public void Carry(Func<float, Vector3> seat, float time)
    {
        for (int i = 0; i < _riders.Count; i++)
        {
            var bird = _riders[i];
            if (bird.Mode != BirdMode.Perched) continue;
            bird.Perch = new Perch(seat(PlaceOf(i)), Vector3.UnitY);
            // Look left, look right. Nobody looks down.
            bird.HeadYawGoal = MathF.Round(1.4f * MathF.Sin(time * 0.9f + i * 2.1f)) * 0.8f;
        }
    }

    public void Forget() => _riders.Clear();
}
