using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;

namespace Birds3D.Scenery;

/// <summary>Resting places on open ground.</summary>
public static class GroundPerches
{
    const int MaxTries = 4000;

    /// <summary>
    /// Scatters perches over the rectangle, at least <paramref name="gap"/> meters apart. Skips water and anything
    /// registered as an obstacle, so place houses and trees first.
    /// </summary>
    /// <param name="wading">
    /// For birds with long legs: how deep the water may be, in meters. They then stand on the bed, and nowhere else.
    /// </param>
    public static void Add(Stage stage, List<Perch> perches, float minX, float maxX, float minZ, float maxZ,
        int count, float gap = 0.8f, float wading = 0)
    {
        for (int tries = 0; count > 0 && tries < MaxTries; tries++)
        {
            float x = stage.Between(minX, maxX);
            float z = stage.Between(minZ, maxZ);
            if (stage.Water is { } water && !IsRightDepth(water.Level - stage.Ground(x, z), wading)) continue;

            var spot = stage.OnGround(x, z);
            if (stage.Obstacles.Any(obstacle => StandsOn(obstacle, spot))) continue;
            if (perches.Any(perch => Vector3.DistanceSquared(perch.Position, spot) < gap * gap)) continue;

            perches.Add(new Perch(spot, Vector3.UnitY));
            count--;
        }
    }

    /// <summary>On land the depth is below zero. Whoever does not wade keeps 5 cm above the water.</summary>
    static bool IsRightDepth(float depth, float wading) =>
        wading > 0 ? depth > 0.05f && depth <= wading : depth <= -0.05f;

    static bool StandsOn(Obstacle obstacle, Vector3 spot)
    {
        float distance = Vector3.Distance(obstacle.Center with { Y = 0 }, spot with { Y = 0 });
        return distance < MathF.Max(obstacle.Radii.X, obstacle.Radii.Z) * 0.85f;
    }
}
