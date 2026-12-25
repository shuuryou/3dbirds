using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// Landings that go wrong, for birds with some <see cref="Species.FlightStyle.Clumsiness"/>. They touch the ground too
/// early and too fast, and roll to where they wanted to be. Afterward they can pretend that they meant to.
/// </summary>
public sealed class Stumbling(Stage stage, RestingBehavior resting, Random rng)
{
    const float RollLength = 1.5f;          // body lengths
    const float LevelEnough = 0.4f;         // meters of difference in height: nobody rolls over the edge of a cliff

    /// <summary>
    /// The place just short of its perch where the bird will touch the ground, or null for a landing that goes well.
    /// </summary>
    public Vector3? Plan(Bird bird)
    {
        float clumsiness = bird.Species.Flight.Clumsiness;
        if (clumsiness <= 0 || !resting.IsOnGround(bird.Perch) || rng.NextSingle() > clumsiness) return null;

        var approach = (bird.Seat - bird.Position) with { Y = 0 };
        if (approach.Length() < 1) return null;
        var spot = bird.Seat - Vector3.Normalize(approach) * RollLength * bird.Size;
        float ground = stage.Ground(spot.X, spot.Z);
        if (MathF.Abs(ground - bird.Perch.Position.Y) > LevelEnough) return null;
        bird.SittingYaw = MathF.Atan2(approach.X, approach.Z);
        return spot with { Y = ground + bird.FootDrop };
    }

    /// <summary>
    /// Moves it along the ground and answers whether it has arrived. What the body does meanwhile is in
    /// <see cref="Bird.Transform"/>.
    /// </summary>
    public bool Roll(Bird bird)
    {
        float progress = MathF.Min(bird.ModeTime / Bird.TumbleSeconds, 1);
        float slowing = 1 - (1 - progress) * (1 - progress);
        var place = Vector3.Lerp(bird.StumbleAt ?? bird.Seat, bird.Seat, slowing);
        bird.Position = place with { Y = stage.Ground(place.X, place.Z) + bird.FootDrop };
        bird.Velocity = Vector3.Zero;
        return progress >= 1;
    }
}
