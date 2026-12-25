using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The American-style dairy barn that Hokkaido adopted: a roof with a kink in it, big doors and a silo. Built around
/// its own origin, with the ridge along Z and the doors facing +Z.
/// </summary>
public sealed class Barn
{
    const float HalfWidth = 3.4f;
    const float HalfLength = 5.2f;
    const float WallHeight = 3;
    const float Foundation = -0.4f;         // starts below the ground, so a slope leaves no gap
    const float RoofThickness = 0.12f;

    static readonly Vector3 SnowColor = Hex(0xF5F9FF);
    static readonly Vector3 TrimColor = Hex(0xF3EFE6);

    /// <summary>The outline of the gable end as (x, y): left wall, up over the roof, right wall.</summary>
    static readonly Vector2[] Outline =
    [
        new(-HalfWidth, 0), new(-HalfWidth, WallHeight), new(-HalfWidth * 0.62f, 5.6f), new(0, 7),
        new(HalfWidth * 0.62f, 5.6f), new(HalfWidth, WallHeight), new(HalfWidth, 0),
    ];
    const int FirstRoofPanel = 1;           // the panel from Outline[1] to Outline[2]
    const int LastRoofPanel = 4;

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly Vector3 _walls;
    readonly Vector3 _roof;
    readonly float _snow;
    readonly List<Perch>? _perches;

