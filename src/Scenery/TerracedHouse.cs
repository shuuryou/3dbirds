using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>What makes one house in a row different from the next. In meters.</summary>
public sealed record TerracedHouseStyle
{
    public float Width { get; init; } = 5.2f;

    /// <summary>The bricks: London clay burns to a yellow that the soot turned brown, or to red.</summary>
    public Vector3 Brick { get; init; } = Hex(0xA08358);
    public Vector3 Mortar { get; init; } = Hex(0x8F8572);

    /// <summary>Of the garden door.</summary>
    public Vector3 Door { get; init; } = Hex(0x3E6B58);

    /// <summary>
    /// The kitchen that sticks out into the garden: how high it is, and whether it stands on the left.
    /// </summary>
    public float KitchenHeight { get; init; } = 2.7f;
    public bool IsKitchenLeft { get; init; } = true;

    public int Pots { get; init; } = 6;
    public int SmokingPot { get; init; } = -1;
    public bool HasSkylight { get; init; }

    /// <summary>True for the last house of a row, which needs a chimney of its own on the right.</summary>
    public bool IsLast { get; init; }
}

/// <summary>
/// A terraced house from behind, the side that nobody took any trouble with: sash windows, a drainpipe, and a kitchen
/// that was added later. It shares its side walls and its chimneys with the neighbors, so place them exactly one
/// <see cref="TerracedHouseStyle.Width"/> apart.
/// </summary>
/// <param name="perches">Receives the chimney pots.</param>
public sealed class TerracedHouse(Stage stage, TerracedHouseStyle style, List<Perch>? perches)
{
    public const float Eaves = 5.9f;        // height of the walls, in meters
    public const float Ridge = 8.3f;
    const float Depth = 8;
    const float KitchenWidth = 2.3f;
    const float KitchenLength = 2.8f;
    const float PartyWall = 0.30f;          // how thick the wall between two houses is

    static readonly Vector3 Slate = Hex(0x6C7480);
    static readonly Vector3 RedBrick = Hex(0xA9553A);
    static readonly Vector3 Paint = Hex(0xEDEBE2);
    static readonly Vector3 Iron = Hex(0x2E3236);
    static readonly Vector3 Stone = Hex(0xBDB4A2);

    readonly MeshBuilder _mesh = stage.Solid;
    readonly float _half = style.Width / 2;
    readonly int _kitchenSide = style.IsKitchenLeft ? -1 : 1;

