using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Posts with two rails, following the ground.</summary>
public static class Fence
{
    const float PostGap = 1.9f;             // meters, stretched a little to fit
    const float LowerRail = 0.45f;          // share of the post height
    const float UpperRail = 0.82f;

    static readonly Vector3 SnowColor = Hex(0xF5F9FF);

    /// <param name="from">Start as (x, z).</param>
    /// <param name="to">End as (x, z).</param>
    /// <param name="snow">Height of the caps of snow on the posts, 0 for none.</param>
    /// <param name="perches">Receives every post and the middle of every upper rail.</param>
    public static void Add(Stage stage, Vector2 from, Vector2 to, Vector3 wood, float snow, List<Perch>? perches,
        float height = 1.05f)
    {
        int spans = Math.Max(1, (int)(Vector2.Distance(from, to) / PostGap));

        Vector3 PostFoot(int i)
        {
            var spot = Vector2.Lerp(from, to, i / (float)spans);
            return stage.OnGround(spot.X, spot.Y);
        }

        for (int i = 0; i <= spans; i++)
        {
            var foot = PostFoot(i);
            var top = AddPost(stage, foot, height, wood, snow);
            perches?.Add(new Perch(top, Vector3.UnitY));
            if (i == spans) break;

            var nextFoot = PostFoot(i + 1);
            AddRail(stage, foot, nextFoot, height * LowerRail, wood, snow);
            var middle = AddRail(stage, foot, nextFoot, height * UpperRail, wood, snow);
            perches?.Add(new Perch(middle, Vector3.UnitY));
        }
    }

    /// <summary>Returns the top, on the snow if there is any.</summary>
    static Vector3 AddPost(Stage stage, Vector3 foot, float height, Vector3 wood, float snow)
    {
        var top = foot + new Vector3(0, height * stage.Between(0.95f, 1.05f), 0);
        stage.Solid.Tube(foot - new Vector3(0, 0.3f, 0), top, 0.085f, 0.075f, 6, wood.Jitter(stage.Rng, 0.12f));
        if (snow <= 0) return top;

        var snowTop = top + new Vector3(0, snow * 0.7f, 0);
        stage.Solid.Tube(top, snowTop, 0.12f, 0.05f, 6, SnowColor);
        return snowTop;
    }

    /// <summary>Returns the place in the middle of the rail where a bird would sit.</summary>
    static Vector3 AddRail(Stage stage, Vector3 foot, Vector3 nextFoot, float level, Vector3 wood, float snow)
    {
        var start = foot + new Vector3(0, level, 0);
        var end = nextFoot + new Vector3(0, level, 0);
        stage.Solid.Tube(start, end, 0.045f, 0.045f, 4, wood.Jitter(stage.Rng, 0.1f), caps: false);

        var above = new Vector3(0, 0.05f, 0);
        if (snow > 0) stage.Solid.Tube(start + above, end + above, 0.05f, 0.05f, 4, SnowColor, caps: false);
        float seat = 0.05f + (snow > 0 ? 0.05f : 0);
        return (start + end) / 2 + new Vector3(0, seat, 0);
    }
}
