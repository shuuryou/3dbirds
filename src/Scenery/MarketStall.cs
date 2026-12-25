using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A wooden hut on a Christmas market: a counter, a warm light inside, a cloth roof in two colors, and on top of it
/// what has come down since this morning. It is built around its own origin with the counter facing +Z.
/// </summary>
public sealed class MarketStall
{
    // Meters
    const float HalfWidth = 1.75f;
    internal const float HalfDepth = 1.05f;
    const float Eaves = 2.35f;              // height of the edge of the roof
    const float Ridge = 3.45f;
    const float Overhang = 0.42f;

    /// <summary>The top of the counter, and how far its middle is from the middle of the stall.</summary>
    public const float CounterHeight = 1.06f;
    public const float CounterForward = HalfDepth + 0.14f;

    static readonly Vector3 Wood = Hex(0x7A4A2C);
    static readonly Vector3 DarkWood = Hex(0x4A2C1E);
    static readonly Vector3 Cream = Hex(0xF0E4CC);
    static readonly Vector3 LampLight = Hex(0xFFC878);
    static readonly Vector3 Fir = Hex(0x2C5236);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly Goods _goods;
    readonly Vector3 _cloth;

    MarketStall(Stage stage, Goods goods, Vector3 cloth)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _goods = goods;
        _cloth = cloth;
    }

    /// <param name="yaw">Degrees: 0 turns the counter to the viewer, more turns it to the right.</param>
    /// <param name="cloth">Of the roof. Every other stripe is cream.</param>
    /// <param name="power">Of the lamp inside, see <see cref="Lamp"/>; 0 makes do with a painted glow.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Goods goods, Vector3 cloth, List<Perch>? perches,
        float power = 0)
    {
        var stall = new MarketStall(stage, goods, cloth);
        stage.Solid.At(at, yaw, scale: 1, () => stall.Build(perches, power));
    }

    void Build(List<Perch>? perches, float power)
    {
        BuildHut();
        SpreadRoof();
        HangGarland();
        new StallGoods(_stage).LayOut(_goods);
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(new(0, 1.7f, 0)), new(2.2f, 2.0f, 2.0f)));
        if (perches != null) AddPerches(perches);
        if (power <= 0) return;
        // In front of the counter and low, so that it falls on whoever is buying something, and on the snow.
        var lamp = _mesh.ToWorld(new(0, 2.05f, HalfDepth + 0.55f));
        _stage.Lamps.Add(new Lamp(lamp, LampLight, power, Reach: 11, Halo: 0.8f));
    }

    // ---- The hut ------------------------------------------------------------------------------------------

    void BuildHut()
    {
        // Inside, everything is lit.
        _mesh.Glow = 0.75f;
        _mesh.Quad(new(-HalfWidth, 0.9f, -HalfDepth + 0.05f), new(HalfWidth, 0.9f, -HalfDepth + 0.05f),
            new(HalfWidth, 2.6f, -HalfDepth + 0.05f), new(-HalfWidth, 2.6f, -HalfDepth + 0.05f), Hex(0xD08A48));
        _mesh.Glow = 0;
        _mesh.Box(new(0, 1.3f, -HalfDepth), new(HalfWidth * 2, 2.6f, 0.08f), Wood);
        AddBoards();
        foreach (int side in new[] { -1, 1 })
        {
            _mesh.Glow = 0.10f;
            _mesh.Box(new(side * HalfWidth, 1.2f, -0.35f), new(0.08f, 2.4f, HalfDepth * 1.35f), Wood * 0.9f);
            _mesh.Glow = 0;
            _mesh.Box(new(side * HalfWidth, 1.25f, HalfDepth), new(0.13f, 2.5f, 0.13f), DarkWood);
        }
        _mesh.Glow = 0.08f;
        var counter = new Vector3(HalfWidth * 2 + 0.2f, 0.08f, 0.62f);
        _mesh.Box(new(0, CounterHeight - 0.04f, CounterForward), counter, Wood * 1.25f);
        _mesh.Glow = 0;
    }

    /// <summary>The front below the counter: upright boards, no two of the same brown.</summary>
    void AddBoards()
    {
        const int boards = 12;
        float width = HalfWidth * 2 / boards;
        for (int i = 0; i < boards; i++)
        {
            float x = -HalfWidth + (i + 0.5f) * width;
            _mesh.Box(new(x, 0.49f, HalfDepth), new(width - 0.025f, 1.0f, 0.07f), Wood.Jitter(_stage.Rng, 0.16f));
        }
    }

    // ---- The roof -----------------------------------------------------------------------------------------

    /// <summary>A point on the cloth: u to the right, v from the back edge (0) over the ridge to the front (1).
    /// </summary>
    static Vector3 OnRoof(float u, float v)
    {
        float across = v * 2 - 1;
        float half = HalfDepth + Overhang + 0.25f;
        float y = float.Lerp(Ridge, Eaves, MathF.Abs(across)) - 0.07f * MathF.Sin(MathF.Abs(across) * MathF.PI);
        return new Vector3((u * 2 - 1) * (HalfWidth + 0.25f), y, across * half);
    }

    void SpreadRoof()
    {
        const int stripes = 11;
        _mesh.Glow = 0.10f;                 // a little of the light from inside comes through the cloth
        for (int i = 0; i < stripes; i++)
        {
            float left = i / (float)stripes;
            float right = (i + 1f) / stripes;
            var color = i % 2 == 0 ? _cloth : Cream;
            _mesh.AddSurface(1, 8, (u, v) => OnRoof(float.Lerp(left, right, u), v), (_, _, _) => color);
            AddScallop(OnRoof(left, 1), OnRoof(right, 1), color);
        }
        _mesh.Glow = 0;
        // The ends are closed with boards.
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * HalfWidth;
            _mesh.Tri(new(x, Eaves, -HalfDepth), new(x, Eaves, HalfDepth), new(x, Ridge - 0.12f, 0), Wood * 0.8f);
        }
        // Snow slides off the lower part of a warm roof, so the stripes still show.
        var snow = new SnowBlanket((u, v) => OnRoof(0.02f + 0.96f * u, float.Lerp(0.02f, 0.80f, v)), thickness: 0.20f);
        snow.AddTo(_mesh, columns: 14, rows: 14);
    }

    void AddScallop(Vector3 left, Vector3 right, Vector3 color)
    {
        var hang = new Vector3(0, -0.24f, 0.02f);
        _mesh.Glow = 0.22f;
        _mesh.Quad(left, right, Vector3.Lerp(left, right, 0.82f) + hang, Vector3.Lerp(left, right, 0.18f) + hang,
            color);
        _mesh.Glow = 0.10f;
    }

    /// <summary>Twigs of fir along the front, with little lights in them.</summary>
    void HangGarland()
    {
        const int twigs = 34;
        for (int i = 0; i < twigs; i++)
        {
            float along = i / (twigs - 1f);
            float sag = 0.16f * MathF.Abs(MathF.Sin(along * 3 * MathF.PI));
            var spot = new Vector3((along * 2 - 1) * (HalfWidth + 0.06f), 2.16f - sag, HalfDepth + 0.10f);
            var twig = new Vector3(_stage.Between(-0.12f, 0.12f), _stage.Between(-0.16f, 0.04f), 0.12f);
            _mesh.Tube(spot - twig * 0.5f, spot + twig, 0.075f, 0.01f, 4, Fir.Jitter(_stage.Rng, 0.25f), caps: false);
            if (i % 3 != 1) continue;
            _mesh.Glow = 2;
            _mesh.Ball(spot + new Vector3(0, -0.04f, 0.10f), new(0.042f), detail: 1, Hex(0xFFD084));
            _mesh.Glow = 0;
        }
    }

    // ---- For birds ----------------------------------------------------------------------------------------

    void AddPerches(List<Perch> perches)
    {
        for (float x = -HalfWidth; x <= HalfWidth; x += 0.7f)
        {
            // On the edge of the cloth, in front of the snow, where the heat comes up.
            var edge = OnRoof(0.5f + 0.5f * x / (HalfWidth + 0.25f), 0.93f) + new Vector3(0, 0.01f, 0);
            perches.Add(new Perch(_mesh.ToWorld(edge), _mesh.ToWorldDir(new(0, 1, 0.8f))));
        }
    }
}