    Barn(Stage stage, Vector3 walls, Vector3 roof, float snow, List<Perch>? perches)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _walls = walls;
        _roof = roof;
        _snow = snow;
        _perches = perches;
    }

    /// <param name="yaw">Degrees: 0 turns the doors to the viewer, more turns it to the right.</param>
    /// <param name="snow">Thickness on the upper half of the roof, in meters.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 walls, Vector3 roof, float snow,
        List<Perch>? perches)
    {
        var barn = new Barn(stage, walls, roof, snow, perches);
        stage.Solid.At(at, yaw, scale: 1, barn.Build);
    }

    void Build()
    {
        AddGableEnd(-HalfLength);
        AddGableEnd(HalfLength);
        AddLongWall(-HalfWidth);
        AddLongWall(HalfWidth);
        for (int panel = FirstRoofPanel; panel <= LastRoofPanel; panel++)
            AddRoofPanel(panel);
        AddDoors();
        AddHayloftHatch();
        AddRidgePerches();
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(new(0, 3, 0)), new(5, 5.2f, 6)));
        AddSilo(new(-HalfWidth - 1.9f, 0, -1.5f));
    }

    /// <summary>Fills the outline with triangles that all share its first corner: a "fan".</summary>
    void AddGableEnd(float z)
    {
        var first = new Vector3(Outline[0].X, Outline[0].Y + Foundation, z);
        for (int i = 1; i < Outline.Length - 1; i++)
            _mesh.Tri(first, new(Outline[i], z), new(Outline[i + 1], z), _walls);
    }

    void AddLongWall(float x)
    {
        _mesh.Quad(
            new(x, Foundation, -HalfLength), new(x, Foundation, HalfLength),
            new(x, WallHeight, HalfLength), new(x, WallHeight, -HalfLength),
            _walls * 0.95f);
    }

    void AddRoofPanel(int panel)
    {
        const float eaves = 0.4f;
        var from = Outline[panel];
        var to = Outline[panel + 1];
        var along = Vector2.Normalize(to - from);
        if (panel == FirstRoofPanel) from -= along * eaves;
        if (panel == LastRoofPanel) to += along * eaves;

        AddRoofLayer(from, to, along, RoofThickness, overhang: 0.45f, _roof);
        bool isUpperPanel = panel is 2 or 3;
        if (_snow > 0 && isUpperPanel)
            AddRoofLayer(from, to, along, RoofThickness + _snow, overhang: 0.38f, SnowColor);
    }

    /// <summary>
    /// One slab over the length of the barn; <paramref name="lift"/> is where its top surface lies. Two slabs that only
    /// touch at their lower corners would leave a groove along the ridge, so there the top goes on up to where both
    /// surfaces meet.
    /// </summary>
    void AddRoofLayer(Vector2 from, Vector2 to, Vector2 along, float lift, float overhang, Vector3 color)
    {
        var outward = new Vector2(-along.Y, along.X);
        float z = HalfLength + overhang;
        var topFrom = from + outward * lift;
        var topTo = to + outward * lift;
        if (from.X == 0) topFrom = new Vector2(0, RidgeTop(lift));
        if (to.X == 0) topTo = new Vector2(0, RidgeTop(lift));

        _mesh.Quad(new(topFrom, -z), new(topFrom, z), new(topTo, z), new(topTo, -z), color);
        _mesh.Quad(new(from, z), new(topFrom, z), new(topTo, z), new(to, z), color * 0.95f);
        _mesh.Quad(new(from, -z), new(topFrom, -z), new(topTo, -z), new(to, -z), color * 0.95f);
        _mesh.Quad(new(from, -z), new(from, z), new(topFrom, z), new(topFrom, -z), color * 0.9f);
        _mesh.Quad(new(to, -z), new(to, z), new(topTo, z), new(topTo, -z), color * 0.9f);
    }

    /// <summary>The height at which two layers of this thickness meet above the ridge.</summary>
    static float RidgeTop(float lift)
    {
        var ridge = Outline[FirstRoofPanel + 2];
        var along = Vector2.Normalize(ridge - Outline[FirstRoofPanel + 1]);
        return ridge.Y + lift / along.X;
    }

    /// <summary>A white frame, two doors, and the white cross that every such barn seems to have on each.</summary>
    void AddDoors()
    {
        const float doorOffset = 0.68f;
        const float doorHeight = 1.3f;
        _mesh.Box(new(0, 1.35f, HalfLength + 0.04f), new(2.9f, 2.7f, 0.08f), TrimColor);
        _mesh.Box(new(-doorOffset, doorHeight, HalfLength + 0.08f), new(1.26f, 2.5f, 0.08f), _walls * 0.85f);
        _mesh.Box(new(doorOffset, doorHeight, HalfLength + 0.08f), new(1.26f, 2.5f, 0.08f), _walls * 0.85f);
        foreach (float x in new[] { -doorOffset, doorOffset })
        {
            AddCrossBeam(x, doorHeight, -1.10f);
            AddCrossBeam(x, doorHeight, 1.10f);
        }
    }

    /// <param name="tilt">In radians.</param>
    void AddCrossBeam(float x, float y, float tilt)
    {
        var place = Matrix4x4.CreateRotationZ(tilt) * Matrix4x4.CreateTranslation(x, y, HalfLength + 0.13f);
        _mesh.At(place, () => _mesh.Box(default, new(2.65f, 0.10f, 0.03f), TrimColor));
    }

    void AddHayloftHatch()
    {
        _mesh.Box(new(0, 4.6f, HalfLength + 0.04f), new(1.2f, 1.2f, 0.08f), TrimColor);
        _mesh.Box(new(0, 4.6f, HalfLength + 0.07f), new(1.0f, 1.0f, 0.08f), Hex(0x3A2E2C));
    }

    void AddRidgePerches()
    {
        if (_perches == null) return;
        for (float z = -HalfLength; z <= HalfLength + 0.2f; z += 0.65f)
            _perches.Add(new Perch(_mesh.ToWorld(new(0, RidgeTop(RoofThickness + _snow), z)), Vector3.UnitY));
    }

    void AddSilo(Vector3 foot)
    {
        const int sides = 14;
        const float wallTop = 7.6f;
        Vector3 Level(float y) => foot + new Vector3(0, y, 0);

        _mesh.Tube(Level(Foundation), Level(wallTop), 1.35f, 1.35f, sides, Hex(0xC9C4BB));
        for (float y = 1.2f; y < 7.4f; y += 1.2f)       // steel hoops
            _mesh.Tube(Level(y), Level(y + 0.08f), 1.39f, 1.39f, sides, Hex(0x8F8B86));
        _mesh.Tube(Level(wallTop), Level(8.9f), 1.5f, 0.05f, sides, _snow > 0 ? SnowColor : _roof);
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(Level(4)), new(2, 6.4f, 2)));
    }
}
