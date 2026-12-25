using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Scenery;

/// <summary>Places to float, for birds that swim; the wet sister of <see cref="GroundPerches"/>.</summary>
public static class WaterPerches
{
    const int MaxTries = 4000;
    const float ShallowestWater = 0.35f;        // meters; a goose needs room for its feet
    const float ClearOfObstacles = 0.6f;

    /// <summary>
    /// Scatters them over the rectangle, at least <paramref name="gap"/> meters apart, where the water is deep enough
    /// and nothing sticks out of it. So place boats and rocks first, and give those that are no obstacle for a bird in
    /// the air in <paramref name="except"/>.
    /// </summary>
    /// <param name="except">Circles to keep free: the middle as (x, z), and the radius.</param>
    public static void Add(Stage stage, List<Perch> perches, float minX, float maxX, float minZ, float maxZ, int count,
        float gap, params (Vector2 Middle, float Radius)[] except)
    {
        if (stage.Water is not { } water) throw new InvalidOperationException("Water perches need water.");
        for (int tries = 0; count > 0 && tries < MaxTries; tries++)
        {
            var spot = new Vector3(stage.Between(minX, maxX), water.Level, stage.Between(minZ, maxZ));
            if (stage.Ground(spot.X, spot.Z) > water.Level - ShallowestWater) continue;
            if (except.Any(circle => Vector2.Distance(circle.Middle, new(spot.X, spot.Z)) < circle.Radius)) continue;
            if (stage.Obstacles.Any(obstacle => IsBeside(obstacle, spot))) continue;
            if (perches.Any(perch => Vector3.DistanceSquared(perch.Position, spot) < gap * gap)) continue;
            perches.Add(new Perch(spot, Vector3.UnitY) { IsAfloat = true });
            count--;
        }
    }

    /// <summary>Only counts what comes down to the water: under the crown of a tree there is plenty of room.</summary>
    static bool IsBeside(Obstacle obstacle, Vector3 spot)
    {
        if (obstacle.Center.Y - obstacle.Radii.Y > spot.Y + 1.5f) return false;
        var away = (spot - obstacle.Center) with { Y = 0 };
        var reach = obstacle.Radii + new Vector3(ClearOfObstacles);
        return (away / reach).LengthSquared() < 1;
    }
}
