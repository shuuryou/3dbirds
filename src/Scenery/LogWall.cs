using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>Round logs stacked on top of each other: the wall of a cabin, a shelter or a storehouse.</summary>
public static class LogWall
{
    /// <summary>The logs sink into each other a little, or the wind would blow through.</summary>
    const float Overlap = 0.93f;

    /// <param name="foot">The left end of the lowest log.</param>
    /// <param name="end">The right end of the lowest log.</param>
    /// <param name="height">In meters.</param>
    /// <param name="radius">Of a log.</param>
    /// <param name="span">
    /// For walls that are not a rectangle: which part of the length is there at a height above the foot, from 0 to 1.
    /// </param>
    /// <param name="outside">How far the logs stick out at the corners.</param>
    public static void Add(Stage stage, Vector3 foot, Vector3 end, float height, float radius, Vector3 wood,
        Func<float, (float From, float To)>? span = null, float outside = 0.22f)
    {
        var along = Vector3.Normalize(end - foot);
        for (float y = radius; y < height; y += radius * 2 * Overlap)
        {
            var (from, to) = span?.Invoke(y) ?? (0, 1);
            if (to - from < 0.03f) continue;
            var up = new Vector3(0, y, 0);
            float sticksOut = outside * stage.Between(0.8f, 1.2f);
            var left = Vector3.Lerp(foot, end, from) + up - along * sticksOut;
            var right = Vector3.Lerp(foot, end, to) + up + along * sticksOut;
            stage.Solid.Tube(left, right, radius, radius * stage.Between(0.9f, 1), 8, wood.Jitter(stage.Rng, 0.16f));
        }
    }
}
