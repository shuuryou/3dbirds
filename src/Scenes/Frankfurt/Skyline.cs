using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Frankfurt;

/// <summary>
/// The towers behind the river, from memory and with a soft pencil: no two cities have the same row of hats. Heights
/// are about a fifth of the real ones, because the real ones would not fit in the sky.
/// </summary>
sealed class Skyline
{
    const float Street = 0.8f;              // height of the ground over there, in meters

    static readonly Vector3 Steel = Hex(0x6C7480);
    static readonly Vector3 WarningRed = Hex(0xFF3A28);
    static readonly Vector3 Gold = Hex(0xFFC24A);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly List<Vector3> _tips = [];

    Skyline(Stage stage)
    {
        _stage = stage;
        _mesh = stage.Solid;
    }

    public static void Add(Stage stage)
    {
        var skyline = new Skyline(stage);
        skyline.BuildOrdinaryBlocks();
        skyline.BuildPencil(new(-146, Street, -256));
        skyline.BuildCrownedTower(new(-112, Street, -236));
        skyline.BuildTwins(new(-82, Street, -218));
        skyline.BuildShiftedTower(new(-57, Street, -208));
        skyline.BuildSteppedTower(new(-33, Street, -205));
        skyline.BuildDrumTower(new(-10, Street, -200));
        skyline.BuildTelevisionTower(new(37, Street, -320));
        skyline.BuildTwistedPair(new(108, Street, -215));
        skyline.LightWarningLamps();
    }

    void AddBlock(Vector3 at, Vector2[] plan, float height, OfficeStyle style) =>
        OfficeBlock.Add(_stage, at, plan, height, style);

    void AddMast(Vector3 foot, float height, float radius)
    {
        var tip = foot + new Vector3(0, height, 0);
        _mesh.Tube(foot, tip, radius, radius * 0.3f, 5, Hex(0xB8BCC4));
        _tips.Add(tip);
    }

    /// <summary>Everything without a name, low and in rows, for the famous ones to look down on.</summary>
    void BuildOrdinaryBlocks()
    {
        Vector3[] walls = [Hex(0x2C3A55), Hex(0x33405A), Hex(0x3A3F52), Hex(0x263450)];
        for (int i = 0; i < 46; i++)
        {
            float x = -185 + i * 8.6f + _stage.Between(-3, 3);
            float z = _stage.Between(-190, -165);
            bool isDowntown = x < 5;
            float height = isDowntown ? _stage.Between(11, 25) : _stage.Between(8, 15);
            var style = new OfficeStyle
            {
                Glass = walls[i % walls.Length].Jitter(_stage.Rng, 0.12f),
                Busy = _stage.Between(0.15f, 0.45f),
                Floor = 1.9f,
                Column = _stage.Between(1.3f, 2.2f),
            };
            var plan = OfficeBlock.Rectangle(_stage.Between(9, 14), 10, yaw: _stage.Between(-20, 20));
            AddBlock(new(x, Street, z), plan, height, style);
        }
    }

    /// <summary>A square shaft, a round one just narrow enough to stand inside it, and a glass hat that shines.
    /// </summary>
    void BuildPencil(Vector3 at)
    {
        var granite = new OfficeStyle { Glass = Hex(0x5A3B40), Busy = 0.42f };
        AddBlock(at, OfficeBlock.Rectangle(13, 13, yaw: 20), 36, granite);
        AddBlock(at, OfficeBlock.Round(6.3f), 45, granite with { Glass = Hex(0x33425E), Busy = 0.55f });
        _mesh.Glow = 0.9f;
        _mesh.Tube(at + new Vector3(0, 45, 0), at + new Vector3(0, 57, 0), 5.6f, 0, 4, Hex(0xFFE0A0));
        _mesh.Glow = 0;
    }

    /// <summary>Half round, half square, with a crown of steel ribs that leans out toward the old town.</summary>
    void BuildCrownedTower(Vector3 at)
    {
        AddBlock(at, OfficeBlock.Round(7.5f), 45, new OfficeStyle { Glass = Hex(0x46506A), Busy = 0.45f });
        AddBlock(at + new Vector3(-7, 0, -3), OfficeBlock.Rectangle(9, 10), 36, new OfficeStyle { Busy = 0.3f });
        _mesh.Glow = 0.8f;
        for (int rib = 0; rib < 13; rib++)
        {
            float angle = MathF.PI * (rib / 12f) - 0.6f;
            _mesh.Tube(at + OnCircle(angle, 6.8f, 45), at + OnCircle(angle, 9.6f, 49.5f), 0.22f, 0.16f, 4, Gold);
        }
        _mesh.Glow = 0;
    }

    /// <summary>Two mirrors that have been looking at each other since the eighties.</summary>
    void BuildTwins(Vector3 at)
    {
        var mirror = new OfficeStyle
        {
            Glass = Hex(0x3C5678),
            Busy = 0.30f,
            Lights = [Hex(0xCFE4FF), Hex(0xFFE9C0)],
        };
        Vector2[] cutCorners =
            [new(-5, -3), new(-3, -5), new(3, -5), new(5, -3), new(5, 3), new(3, 5), new(-3, 5), new(-5, 3)];
        AddBlock(at + new Vector3(-6, 0, 3), cutCorners, 41, mirror);
        AddBlock(at + new Vector3(6.5f, 0, -3), cutCorners, 41, mirror);
    }

