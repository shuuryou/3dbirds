using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The "Wasserhäuschen", once built to sell water to workers who drank too much beer. It now sells beer. A hatch
/// full of light and bottles under a flat roof, which is the warmest place in town for a bird.
/// </summary>
public sealed class Kiosk
{
    // Meters
    const float HalfWidth = 2.1f;
    const float HalfDepth = 1.3f;
    const float WallHeight = 2.75f;
    const float RoofOverhang = 0.45f;
    const float RoofTop = WallHeight + 0.24f;
    const float HalfHatch = 1.45f;
    const float CounterHeight = 1.05f;
    const float HatchTop = 2.25f;

    static readonly Vector3 Tiles = Hex(0x2F6E63);
    static readonly Vector3 Cream = Hex(0xE8DCC0);
    static readonly Vector3 Wood = Hex(0x7A4E30);
    static readonly Vector3 Light = Hex(0xFFD79A);
    static readonly Vector3 Wire = Hex(0x1C1A20);
    static readonly Vector3[] Bottles =
        [Hex(0x7A3E1C), Hex(0x3E7A3A), Hex(0xC9D8D2), Hex(0xD98A22), Hex(0xB5342A), Hex(0x4F86B8)];
    static readonly Vector3[] Bulbs = [Hex(0xFFC060), Hex(0xFF7A50), Hex(0xFFE09A), Hex(0x8FD08A)];

    readonly Stage _stage;
    readonly MeshBuilder _mesh;

    Kiosk(Stage stage)
    {
        _stage = stage;
        _mesh = stage.Solid;
    }

    /// <param name="yaw">Degrees: 0 turns the hatch to the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch>? perches)
    {
        var kiosk = new Kiosk(stage);
        stage.Solid.At(at, yaw, scale: 1, () => kiosk.Build(perches));
    }

