using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A thin climber that has run out of tree and dangles, with a pair of leaves at every step.</summary>
public static class HangingVine
{
    /// <param name="keepClear">
    /// For a vine in front of something uneven: gets a place, and returns the nearest place where the vine has room.
    /// </param>
    public static void Add(Stage stage, Vector3 from, float length, float leafSize = 0.25f,
        Func<Vector3, Vector3>? keepClear = null)
    {
        var mesh = stage.Solid;
        var green = Hex(0x4C8A34).Jitter(stage.Rng, 0.22f);
        int steps = Math.Max(2, (int)(length / (leafSize * 0.9f)));
        var point = from;
        var hold = from;                    // the vine hangs straight down from here
        for (int i = 1; i <= steps; i++)
        {
            // The further from its hold, the more the wind can do.
            mesh.Sway = 1.2f * i / steps;
            var plumb = hold with { Y = from.Y - length * i / steps };
            // Whatever it hangs over becomes its new hold, so below a bulge it does not swing back.
            if (keepClear != null) hold = keepClear(plumb);
            var next = new Vector3(hold.X + 0.10f * MathF.Sin(i * 0.9f + from.X), plumb.Y, hold.Z);
            mesh.Tube(point, next, 0.018f, 0.014f, 3, green * 0.6f, caps: false);
            foreach (int side in new[] { -1, 1 })
            {
                float size = leafSize * stage.Between(0.7f, 1.2f) * (1 - 0.4f * i / steps);
                var tip = next + new Vector3(side * 0.75f, -0.7f, stage.Between(0, 0.5f)) * size;
                var middle = Vector3.Lerp(next, tip, 0.45f);
                var across = new Vector3(0.7f, side * 0.75f, 0) * size * 0.30f;
                mesh.Tri(next, middle + across, tip, green);
                mesh.Tri(next, middle - across, tip, green * 1.2f);
            }
            point = next;
        }
        mesh.Sway = 0;
    }
}
