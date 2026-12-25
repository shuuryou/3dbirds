using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>The court of raked gravel in front, with its rocks and the stones along its edge.</summary>
static class GravelCourt
{
    public static readonly Vector3 Gravel = Hex(0xBDB7A9);

    /// <summary>What the gravel is raked around: (x, z, radius).</summary>
    static readonly Vector3[] Rocks = [new(-3.6f, 9.7f, 0.95f), new(-5.4f, 13.3f, 0.6f)];

    /// <summary>How surely a place is in the court, 0..1. Its edge toward the moss is a long wave.</summary>
    public static float Share(float x, float z)
    {
        float left = -8.5f + 1.6f * MathF.Sin(z * 0.45f);
        float front = 15.9f + 0.7f * MathF.Sin(x * 0.33f + 1);
        float back = 7.4f + 0.5f * MathF.Sin(x * 0.4f);
        return SmoothStep(left, left + 0.3f, x) * SmoothStep(front, front - 0.3f, z) * SmoothStep(back, back + 0.3f, z);
    }

    public static void Add(Stage stage)
    {
        RakedGravel.Add(stage, new(-10, 7.2f), new(24, 16.6f), IsRaked, Rocks, Gravel * 1.02f);
        foreach (var rock in Rocks)
        {
            Pond.AddBoulder(stage, stage.OnGround(rock.X, rock.Y), new(rock.Z, rock.Z * 0.85f, rock.Z * 0.75f));
            stage.Obstacles.Add(new Obstacle(stage.OnGround(rock.X, rock.Y), new(rock.Z)));
        }
        EdgeWithStones(stage);
        Pond.AddBoulder(stage, stage.OnGround(Rocks[0].X + 0.95f, Rocks[0].Y + 0.25f), new(0.5f, 0.35f, 0.4f));
    }

    /// <summary>
    /// A ridge is wide: it needs gravel on both sides. On the edge half of it would vanish into the moss, which is a
    /// little higher.
    /// </summary>
    static bool IsRaked(float x, float z)
    {
        const float margin = 0.2f;          // meters
        return Share(x, z - margin) > 0.95f && Share(x, z + margin) > 0.95f;
    }

    /// <summary>Stones along the edge keep the moss out of the gravel, and the gravel out of the moss.</summary>
    static void EdgeWithStones(Stage stage)
    {
        for (float x = -9.5f; x < 17; x += stage.Between(0.5f, 0.85f))
        {
            foreach (var (outside, inside) in new[] { (17.2f, 14f), (6.6f, 9f) })
            {
                if (Share(x, inside) < 0.5f) continue;
                float z = FindEdge(t => Share(x, t), inside, outside);
                AddEdgeStone(stage, x, z);
            }
        }
        for (float z = 7.6f; z < 15.8f; z += stage.Between(0.35f, 0.6f))
            AddEdgeStone(stage, FindEdge(t => Share(t, z), inside: -5, outside: -11), z);
    }

    /// <summary>Halves the distance again and again, always keeping the half in which the gravel ends.</summary>
    static float FindEdge(Func<float, float> inCourt, float inside, float outside)
    {
        for (int i = 0; i < 12; i++)
        {
            float middle = (inside + outside) / 2;
            if (inCourt(middle) > 0.5f) inside = middle;
            else outside = middle;
        }
        return inside;
    }

    static void AddEdgeStone(Stage stage, float x, float z)
    {
        float size = stage.Between(0.20f, 0.36f);
        var color = Mix(Hex(0x77766E), Hex(0x908C80), stage.Rng.NextSingle());
        stage.Solid.Blob(stage.OnGround(x, z), new(size * 1.2f, size * 0.55f, size), detail: 1, lumpiness: 0.14f,
            stage.Rng.Next(), _ => color.Jitter(stage.Rng, 0.08f));
    }
}