    void Build(List<Perch>? perches)
    {
        BuildWalls();
        FillShelves();
        AddCounter();
        AddRoof();
        HangAwning();
        HangBulbs();
        _stage.Lamps.Add(new Lamp(_mesh.ToWorld(new(0, 1.9f, HalfDepth + 0.7f)), Light, Power: 13, Reach: 11));
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(new(0, 1.4f, 0)), new(2.6f, 1.75f, 2.0f)));
        if (perches != null) AddPerches(perches);
    }

    void BuildWalls()
    {
        AddBand(0, 0.95f, Tiles);
        AddBand(0.95f, WallHeight, Cream);
        // The front is a frame around the hatch.
        AddFront(-HalfWidth, HalfWidth, 0, 0.95f, Tiles);
        AddFront(-HalfWidth, -HalfHatch, 0.95f, WallHeight, Cream);
        AddFront(HalfHatch, HalfWidth, 0.95f, WallHeight, Cream);
        AddFront(-HalfHatch, HalfHatch, HatchTop, WallHeight, Cream);
        for (float x = -HalfWidth + 0.35f; x < HalfWidth; x += 0.35f)
            _mesh.Box(new(x, 0.47f, HalfDepth + 0.01f), new(0.02f, 0.95f, 0.02f), Tiles * 0.7f);
        _mesh.Box(new(0, 0.95f, HalfDepth + 0.02f), new(HalfWidth * 2 + 0.06f, 0.07f, 0.06f), Cream * 0.8f);
    }

    /// <summary>Both short sides and the back.</summary>
    void AddBand(float bottom, float top, Vector3 color)
    {
        foreach (float x in new[] { -HalfWidth, HalfWidth })
        {
            _mesh.Quad(new(x, bottom, -HalfDepth), new(x, bottom, HalfDepth), new(x, top, HalfDepth),
                new(x, top, -HalfDepth), color);
        }
        _mesh.Quad(new(-HalfWidth, bottom, -HalfDepth), new(HalfWidth, bottom, -HalfDepth),
            new(HalfWidth, top, -HalfDepth), new(-HalfWidth, top, -HalfDepth), color);
    }

    void AddFront(float left, float right, float bottom, float top, Vector3 color) =>
        _mesh.Quad(new(left, bottom, HalfDepth), new(right, bottom, HalfDepth), new(right, top, HalfDepth),
            new(left, top, HalfDepth), color);

    /// <summary>A bright box with three rows of bottles, against the light.</summary>
    void FillShelves()
    {
        const float back = 0.55f;
        _mesh.Glow = 0.85f;
        _mesh.Quad(new(-HalfHatch, 0.95f, back), new(HalfHatch, 0.95f, back), new(HalfHatch, HatchTop, back),
            new(-HalfHatch, HatchTop, back), Light);
        foreach (float x in new[] { -HalfHatch, HalfHatch })
        {
            _mesh.Quad(new(x, 0.95f, back), new(x, 0.95f, HalfDepth), new(x, HatchTop, HalfDepth),
                new(x, HatchTop, back), Light * 0.85f);
        }
        _mesh.Glow = 0.12f;
        for (int shelf = 0; shelf < 2; shelf++)
        {
            float height = 1.22f + shelf * 0.50f;
            _mesh.Box(new(0, height, back + 0.12f), new(HalfHatch * 2, 0.03f, 0.22f), Wood);
            for (float x = -HalfHatch + 0.14f; x < HalfHatch - 0.05f; x += 0.17f)
            {
                if (_stage.Rng.NextSingle() < 0.12f) continue;          // sold out
                var glass = Bottles[_stage.Rng.Next(Bottles.Length)];
                var foot = new Vector3(x, height + 0.015f, back + 0.12f);
                _mesh.Tube(foot, foot + new Vector3(0, 0.22f, 0), 0.052f, 0.052f, 6, glass);
                _mesh.Tube(foot + new Vector3(0, 0.22f, 0), foot + new Vector3(0, 0.36f, 0), 0.05f, 0.02f, 6, glass);
            }
        }
        _mesh.Glow = 0;
    }

    void AddCounter()
    {
        _mesh.Box(new(0, CounterHeight, HalfDepth + 0.18f), new(HalfHatch * 2 + 0.3f, 0.07f, 0.55f), Wood);
        // A jar of sweets, and a stack of newspapers with yesterday's news.
        _mesh.Glow = 0.25f;
        _mesh.Tube(new(-1.1f, 1.09f, HalfDepth + 0.2f), new(-1.1f, 1.33f, HalfDepth + 0.2f), 0.11f, 0.11f, 8,
            Hex(0xD9566A));
        _mesh.Glow = 0;
        _mesh.Tube(new(-1.1f, 1.33f, HalfDepth + 0.2f), new(-1.1f, 1.38f, HalfDepth + 0.2f), 0.09f, 0.09f, 8,
            Hex(0xC9B070));
        _mesh.Box(new(0.95f, 1.15f, HalfDepth + 0.2f), new(0.42f, 0.13f, 0.32f), Hex(0xDAD6CA));
    }

    void AddRoof()
    {
        var size = new Vector3((HalfWidth + RoofOverhang) * 2, 0.24f, (HalfDepth + RoofOverhang) * 2);
        _mesh.Box(new(0, WallHeight + 0.12f, 0), size, Hex(0xB9B4A6));
        _mesh.Box(new(0, WallHeight + 0.12f, 0), size + new Vector3(0.05f, -0.12f, 0.05f), Tiles);
    }

    /// <summary>Striped, with a scalloped edge, and only just clear of a customer's hat.</summary>
    void HangAwning()
    {
        const int stripes = 12;
        float step = (HalfHatch * 2 + 0.3f) / stripes;
        float left = -HalfHatch - 0.15f;
        for (int i = 0; i < stripes; i++)
        {
            var color = i % 2 == 0 ? Hex(0xB63A30) : Hex(0xF1E8D4);
            float x = left + i * step;
            float z = HalfDepth + 0.02f;
            Vector3 high = new(x, HatchTop + 0.36f, z);
            Vector3 low = new(x, HatchTop, z + 0.95f);
            var across = new Vector3(step, 0, 0);
            var hang = new Vector3(0, -0.17f, 0);
            _mesh.Glow = 0.30f;             // the light of the shop behind it shines through the cloth
            _mesh.Quad(high, high + across, low + across, low, color);
            _mesh.Quad(low, low + across, low + across * 0.8f + hang, low + across * 0.2f + hang, color);
        }
        _mesh.Glow = 0;
    }

    /// <summary>A string of colored bulbs, pinned to the edge of the roof in four places. It hangs in three bows.
    /// </summary>
    void HangBulbs()
    {
        const int bulbs = 19;
        const float bulbBelowWire = 0.07f;
        float half = HalfWidth + RoofOverhang;
        Vector3 OnWire(float along)
        {
            float sag = MathF.Abs(MathF.Sin(along * 3 * MathF.PI)) * 0.13f;
            return new((along * 2 - 1) * half, WallHeight + 0.03f - sag, HalfDepth + RoofOverhang + 0.03f);
        }

        for (int i = 0; i < bulbs; i++)
        {
            var hook = OnWire(i / (bulbs - 1f));
            if (i > 0)
                _mesh.Tube(OnWire((i - 1) / (bulbs - 1f)), hook, 0.012f, 0.012f, 3, Wire, caps: false);
            _mesh.Tube(hook, hook - new Vector3(0, 0.03f, 0), 0.022f, 0.026f, 5, Wire);
            var spot = hook - new Vector3(0, bulbBelowWire, 0);
            _mesh.Glow = 1.8f;
            _mesh.Ball(spot, new Vector3(0.05f, 0.065f, 0.05f), detail: 1, Bulbs[i % Bulbs.Length]);
            _mesh.Glow = 0;
        }
    }

    void AddPerches(List<Perch> perches)
    {
        for (float x = -HalfWidth - 0.2f; x <= HalfWidth + 0.3f; x += 0.68f)
        {
            // Mostly along the front edge, some further back.
            perches.Add(new Perch(_mesh.ToWorld(new(x, RoofTop, HalfDepth + 0.22f)), Vector3.UnitY));
            float back = _stage.Between(-1.1f, 0.6f);
            perches.Add(new Perch(_mesh.ToWorld(new(x + 0.3f, RoofTop, back)), Vector3.UnitY));
        }
    }
}