    /// <summary>Halfway up somebody pushed four floors aside, and it was considered an improvement.</summary>
    void BuildShiftedTower(Vector3 at)
    {
        var style = new OfficeStyle { Glass = Hex(0x55607A), Busy = 0.55f, Column = 1.1f };
        AddBlock(at, OfficeBlock.Rectangle(11, 11, yaw: -8), 17, style);
        for (int slab = 0; slab < 5; slab++)
        {
            float push = 2.2f * MathF.Sin((slab + 0.5f) / 5 * MathF.PI);
            AddBlock(at + new Vector3(push, 17 + slab * 2, push * 0.7f), OfficeBlock.Rectangle(11, 11, yaw: -8), 2,
                style with { Busy = 0.8f });
        }
        AddBlock(at + new Vector3(0, 27, 0), OfficeBlock.Rectangle(11, 11, yaw: -8), 18, style);
    }

    /// <summary>
    /// The tall one: three corners of different heights around a core, lit golden at the top, and a mast that makes
    /// it the tallest by a trick.
    /// </summary>
    void BuildSteppedTower(Vector3 at)
    {
        var style = new OfficeStyle { Glass = Hex(0x4B5872), Busy = 0.50f, Column = 1.05f };
        AddBlock(at, OfficeBlock.Rectangle(9, 9), 48, style);
        (Vector2 Offset, float Height)[] corners = [(new(-5.6f, 1.5f), 45), (new(5.4f, 2.5f), 40), (new(0.5f, -5), 52)];
        foreach (var (offset, height) in corners)
        {
            var foot = at + new Vector3(offset.X, 0, offset.Y);
            AddBlock(foot, OfficeBlock.Round(3.4f, sides: 10), height, style with { Glass = Hex(0x69748A) });
            _mesh.Glow = 1.0f;
            _mesh.Tube(foot + new Vector3(0, height, 0), foot + new Vector3(0, height + 2.6f, 0), 3.0f, 2.8f, 10, Gold);
            _mesh.Glow = 0;
        }
        AddMast(at + new Vector3(0.5f, 54, -5), 10, 0.55f);
    }

    /// <summary>A glass drum with a square back, a viewing platform, and a red and white mast.</summary>
    void BuildDrumTower(Vector3 at)
    {
        var glass = new OfficeStyle
        {
            Glass = Hex(0x2F5276),
            Busy = 0.58f,
            Lights = [Hex(0xD8ECFF), Hex(0xBFDFFF), Hex(0xFFE7B8)],
        };
        AddBlock(at, OfficeBlock.Round(6), 42, glass);
        AddBlock(at + new Vector3(7.5f, 0, -3), OfficeBlock.Rectangle(9, 9), 35, glass with { Busy = 0.35f });
        for (int band = 0; band < 6; band++)
        {
            var color = band % 2 == 0 ? Hex(0xB23A30) : Hex(0xD8D6D0);
            var foot = at + new Vector3(0, 42 + band * 1.7f, 0);
            _mesh.Tube(foot, foot + new Vector3(0, 1.7f, 0), 0.6f - band * 0.07f, 0.53f - band * 0.07f, 6, color);
        }
        _tips.Add(at + new Vector3(0, 52.4f, 0));
    }

    /// <summary>Far out of town: a needle with a pink pod, which is what every horizon needs.</summary>
    void BuildTelevisionTower(Vector3 at)
    {
        _mesh.Tube(at, at + new Vector3(0, 48, 0), 1.7f, 0.9f, 10, Steel);
        _mesh.Glow = 0.9f;
        _mesh.Tube(at + new Vector3(0, 46, 0), at + new Vector3(0, 49, 0), 2.0f, 4.6f, 14, Hex(0xE0408A));
        _mesh.Tube(at + new Vector3(0, 49, 0), at + new Vector3(0, 51, 0), 4.6f, 3.2f, 14, Hex(0xF07AB0));
        _mesh.Glow = 0;
        AddMast(at + new Vector3(0, 51, 0), 13, 0.6f);
    }

    /// <summary>Two slabs that turn as they rise. Up river, where the market hall used to be.</summary>
    void BuildTwistedPair(Vector3 at)
    {
        const int pieces = 9;
        var style = new OfficeStyle { Glass = Hex(0x3E5A72), Busy = 0.4f, Lights = [Hex(0xE4F0E8), Hex(0xFFE6B4)] };
        for (int piece = 0; piece < pieces; piece++)
        {
            float turn = piece * 4;
            var up = new Vector3(0, piece * 4, 0);
            AddBlock(at + up + new Vector3(-6, 0, 0), OfficeBlock.Rectangle(8, 11, yaw: 12 + turn), 4, style);
            if (piece < pieces - 1)
                AddBlock(at + up + new Vector3(5, 0, 3), OfficeBlock.Rectangle(8, 11, yaw: -14 - turn), 4, style);
        }
    }

    /// <summary>
    /// Red lamps for the airplanes, slowly on and off. A prop can only be moved, turned and scaled, so "off" is a
    /// lamp of no size at all.
    /// </summary>
    void LightWarningLamps()
    {
        for (int i = 0; i < _tips.Count; i++)
        {
            var lamp = new MeshBuilder { Glow = 4 };
            lamp.Ball(Vector3.Zero, new Vector3(0.75f), detail: 1, WarningRed);
            var place = Matrix4x4.CreateTranslation(_tips[i]);
            float delay = i * 0.7f;
            _stage.Props.Add(new Prop(lamp, time =>
            {
                float pulse = SmoothStep(-0.2f, 0.4f, MathF.Sin((time + delay) * 2.4f));
                return Matrix4x4.CreateScale(0.02f + pulse) * place;
            }));
        }
    }
}