    /// <param name="foot">The middle of the back wall, on the ground.</param>
    /// <param name="yaw">In degrees: 0 turns the back of the house toward us.</param>
    public static void Add(Stage stage, Vector3 foot, float yaw, TerracedHouseStyle style, List<Perch>? perches)
    {
        var house = new TerracedHouse(stage, style, perches);
        stage.Solid.At(foot, yaw, scale: 1, house.Build);
        var turn = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180);
        var middle = foot + Vector3.Transform(new Vector3(0, Eaves * 0.55f, -Depth / 2), turn);
        stage.Obstacles.Add(new Obstacle(middle, new(style.Width * 0.62f, Eaves * 0.75f, style.Width * 0.62f)));
    }

    void Build()
    {
        // One story further down than the ground: a slope then never shows daylight under the house.
        _mesh.Box(new(0, -1, -Depth / 2), new(style.Width, 2, Depth), style.Mortar);
        Brickwork.AddBlock(stage, new(0, 0, -Depth / 2), new(style.Width, Eaves, Depth), style.Brick, sides: false,
            style.Mortar);
        AddRoof();
        AddWindows();
        AddKitchen();
        AddPipes();
        AddPartyWall(-_half);
        if (style.IsLast) AddPartyWall(_half);
    }

    // ---- The roof -----------------------------------------------------------------------------------------

    /// <summary>On the slope toward us: 0 at the gutter, 1 at the ridge.</summary>
    static Vector3 OnSlope(float x, float up, float lift = 0) =>
        new(x, float.Lerp(Eaves - 0.10f, Ridge, up) + lift, float.Lerp(0.30f, -Depth / 2, up));

    void AddRoof()
    {
        const int rows = 13;
        const int slates = 9;
        // Under the slates is a dark floor, or one could look between them right through the house.
        _mesh.Quad(OnSlope(-_half, 0, -0.03f), OnSlope(_half, 0, -0.03f), OnSlope(_half, 1, -0.03f),
            OnSlope(-_half, 1, -0.03f), Slate * 0.45f);
        for (int row = 0; row < rows; row++)
        {
            float shift = row % 2 * 0.5f;
            for (int i = 0; i <= slates; i++)
            {
                float left = MathF.Max(-_half, -_half + (i - shift) * style.Width / slates);
                float right = MathF.Min(_half, -_half + (i + 1 - shift) * style.Width / slates);
                if (right <= left) continue;
                // Each row lies on the one below it, so its lower edge stands out a little and throws a thin shadow.
                _mesh.Quad(OnSlope(left, row / (float)rows, 0.05f), OnSlope(right, row / (float)rows, 0.05f),
                    OnSlope(right, (row + 1f) / rows), OnSlope(left, (row + 1f) / rows),
                    Slate.Jitter(stage.Rng, 0.13f));
            }
        }
        var back = new Vector3(0, Eaves, -Depth);
        _mesh.Quad(OnSlope(-_half, 1), OnSlope(_half, 1), back + new Vector3(_half, 0, 0),
            back - new Vector3(_half, 0, 0), Slate * 0.8f);
        _mesh.Tube(OnSlope(-_half, 1, 0.03f), OnSlope(_half, 1, 0.03f), 0.13f, 0.13f, 6, RedBrick * 0.9f);
        if (style.HasSkylight) AddSkylight();
    }

    void AddSkylight()
    {
        const float center = 0.7f;
        const float halfWidth = 0.55f;
        foreach (var (grow, lift, color) in new[] { (0.10f, 0.10f, Paint), (0f, 0.13f, Hex(0x9FC0D6)) })
        {
            float share = grow / 5;
            _mesh.Quad(OnSlope(center - halfWidth - grow, 0.42f - share, lift),
                OnSlope(center + halfWidth + grow, 0.42f - share, lift),
                OnSlope(center + halfWidth + grow, 0.66f + share, lift),
                OnSlope(center - halfWidth - grow, 0.66f + share, lift), color);
        }
    }

    /// <summary>
    /// The wall between two houses goes on above the roof, so that a fire stays with whoever made it.
    /// </summary>
    void AddPartyWall(float x)
    {
        const float rise = 0.30f;
        const int pieces = 8;
        float left = x - PartyWall / 2;
        float right = x + PartyWall / 2;
        for (int i = 0; i < pieces; i++)
        {
            float from = i / (float)pieces;
            float to = (i + 1f) / pieces;
            var brick = style.Brick.Jitter(stage.Rng, 0.12f) * 0.9f;
            foreach (float side in new[] { left, right })
                _mesh.Quad(OnSlope(side, from), OnSlope(side, to), OnSlope(side, to, rise), OnSlope(side, from, rise),
                    brick);
            _mesh.Quad(OnSlope(left - 0.04f, from, rise), OnSlope(right + 0.04f, from, rise),
                OnSlope(right + 0.04f, to, rise), OnSlope(left - 0.04f, to, rise), Stone.Jitter(stage.Rng, 0.08f));
        }
        _mesh.Quad(OnSlope(left, 0, -0.3f), OnSlope(right, 0, -0.3f), OnSlope(right, 0, rise), OnSlope(left, 0, rise),
            style.Brick * 0.85f);
        ChimneyStack.Add(stage, new(x, Ridge - 0.9f, -Depth / 2), style.Pots, height: stage.Between(2.5f, 2.9f),
            style.Brick * 0.95f, style.Mortar, perches, x < 0 ? style.SmokingPot : -1);
    }

    // ---- The back wall ------------------------------------------------------------------------------------

    void AddWindows()
    {
        AddSash(new(-_kitchenSide * 1.25f, 3.55f, 0), width: 1.15f, height: 1.65f);
        AddSash(new(_kitchenSide * 1.25f, 3.75f, 0), width: 0.95f, height: 1.45f);
        AddGardenDoor(new(-_kitchenSide * 1.2f, 0.15f, 0));
    }

    /// <summary>
    /// A sash window: two frames that slide past each other, the upper one in front. Glass is drawn without being
    /// see-through. From outside, by day, one sees the sky in it at the top and a dark room at the bottom, and a color
    /// that runs from one to the other is all it takes.
    /// </summary>
    /// <param name="sill">The middle of its lower edge, on the wall.</param>
    void AddSash(Vector3 sill, float width, float height)
    {
        Vector3 At(float x, float y, float z) => sill + new Vector3(x, y, z);
        _mesh.Box(At(0, height / 2, 0.03f), new(width + 0.18f, height + 0.14f, 0.08f), Paint);
        AddGlass(At(0, 0.05f, 0.076f), width, height / 2 - 0.08f, darkest: 0);
        AddGlass(At(0, height / 2 + 0.03f, 0.10f), width, height / 2 - 0.08f, darkest: 0.45f);
        _mesh.Box(At(0, height / 2, 0.10f), new(width + 0.06f, 0.07f, 0.06f), Paint);
        _mesh.Box(At(0, height / 2, 0.105f), new(0.045f, height, 0.02f), Paint);
        _mesh.Box(At(0, -0.12f, 0.10f), new(width + 0.42f, 0.11f, 0.24f), Stone);
        // The arch above it, from the better bricks.
        const int bricks = 9;
        for (int i = 0; i < bricks; i++)
        {
            float lean = (i - (bricks - 1) / 2f) / bricks;
            float x = lean * (width + 0.44f);
            const float half = 0.060f;
            _mesh.Quad(At(x - half, height + 0.10f, 0.02f), At(x + half, height + 0.10f, 0.02f),
                At(x + half + lean * 0.12f, height + 0.38f, 0.02f), At(x - half + lean * 0.12f, height + 0.38f, 0.02f),
                RedBrick.Jitter(stage.Rng, 0.12f));
        }
    }

    /// <param name="darkest">0 is a dark room below, 1 nothing but sky.</param>
    void AddGlass(Vector3 bottom, float width, float height, float darkest)
    {
        var room = Hex(0x36434E);
        var sky = Hex(0xB4CCDC);
        var low = Mix(room, sky, darkest);
        var high = Mix(room, sky, darkest + 0.50f);
        var left = bottom - new Vector3(width / 2, 0, 0);
        var right = bottom + new Vector3(width / 2, 0, 0);
        var up = new Vector3(0, height, 0);
        _mesh.Tri(left, right, right + up, low, low, high);
        _mesh.Tri(left, right + up, left + up, low, high, high);
        // Net curtains. One is never sure whether anybody stands behind them.
        var curtain = new Vector3(width * 0.17f, 0, 0);
        var forward = new Vector3(0, 0, 0.004f);
        foreach (var (edge, inward) in new[] { (left, curtain), (right, -curtain) })
            _mesh.Quad(edge + forward, edge + inward + forward, edge + inward * 0.75f + up + forward,
                edge + up + forward, Hex(0xD6D8D2));
    }

    void AddGardenDoor(Vector3 foot)
    {
        const float width = 1.7f;
        const float height = 2.25f;
        Vector3 At(float x, float y, float z) => foot + new Vector3(x, y, z);
        _mesh.Box(At(0, height / 2, 0.03f), new(width + 0.2f, height + 0.12f, 0.08f), style.Door);
        foreach (int side in new[] { -1, 1 })
        {
            AddGlass(At(side * width / 4, 0.55f, 0.076f), width / 2 - 0.16f, height - 0.75f, darkest: 0.1f);
            _mesh.Box(At(side * width / 4, 1.35f, 0.085f), new(width / 2 - 0.1f, 0.05f, 0.03f), style.Door);
        }
        _mesh.Box(At(0, -0.05f, 0.35f), new(width + 0.5f, 0.2f, 0.7f), Stone);
    }

    /// <summary>The water of the roof has to go somewhere, and nobody ever painted the pipe in the color of the wall.
    /// </summary>
    void AddPipes()
    {
        var gutter = OnSlope(0, 0) + new Vector3(0, -0.05f, 0.06f);
        _mesh.Box(gutter, new(style.Width, 0.12f, 0.13f), Iron);
        // On the side without the kitchen, or it would go down through the kitchen roof.
        float x = -_kitchenSide * (_half - 0.32f);
        _mesh.Tube(new(x, Eaves - 0.25f, 0.30f), new(x, Eaves - 0.75f, 0.09f), 0.05f, 0.05f, 6, Iron);
        _mesh.Tube(new(x, Eaves - 0.75f, 0.09f), new(x, 0, 0.09f), 0.05f, 0.05f, 6, Iron);
    }

    // ---- The kitchen --------------------------------------------------------------------------------------

    void AddKitchen()
    {
        float x = _kitchenSide * (_half - KitchenWidth / 2 - 0.08f);
        float height = style.KitchenHeight;
        var foot = new Vector3(x, 0, KitchenLength / 2);
        Brickwork.AddBlock(stage, foot, new(KitchenWidth, height, KitchenLength), style.Brick * 1.04f, sides: true,
            style.Mortar);
        AddKitchenRoof(x, height);
        AddSash(new(x, 1.05f, KitchenLength), width: 1.0f, height: 1.15f);
        if (height > 4) AddSash(new(x, 3.0f, KitchenLength), width: 0.85f, height: 1.1f);
        // The same window again, but around the corner: turn the paper instead of the pen.
        var aroundCorner = Matrix4x4.CreateRotationY(MathF.PI / 2)
            * Matrix4x4.CreateTranslation(x + KitchenWidth / 2, 0, KitchenLength * 0.5f);
        _mesh.At(aroundCorner, () => AddSash(new(0, height > 4 ? 2.6f : 1.05f, 0), width: 0.85f, height: 1.15f));
    }

    void AddKitchenRoof(float x, float height)
    {
        const int rows = 6;
        const float rise = 1.0f;
        const float overhang = 0.16f;
        float left = x - KitchenWidth / 2 - 0.06f;
        float right = x + KitchenWidth / 2 + 0.06f;
        Vector3 On(float side, float up, float lift) =>
            new(side, height + rise * up + lift, float.Lerp(KitchenLength + overhang, 0, up));

        _mesh.Quad(On(left, 0, 0), On(right, 0, 0), On(right, 1, 0), On(left, 1, 0), Slate * 0.45f);
        for (int row = 0; row < rows; row++)
        {
            for (int i = 0; i < 4; i++)
            {
                float from = float.Lerp(left, right, i / 4f);
                float to = float.Lerp(left, right, (i + 1) / 4f);
                _mesh.Quad(On(from, row / (float)rows, 0.09f), On(to, row / (float)rows, 0.09f),
                    On(to, (row + 1f) / rows, 0.05f), On(from, (row + 1f) / rows, 0.05f),
                    Slate.Jitter(stage.Rng, 0.13f));
            }
        }
        foreach (float side in new[] { left + 0.06f, right - 0.06f })
            _mesh.Tri(new(side, height, KitchenLength), new(side, height, 0), new(side, height + rise, 0),
                style.Brick * 0.9f);
        _mesh.Box(On(x, 0, 0), new(KitchenWidth + 0.14f, 0.11f, 0.11f), Iron);
    }
}
