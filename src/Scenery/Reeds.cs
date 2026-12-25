using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>A tuft of reeds or tall grass: flat blades that taper to a point.</summary>
public static class Reeds
{
    /// <param name="at">Middle of the tuft; the height is ignored, every blade finds its own ground.</param>
    /// <param name="spread">Radius of the tuft in meters.</param>
    /// <param name="width">Of a blade, in meters. Fine grass close to the camera needs less than reeds.</param>
    public static void Add(Stage stage, Vector3 at, int count, float height, Vector3 color, float spread,
        float width = 0.06f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = stage.Between(0, MathF.Tau);
            // The square root spreads the blades evenly; without it they would crowd in the middle.
            float distance = MathF.Sqrt(stage.Rng.NextSingle()) * spread;
            var foot = stage.OnGround(at.X + MathF.Cos(angle) * distance, at.Z + MathF.Sin(angle) * distance);
            AddBlade(stage, foot, height * stage.Between(0.6f, 1.15f), color, width);
        }
    }

    static void AddBlade(Stage stage, Vector3 foot, float height, Vector3 color, float width)
    {
        var mesh = stage.Solid;
        var stem = new Vector3(stage.Between(-0.18f, 0.22f), 1, stage.Between(-0.15f, 0.15f)) * height;
        var shade = color.Jitter(stage.Rng, 0.18f);
        var halfWidth = new Vector3(width / 2, 0, 0);

        var bendLeft = foot + stem * 0.6f - halfWidth * 0.7f;
        var bendRight = foot + stem * 0.6f + halfWidth * 0.7f;
        var tip = foot + stem + new Vector3(0.06f, 0, 0);
        mesh.Sway = 0;
        mesh.Quad(foot - halfWidth, foot + halfWidth, bendRight, bendLeft, shade);
        mesh.Tri(bendLeft, bendRight, tip, shade * 1.1f);
    }
}
