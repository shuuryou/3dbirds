using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>The knobbly Dutch willow, cut back every few years so it sprouts a crown of straight shoots.</summary>
public static class PollardWillow
{
    const int ShootCount = 34;

    static readonly Vector3 Bark = Hex(0x54463A);

    /// <param name="trunk">Height of the trunk in meters, up to the knob.</param>
    public static void Add(Stage stage, Vector3 at, float trunk, List<Perch>? perches, Vector3 shootColor)
    {
        var mesh = stage.Solid;
        var bark = Bark.Jitter(stage.Rng, 0.1f);
        var knob = at + new Vector3(stage.Between(-0.25f, 0.25f), trunk, 0);
        mesh.Tube(at + new Vector3(0, -0.2f, 0), knob, 0.34f, 0.27f, 7, bark);
        mesh.Blob(knob, new Vector3(0.5f, 0.38f, 0.5f), detail: 1, lumpiness: 0.25f, stage.Rng.Next(),
            _ => bark.Jitter(stage.Rng, 0.12f));

        for (int i = 0; i < ShootCount; i++)
        {
            var (middle, tip, direction) = AddShoot(stage, knob, shootColor);
            if (perches == null || i % 2 != 0) continue;
            var spot = Vector3.Lerp(middle, tip, stage.Between(0.3f, 0.9f));
            perches.Add(new Perch(spot, Vector3.Normalize(direction with { Y = 0.4f })));
        }
        mesh.Sway = 0;
    }

    /// <summary>A thin shoot in two pieces; the upper one bends upward and moves more in the wind.</summary>
    static (Vector3 Middle, Vector3 Tip, Vector3 Direction) AddShoot(Stage stage, Vector3 knob, Vector3 color)
    {
        var mesh = stage.Solid;
        float angle = stage.Between(0, MathF.Tau);
        float lean = stage.Between(0.05f, 0.85f);
        float length = stage.Between(1.5f, 2.7f);
        var direction = Vector3.Normalize(OnCircle(angle, lean, y: 1));

        var root = knob + direction * 0.25f;
        var middle = root + direction * length * 0.5f;
        var tip = middle + Vector3.Normalize(direction + new Vector3(0, 0.25f, 0)) * length * 0.5f;
        mesh.Sway = 0.2f;
        mesh.Tube(root, middle, 0.035f, 0.024f, 3, color.Jitter(stage.Rng, 0.15f), caps: false);
        mesh.Sway = 0.5f;
        mesh.Tube(middle, tip, 0.024f, 0.008f, 3, color.Jitter(stage.Rng, 0.15f), caps: false);
        return (middle, tip, direction);
    }
}
