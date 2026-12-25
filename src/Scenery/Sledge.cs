using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A wooden sledge, 1.3 meters long, facing +Z, with its runners at height 0.</summary>
public static class Sledge
{
    /// <summary>Where the rope is tied on.</summary>
    public static readonly Vector3 Front = new(0, 0.30f, 0.72f);

    /// <summary>From the middle to a runner, in meters, and how thick that is.</summary>
    public const float HalfTrack = 0.27f;
    public const float RunnerWidth = 0.052f;

    static readonly Vector3 Wood = Hex(0x9A6A3C);

    public static void AddTo(MeshBuilder mesh)
    {
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * HalfTrack;
            mesh.Hose([new(x, 0.03f, -0.62f), new(x, 0.03f, 0.45f), new(x, 0.12f, 0.66f), new(x, 0.32f, 0.72f)],
                [0.026f, 0.026f, 0.026f, 0.022f], sides: 6, Wood);
            foreach (float z in new[] { -0.45f, 0.30f })
                mesh.Tube(new(x, 0.03f, z), new(x * 0.9f, 0.27f, z), 0.022f, 0.022f, 5, Wood);
        }
        mesh.Tube(new(-0.27f, 0.31f, 0.72f), new(0.27f, 0.31f, 0.72f), 0.02f, 0.02f, 6, Wood);
        for (int i = -1; i <= 1; i++)
            mesh.Box(new(i * 0.18f, 0.29f, -0.08f), new(0.13f, 0.035f, 1.15f), Wood * (1 + 0.08f * i));
    }
}
