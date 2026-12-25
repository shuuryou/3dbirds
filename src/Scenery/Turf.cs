using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>Short, thick grass that has never known anything but wind.</summary>
public static class Turf
{
    /// <summary>
    /// A tussock: blades that all start from one place and fan out. It can stand anywhere, also on a roof or a rock.
    /// </summary>
    /// <param name="wind">How far the tips lean over and move about; 1 is a fresh breeze from the left.</param>
    public static void AddTuft(Stage stage, Vector3 foot, int blades, float height, Vector3 color, float wind = 1)
    {
        for (int i = 0; i < blades; i++)
        {
            float angle = stage.Between(0, MathF.Tau);
            float reach = height * stage.Between(0.15f, 0.75f);
            var tip = foot + Mathematics.OnCircle(angle, reach, height * stage.Between(0.6f, 1.1f));
            tip.X += 0.45f * height * wind;
            var root = foot + Mathematics.OnCircle(angle, reach * 0.25f);
            AddBlade(stage, root, tip, color.Jitter(stage.Rng, 0.16f), 3.5f * height * wind);
        }
    }

    /// <summary>
    /// The root stays put and the tip blows about: every corner of a triangle has its own share of the wind. The dark
    /// root is a cheap trick as well, for the shade that thick grass has at the bottom.
    /// </summary>
    static void AddBlade(Stage stage, Vector3 root, Vector3 tip, Vector3 color, float sway)
    {
        var halfWidth = new Vector3(0.035f, 0, 0);
        // A normal that points up gives grass the light of the ground it grows on, instead of a glittering of facets.
        var normal = Vector3.Normalize(new Vector3(0.1f, 1, 0.35f));
        stage.Solid.Raw(root - halfWidth, normal, color * 0.72f, default);
        stage.Solid.Raw(root + halfWidth, normal, color * 0.72f, default);
        stage.Solid.Raw(tip, normal, color * 1.12f, new Vector2(sway, 0));
    }
}
