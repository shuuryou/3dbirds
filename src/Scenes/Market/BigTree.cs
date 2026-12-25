using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Market;

/// <summary>The tree that the whole town went to look at when it arrived on its truck.</summary>
static class BigTree
{
    public const float Height = 12.2f;      // meters, up to the tip

    /// <summary>From the foot of the tree to the middle of its star.</summary>
    public static readonly Vector3 StarAbove = new(0, Height + 0.15f, 0.12f);

    const int TwinklingGroups = 3;

    static readonly Vector3[] Glass = [Hex(0xD22A32), Hex(0xE8B23A), Hex(0xD22A32), Hex(0xE6E2EE)];

    public static void Add(Stage stage, Vector3 at, List<Perch> perches)
    {
        var crown = Conifer.Add(stage, at, Height, snow: 0.45f, perches, green: Hex(0x24503A), hasFreeTip: false);
        WindLights(stage, at, crown);
        HangBaubles(stage, at, crown);
        AddSocket(stage, at);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, Height * 0.38f, 0), new(2.3f, Height * 0.42f, 2.3f)));
        // Around the foot a fence of logs, so that nobody walks into the lowest branches.
        for (int i = 0; i < 18; i++)
        {
            var foot = at + OnCircle(i * MathF.Tau / 18, 2.75f);
            stage.Solid.Tube(foot - new Vector3(0, 0.2f, 0), foot + new Vector3(0, 0.42f, 0), 0.09f, 0.09f, 6,
                Hex(0x6E4A34));
            stage.Solid.Ball(foot + new Vector3(0, 0.45f, 0), new(0.12f, 0.06f, 0.12f), detail: 1, Hex(0xEAF0FB));
        }
    }

    /// <summary>The brass cap on the tip. It carries the star, and the strings of lights are tied to it.</summary>
    static void AddSocket(Stage stage, Vector3 at)
    {
        var top = at + StarAbove;
        stage.Solid.Tube(top - new Vector3(0, 0.72f, 0.10f), top - new Vector3(0, 0.24f, 0.04f), 0.15f, 0.05f, 8,
            Hex(0xB08A4A));
    }

    /// <summary>
    /// One long string in a spiral. The bulbs are divided over three meshes in turn, and each mesh gets brighter and
    /// darker at its own pace: the whole tree twinkles, at the price of three numbers per frame.
    /// </summary>
    static void WindLights(Stage stage, Vector3 at, Conifer.Crown crown)
    {
        const int bulbs = 170;
        const float rounds = 11;
        // The string begins at the edge of a layer and climbs up its needles, until those of the next one cover it.
        const float covered = 0.66f;
        var onTop = new Vector3(0, 0.05f, 0);
        var groups = Enumerable.Range(0, TwinklingGroups).Select(_ => new MeshBuilder { Glow = 2.3f }).ToArray();
        for (int i = 0; i < bulbs; i++)
        {
            // Lower rounds are longer. The square root gives them more bulbs.
            float up = 1 - MathF.Sqrt(1 - i / (float)bulbs);
            float place = up * crown.Layers;
            int layer = Math.Min((int)place, crown.Layers - 1);
            float outward = float.Lerp(0.98f, covered, place - layer);
            var spot = crown.OnNeedles(layer, up * rounds * MathF.Tau, outward) + onTop;
            if (spot.Z < at.Z - 1.2f) continue;             // round the back, where only the church would see it
            groups[i % TwinklingGroups].Ball(spot, new(0.062f), detail: 1, Hex(0xFFCB78));
        }
        for (int group = 0; group < TwinklingGroups; group++)
        {
            float pace = 1.1f + 0.37f * group;
            float phase = group * 2.1f;
            stage.Props.Add(new Prop(groups[group], _ => Matrix4x4.Identity, Tint: time =>
                new Vector4(new Vector3(0.80f + 0.28f * MathF.Sin(time * pace + phase)), 1)));
        }
    }

    /// <summary>Under the tips of the branches: two out of three below, where there is room, and fewer above.
    /// </summary>
    static void HangBaubles(Stage stage, Vector3 at, Conifer.Crown crown)
    {
        var mesh = new MeshBuilder { Glow = 0.16f };
        int count = 0;
        for (int layer = 0; layer < crown.Layers - 1; layer++)
        {
            float up = layer / (float)crown.Layers;
            float size = 0.17f - 0.06f * up;
            bool isLow = up < 0.5f;
            for (int branch = 0; branch < Conifer.Crown.TipsPerLayer; branch++)
            {
                bool isEveryThird = (branch + layer) % 3 == 0;
                if (isEveryThird == isLow) continue;
                count++;
                var tip = crown.Tip(layer, branch);
                if (tip.Z < at.Z - 1) continue;
                // The needles end a little above the middle of the ball, so that it hangs on them.
                mesh.Ball(tip - new Vector3(0, size * 0.85f, 0), new(size), detail: 2, Glass[count % Glass.Length]);
            }
        }
        stage.Props.Add(new Prop(mesh, _ => Matrix4x4.Identity, SurfaceKind.Glossy));
    }
}
