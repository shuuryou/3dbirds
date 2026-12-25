using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A Venetian town house: warm plaster that has seen a few floods, pointed windows in white stone, green shutters, and
/// a chimney like an upside-down bell. It is built with its front at Z = 0 facing us, and then turned into place.
/// </summary>
public sealed class Palazzo
{
    const float GroundFloor = 3.5f;         // meters
    const float Floor = 3.0f;
    const float WindowGap = 1.95f;

    public static readonly Vector3 WhiteStone = Hex(0xEFE9DC);
    static readonly Vector3 Brick = Hex(0xA85F48);
    static readonly Vector3 Glass = Hex(0x33464E);
    static readonly Vector3 Geranium = Hex(0xD8324A);
    static readonly Vector3 Leaves = Hex(0x4E7A3A);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly PalazzoStyle _style;
    readonly List<Perch>? _perches;
    readonly float _half;
    readonly float _top;                    // height of the walls

    Palazzo(Stage stage, PalazzoStyle style, List<Perch>? perches)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _style = style;
        _perches = perches;
        _half = style.Width / 2;
        _top = GroundFloor + style.Floors * Floor + 0.4f;
    }

    /// <param name="at">Middle of the front, at street level.</param>
    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    /// <param name="perches">Receives places on the balcony and along the edge of the roof.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, PalazzoStyle style, List<Perch>? perches = null)
    {
        var house = new Palazzo(stage, style, perches);
        stage.Solid.At(at, yaw, scale: 1, house.Build);
    }

    void Build()
    {
        PlasterWall(new(-_half, 0, 0), new(_half, 0, 0));
        PlasterWall(new(-_half, 0, -_style.Depth), new(-_half, 0, 0));
        PlasterWall(new(_half, 0, 0), new(_half, 0, -_style.Depth));
        AddGroundFloor();
        for (int floor = 0; floor < _style.Floors; floor++)
            AddFloor(floor);
        foreach (int side in new[] { -1, 1 })
            AddSideWindows(side);
        new PalazzoRoof(_stage, _style, _top, _perches).Build();
        if (_style.Awning is { } awning) AddAwning(awning);

        var middle = _mesh.ToWorld(new(0, _top * 0.45f, -_style.Depth / 2));
        _stage.Obstacles.Add(new Obstacle(middle, new(_half * 1.15f, _top * 0.72f, _style.Depth * 0.60f)));
    }

    // ---- Walls --------------------------------------------------------------------------------------------

    /// <summary>
    /// A grid of cells whose corners share their colors, so that stains run softly into each other: pale from the sun,
    /// dark and green where the water comes, and here and there the bricks look through.
    /// </summary>
    void PlasterWall(Vector3 from, Vector3 to)
    {
        float cell = _style.IsDetailed ? 0.55f : 1.6f;
        float length = Vector3.Distance(from, to);
        int columns = (int)MathF.Ceiling(length / cell);
        int rows = (int)MathF.Ceiling(_top / cell);
        float seed = _stage.Between(0, 100);

        Vector3 ColorAt(float along, float up)
        {
            float stain = Noise(along * 0.55f + seed, up * 0.35f) * 0.6f + Noise(along * 1.9f + seed, up * 1.1f) * 0.4f;
            var color = _style.Plaster * (0.84f + 0.28f * stain);
            float bare = SmoothStep(0.60f, 0.70f, Noise(along * 0.7f + seed + 40, up * 0.8f) + 0.16f * (1 - up / _top));
            color = Mix(color, Brick, bare * 0.8f);
            float damp = SmoothStep(1.5f, 0.1f, up + 0.9f * Noise(along * 1.1f + seed, 3));
            return Mix(color, Hex(0x8E8468), damp * 0.6f);
        }

        void AddCorner(int column, int row)
        {
            var place = Vector3.Lerp(from, to, column / (float)columns) + new Vector3(0, _top * row / rows, 0);
            var color = ColorAt(length * column / columns, _top * row / rows);
            _mesh.Raw(_mesh.ToWorld(place), Vector3.Zero, color, default);
        }

        for (int column = 0; column < columns; column++)
        {
            for (int row = 0; row < rows; row++)
            {
                AddCorner(column, row);
                AddCorner(column + 1, row);
                AddCorner(column + 1, row + 1);
                AddCorner(column, row);
                AddCorner(column + 1, row + 1);
                AddCorner(column, row + 1);
            }
        }
    }

    void AddGroundFloor()
    {
        // A plinth of white stone, which does not mind the water.
        _mesh.Box(new(0, 0.30f, 0.02f), new(_style.Width, 0.60f, 0.08f), WhiteStone * 0.90f);
        _mesh.Box(new(0, GroundFloor - 0.05f, 0.05f), new(_style.Width + 0.1f, 0.16f, 0.14f), WhiteStone);
        int bays = Math.Max(2, (int)(_style.Width / 2.7f));
        for (int bay = 0; bay < bays; bay++)
        {
            float x = -_half + (bay + 0.5f) * _style.Width / bays;
            bool isDoor = bay == bays / 2;
            if (isDoor) AddPointedWindow(x, bottom: 0.05f, halfWidth: 0.62f, spring: 1.75f, Hex(0x5A3A2A));
            else AddPointedWindow(x, bottom: 0.95f, halfWidth: 0.55f, spring: 1.85f, Glass);
        }
    }

    void AddFloor(int floor)
    {
        float bottom = GroundFloor + floor * Floor;
        bool isGrand = floor == 0 && _style.GrandWindows > 0;
        if (isGrand) AddGrandWindows(bottom);

        const float grandGap = 1.12f;
        float taken = isGrand ? _style.GrandWindows * grandGap / 2 + 0.7f : 0;
        int windows = Math.Max(2, (int)(_style.Width / WindowGap));
        for (int i = 0; i < windows; i++)
        {
            float x = -_half + (i + 0.5f) * _style.Width / windows;
            if (MathF.Abs(x) < taken) continue;
            AddShutteredWindow(x, bottom + 0.75f);
        }
        if (floor == _style.Floors - 1) return;
        _mesh.Box(new(0, bottom + Floor, 0.03f), new(_style.Width, 0.10f, 0.08f), WhiteStone * 0.96f);
    }

    // ---- Windows ------------------------------------------------------------------------------------------

    /// <summary>
    /// The opening comes from <see cref="GothicOpening"/>. Around it lies a frame of white stone: the same line once
    /// more, a hand further out, and drawn up to a little point, as only the Venetians did.
    /// </summary>
    void AddPointedWindow(float x, float bottom, float halfWidth, float spring, Vector3 glass)
    {
        const float frame = 0.13f;
        const float proud = 0.09f;          // how far the frame stands out from the wall
        var opening = new GothicOpening(x, bottom, halfWidth, spring);
        Vector2[] inner = [.. opening.Outline(steps: _style.IsDetailed ? 5 : 2)];
        var middle = new Vector2(x, float.Lerp(bottom, spring, 0.6f));

        Vector2 Outside(Vector2 point)
        {
            bool isTip = MathF.Abs(point.X - x) < 0.01f && point.Y > spring;
            if (isTip) return point + new Vector2(0, frame + 0.20f);
            return point + new Vector2(MathF.Sign(point.X - x) * frame, point.Y > spring ? frame * 0.8f : 0);
        }

        for (int i = 0; i < inner.Length; i++)
        {
            var a = inner[i];
            var b = inner[(i + 1) % inner.Length];
            _mesh.Tri(new(middle, 0.02f), new(a, 0.02f), new(b, 0.02f), glass);
            if (i == inner.Length - 1) break;           // along the bottom there is a sill instead
            var outerA = Outside(a);
            var outerB = Outside(b);
            _mesh.Quad(new(a, proud), new(b, proud), new(outerB, proud), new(outerA, proud), WhiteStone);
            if (!_style.IsDetailed) continue;
            _mesh.Quad(new(outerA, proud), new(outerB, proud), new(outerB, 0), new(outerA, 0), WhiteStone * 0.9f);
            _mesh.Quad(new(a, proud), new(b, proud), new(b, 0), new(a, 0), WhiteStone * 0.72f);
        }
        _mesh.Box(new(x, bottom - 0.04f, 0.10f), new(halfWidth * 2 + 0.44f, 0.11f, 0.22f), WhiteStone);
        if (!_style.IsDetailed || glass != Glass) return;
        _mesh.Box(new(x, (bottom + opening.Top) / 2, 0.035f), new(0.045f, opening.Top - bottom, 0.03f), Hex(0xD9D2C2));
        _mesh.Box(new(x, spring, 0.035f), new(halfWidth * 2, 0.045f, 0.03f), Hex(0xD9D2C2));
    }

    void AddShutteredWindow(float x, float bottom)
    {
        const float halfWidth = 0.40f;
        const float height = 1.12f;
        AddPointedWindow(x, bottom, halfWidth, bottom + height, Glass);
        bool isClosed = _stage.Rng.NextSingle() < 0.18f;    // somebody has been out late
        foreach (int side in new[] { -1, 1 })
        {
            float middle = isClosed ? x + side * halfWidth / 2 : x + side * (halfWidth * 1.5f + 0.14f);
            AddShutter(middle, bottom + height / 2, halfWidth * 0.98f, height);
        }
        if (_style.IsDetailed && _stage.Rng.NextSingle() < 0.30f)
            FlowerBox.Add(_stage, new(x, bottom + 0.02f, 0.24f), halfWidth * 2.1f, Geranium, Leaves);
    }

    void AddShutter(float x, float y, float width, float height)
    {
        const float z = 0.13f;
        _mesh.Box(new(x, y, z), new(width, height, 0.05f), _style.Shutters);
        if (!_style.IsDetailed) return;
        const int slats = 7;
        for (int i = 0; i < slats; i++)
        {
            float slat = y - height / 2 + (i + 0.75f) * height / (slats + 0.5f);
            _mesh.Quad(new(x - width * 0.38f, slat, z + 0.03f), new(x + width * 0.38f, slat, z + 0.03f),
                new(x + width * 0.38f, slat + 0.045f, z + 0.03f), new(x - width * 0.38f, slat + 0.045f, z + 0.03f),
                _style.Shutters * 0.62f);
        }
    }

    /// <summary>The room with the painted ceiling is behind these.</summary>
    void AddGrandWindows(float bottom)
    {
        const float gap = 1.12f;
        int count = _style.GrandWindows;
        float half = count * gap / 2 + 0.22f;
        _mesh.Box(new(0, bottom + 1.50f, -0.01f), new(half * 2, 2.65f, 0.05f), WhiteStone * 0.93f);
        for (int i = 0; i < count; i++)
            AddPointedWindow((i - (count - 1) / 2f) * gap, bottom + 0.25f, halfWidth: 0.40f, bottom + 1.75f, Glass);
        AddBalcony(bottom + 0.12f, half);
    }

    void AddBalcony(float floor, float half)
    {
        const float reach = 0.85f;
        const float railing = 0.82f;
        _mesh.Box(new(0, floor, reach / 2), new(half * 2, 0.13f, reach), WhiteStone);
        foreach (float x in new[] { -half * 0.8f, 0, half * 0.8f })
            _mesh.Box(new(x, floor - 0.20f, reach * 0.35f), new(0.20f, 0.30f, reach * 0.7f), WhiteStone * 0.9f);
        _mesh.Box(new(0, floor + railing, reach - 0.08f), new(half * 2 + 0.06f, 0.10f, 0.20f), WhiteStone);
        foreach (int side in new[] { -1, 1 })
            _mesh.Box(new(side * half, floor + railing, reach / 2), new(0.18f, 0.10f, reach), WhiteStone);
        for (float x = -half + 0.08f; x < half; x += 0.21f)
            AddBaluster(new(x, floor, reach - 0.08f), railing);
        if (_style.IsDetailed)
            FlowerBox.Add(_stage, new(half * 0.45f, floor + railing * 0.72f, reach + 0.06f), half * 0.8f, Geranium,
                Leaves);
        if (_perches == null) return;
        for (float x = -half + 0.2f; x < half; x += 1.1f)
            AddPerch(new(x, floor + railing + 0.05f, reach - 0.08f));
    }

    /// <summary>A small column with a belly.</summary>
    void AddBaluster(Vector3 foot, float height)
    {
        var belly = foot + new Vector3(0, height * 0.4f, 0);
        _mesh.Tube(foot, belly, 0.035f, 0.062f, 5, WhiteStone, caps: false);
        _mesh.Tube(belly, foot + new Vector3(0, height, 0), 0.062f, 0.03f, 5, WhiteStone, caps: false);
    }

    void AddSideWindows(int side)
    {
        // Built as part of a front, and turned a quarter around the corner.
        var corner = Matrix4x4.CreateRotationY(side * MathF.PI / 2)
            * Matrix4x4.CreateTranslation(side * _half, 0, -_style.Depth / 2);
        _mesh.At(corner, () =>
        {
            for (int floor = 0; floor < _style.Floors; floor++)
            {
                foreach (float along in new[] { -0.27f, 0.27f })
                    AddShutteredWindow(along * _style.Depth, GroundFloor + floor * Floor + 0.75f);
            }
        });
    }

    /// <summary>Striped cloth on a slope, with a loose edge in front that never hangs still.</summary>
    void AddAwning(Vector3 color)
    {
        const float stripe = 0.42f;
        const float top = GroundFloor - 0.35f;
        const float drop = 0.75f;
        const float reach = 1.9f;
        var cream = Hex(0xF5EEDC);
        int stripes = (int)(_style.Width * 0.92f / stripe);
        for (int i = 0; i < stripes; i++)
        {
            float x = (i - stripes / 2f) * stripe;
            var paint = i % 2 == 0 ? color : cream;
            var left = new Vector3(x, top, 0.1f);
            var right = left with { X = x + stripe };
            var down = new Vector3(0, -drop, reach);
            _mesh.Quad(left, right, right + down, left + down, paint);
            var hem = new Vector3(0, -0.28f, 0);
            _mesh.Quad(left + down, right + down, right + down + hem, left + down + hem, paint * 0.96f);
        }
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * stripes * stripe / 2;
            _mesh.Tube(new(x, top - drop, reach + 0.1f), new(x, top - drop, 0.05f), 0.025f, 0.025f, 4, Hex(0x3A3A3C));
        }
    }

    void AddPerch(Vector3 local) => _perches?.Add(new Perch(_mesh.ToWorld(local), Vector3.UnitY));
}
