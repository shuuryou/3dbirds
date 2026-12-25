using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;
using static Birds3D.Scenery.MarketStall;

namespace Birds3D.Scenery;

/// <summary>What a <see cref="MarketStall"/> sells.</summary>
public enum Goods { Gingerbread, Baubles, HotDrinks, Candles }

/// <summary>What lies on the counter of a stall and hangs above it, in the coordinates of that stall.</summary>
sealed class StallGoods(Stage stage)
{
    static readonly Vector3 DarkWood = Hex(0x4A2C1E);

    readonly MeshBuilder _mesh = stage.Solid;

    public void LayOut(Goods goods)
    {
        switch (goods)
        {
            case Goods.Gingerbread:
                HangHearts();
                PileUp(Hex(0x8A4E22), Hex(0xA8662E));
                break;
            case Goods.Baubles:
                HangBaubles();
                break;
            case Goods.HotDrinks:
                AddPots();
                break;
            case Goods.Candles:
                StandCandles();
                break;
        }
    }

    /// <summary>Gingerbread hearts on ribbons, iced around the edge. What is written on them is nobody's business.
    /// </summary>
    void HangHearts()
    {
        Vector3[] icing = [Hex(0xF6EFE2), Hex(0xE86A8A), Hex(0xF4D35E)];
        for (int i = 0; i < 9; i++)
        {
            float x = -1.45f + i * 0.36f;
            float size = i % 2 == 0 ? 0.17f : 0.13f;
            var middle = new Vector3(x, 1.72f - 0.10f * (i % 2), HalfDepth - 0.10f);
            _mesh.Tube(middle, middle + new Vector3(0, 0.42f, 0), 0.008f, 0.008f, 3, Hex(0xC0303A), caps: false);
            _mesh.Glow = 0.30f;
            AddHeart(_mesh, middle, size, icing[i % icing.Length]);
            AddHeart(_mesh, middle + new Vector3(0, 0.004f, 0.02f), size * 0.80f, Hex(0x8A4A20));
            _mesh.Glow = 0;
        }
    }

    /// <param name="size">Half its width.</param>
    public static void AddHeart(MeshBuilder mesh, Vector3 middle, float size, Vector3 color)
    {
        const int points = 18;
        // The classic heart curve: x = sin^3, and a sum of cosines for the height.
        Vector3 Edge(int i)
        {
            float angle = i * MathF.Tau / points;
            float x = MathF.Pow(MathF.Sin(angle), 3);
            float y = 0.81f * MathF.Cos(angle) - 0.31f * MathF.Cos(2 * angle) - 0.125f * MathF.Cos(3 * angle)
                - 0.06f * MathF.Cos(4 * angle);
            return middle + new Vector3(x, y, 0) * size;
        }
        for (int i = 0; i < points; i++)
            mesh.Tri(middle, Edge(i), Edge(i + 1), color);
    }

    void PileUp(Vector3 dark, Vector3 pale)
    {
        for (int i = 0; i < 22; i++)
        {
            var spot = new Vector3(stage.Between(-1.45f, 1.45f), CounterHeight + 0.05f + 0.05f * (i % 3),
                CounterForward + stage.Between(-0.18f, 0.18f));
            _mesh.Glow = 0.12f;
            var brown = Mix(dark, pale, stage.Rng.NextSingle());
            _mesh.Tube(spot, spot + new Vector3(0, 0.05f, 0), 0.12f, 0.10f, 8, brown);
            _mesh.Glow = 0;
        }
    }

    void HangBaubles()
    {
        Vector3[] glass = [Hex(0xD02A34), Hex(0xE8B030), Hex(0x3A74C8), Hex(0xE8E4F0), Hex(0x3C9A58)];
        for (int i = 0; i < 26; i++)
        {
            float x = -1.5f + 3 * stage.Rng.NextSingle();
            var spot = new Vector3(x, stage.Between(1.42f, 1.92f), HalfDepth - stage.Between(0.05f, 0.45f));
            float radius = stage.Between(0.065f, 0.12f);
            _mesh.Tube(spot, spot with { Y = 2.3f }, 0.006f, 0.006f, 3, DarkWood, caps: false);
            _mesh.Glow = 0.45f;
            _mesh.Ball(spot, new(radius), detail: 1, glass[i % glass.Length]);
            _mesh.Glow = 0;
        }
        for (int i = 0; i < 9; i++)         // and boxes of them on the counter
        {
            var spot = new Vector3(-1.4f + i * 0.35f, CounterHeight + 0.09f, CounterForward);
            _mesh.Glow = 0.30f;
            _mesh.Ball(spot, new(0.095f), detail: 1, glass[(i * 2) % glass.Length]);
            _mesh.Glow = 0;
        }
    }

    /// <summary>Two copper pots, and a row of mugs at one end. The other end is left free for customers.</summary>
    void AddPots()
    {
        var copper = Hex(0xC8743A);
        foreach (float x in new[] { -1.15f, -0.45f })
        {
            var foot = new Vector3(x, CounterHeight, HalfDepth - 0.35f);
            _mesh.Glow = 0.25f;
            _mesh.Tube(foot, foot + new Vector3(0, 0.42f, 0), 0.25f, 0.27f, 14, copper);
            var rim = foot + new Vector3(0, 0.42f, 0);
            _mesh.Tube(rim, rim + new Vector3(0, 0.08f, 0), 0.28f, 0.10f, 14, copper * 1.2f);
            _mesh.Glow = 0;
        }
        for (int i = 0; i < 6; i++)
        {
            var foot = new Vector3(-1.5f + i * 0.19f, CounterHeight, CounterForward + 0.06f * (i % 2));
            _mesh.Glow = 0.15f;
            var glaze = i % 2 == 0 ? Hex(0xB02830) : Hex(0x2C4E86);
            _mesh.Tube(foot, foot + new Vector3(0, 0.17f, 0), 0.062f, 0.070f, 8, glaze);
            _mesh.Glow = 0;
        }
    }

    void StandCandles()
    {
        Vector3[] wax = [Hex(0xD8B060), Hex(0xB8303A), Hex(0xEDE2CC), Hex(0x3C6A48)];
        for (int i = 0; i < 17; i++)
        {
            float height = stage.Between(0.18f, 0.46f);
            var foot = new Vector3(-1.5f + i * 0.187f, CounterHeight, CounterForward + stage.Between(-0.18f, 0.16f));
            var top = foot + new Vector3(0, height, 0);
            _mesh.Glow = 0.25f;
            _mesh.Tube(foot, top, 0.052f, 0.050f, 7, wax[i % wax.Length]);
            _mesh.Glow = 2.6f;
            _mesh.Tube(top, top + new Vector3(0, 0.12f, 0), 0.026f, 0, 5, Hex(0xFFB84A), caps: false);
            _mesh.Glow = 0;
        }
    }
}
