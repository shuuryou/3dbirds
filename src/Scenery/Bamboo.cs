using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// One culm of giant bamboo: a hollow pole with a joint every few hand widths, that comes out of the ground as thick as
/// it will ever be and leans over at the top under the weight of its leaves.
/// </summary>
public static class Bamboo
{
    static readonly Vector3[] Greens = [Hex(0x7E9E45), Hex(0x5F8A42), Hex(0x8FA850), Hex(0xA8A858)];
    static readonly Vector3[] Leaves = [Hex(0x86A83C), Hex(0x6E9638), Hex(0x9AB548)];

    /// <param name="leaves">How many sprays of leaves; three triangles each.</param>
    public static void Add(Stage stage, Vector3 at, float height, int leaves)
    {
        const int joints = 7;
        var mesh = stage.Solid;
        var green = Greens[stage.Rng.Next(Greens.Length)].Jitter(stage.Rng, 0.10f);
        var lean = OnCircle(stage.Between(0, MathF.Tau), height * stage.Between(0.06f, 0.18f));
        float radius = height * 0.0085f;

        Vector3 PointAt(float t) => at + new Vector3(0, height * (t - 0.04f * t * t), 0) + lean * t * t * t;

        for (int i = 0; i < joints; i++)
        {
            float from = i / (float)joints;
            float to = (i + 1f) / joints;
            mesh.Sway = 1.6f * from * from;
            // A little darker toward every joint, and a pale ring on it.
            mesh.Tube(PointAt(from), PointAt(to), radius * (1 - 0.7f * from), radius * (1 - 0.7f * to), 5, green * 1.1f,
                caps: false, endColor: green * 0.72f);
        }
        for (int i = 0; i < leaves; i++)
        {
            float t = 0.45f + 0.56f * MathF.Sqrt(stage.Rng.NextSingle());
            var spot = PointAt(t) + OnCircle(stage.Between(0, MathF.Tau), stage.Between(0.2f, 1.1f));
            mesh.Sway = 1.6f * t * t;
            AddSpray(stage, spot, stage.Between(0.35f, 0.65f));
        }
        mesh.Sway = 0;
    }

    /// <summary>Three narrow leaves from one point, all hanging a little.</summary>
    static void AddSpray(Stage stage, Vector3 at, float length)
    {
        var color = Leaves[stage.Rng.Next(Leaves.Length)].Jitter(stage.Rng, 0.16f);
        float turn = stage.Between(0, MathF.Tau);
        for (int leaf = -1; leaf <= 1; leaf++)
        {
            var tip = at + OnCircle(turn + leaf * 0.7f, length, -0.45f * length);
            var across = OnCircle(turn + leaf * 0.7f + MathF.Tau / 4, length * 0.13f, 0.04f);
            var middle = Vector3.Lerp(at, tip, 0.35f);
            stage.Solid.Tri(middle - across, middle + across, tip, color);
        }
    }
}
