using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A half-timbered barn as in Germany or Alsace: dark oak beams with plaster in between, a steep roof of old clay
/// tiles, and tall doors that stand open. Built around its own origin, with the long side facing +Z.
/// </summary>
public sealed class TimberBarn
{
    // Meters
    const float HalfLength = 6.5f;
    const float HalfDepth = 3.6f;
    const float WallHeight = 3.1f;
    const float RidgeHeight = 7.4f;
    const float Foundation = -0.4f;
    const float Eaves = 0.55f;
    const float HalfDoorway = 1.9f;
    const float DoorHeight = 2.75f;
    const float RoofSlope = (RidgeHeight - WallHeight) / HalfDepth;     // rise per meter

    static readonly Vector3 Plaster = Hex(0xE9DFC8);
    static readonly Vector3 Oak = Hex(0x4B382B);
    static readonly Vector3 DoorWood = Hex(0x6E3B2C);
    static readonly Vector3 Shade = Hex(0x2A211B);
    static readonly Vector3 Hay = Hex(0xC9A54E);
    static readonly Vector3[] Clay = [Hex(0xA8553A), Hex(0xA04E36), Hex(0xAE5F42), Hex(0x96503A), Hex(0xA25C42)];

    /// <summary>Where the uprights stand along the front.</summary>
    static readonly float[] Posts = [-HalfLength, -5.0f, -3.45f, -HalfDoorway, HalfDoorway, 3.45f, 5.0f, HalfLength];

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly List<Perch>? _perches;
    readonly LightSwitch? _lamp;

    TimberBarn(Stage stage, List<Perch>? perches, LightSwitch? lamp)
    {
        _lamp = lamp;
        _stage = stage;
        _mesh = stage.Solid;
        _perches = perches;
    }

    /// <param name="yaw">Degrees: 0 turns the doors to the viewer, more turns it to the right.</param>
    /// <param name="lamp">For a barn that is lit from inside after dark.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch>? perches, LightSwitch? lamp = null)
    {
        var barn = new TimberBarn(stage, perches, lamp);
        stage.Solid.At(at, yaw, scale: 1, barn.Build);
    }

    void Build()
    {
        PlasterWalls();
        FrameFront();
        FrameGable(HalfLength);
        FrameGable(-HalfLength);
        FurnishInside();
        HangDoors();
        LayTiles(front: 1);
        LayTiles(front: -1);
        LayRidge();
        AddRoofPerches();
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(new(0, 3, 0)), new(7.6f, 4.8f, 4.6f)));
    }

    // ---- Walls --------------------------------------------------------------------------------------------

    void PlasterWalls()
    {
        AddFrontPanel(-HalfLength, -HalfDoorway, Foundation, WallHeight);
        AddFrontPanel(HalfDoorway, HalfLength, Foundation, WallHeight);
        AddFrontPanel(-HalfDoorway, HalfDoorway, DoorHeight, WallHeight);
        foreach (float x in new[] { -HalfLength, HalfLength })
        {
            _mesh.Quad(new(x, Foundation, -HalfDepth), new(x, Foundation, HalfDepth), new(x, WallHeight, HalfDepth),
                new(x, WallHeight, -HalfDepth), Plaster);
            _mesh.Tri(new(x, WallHeight, -HalfDepth), new(x, WallHeight, HalfDepth), new(x, RidgeHeight, 0), Plaster);
        }
        _mesh.Quad(new(-HalfLength, Foundation, -HalfDepth), new(HalfLength, Foundation, -HalfDepth),
            new(HalfLength, WallHeight, -HalfDepth), new(-HalfLength, WallHeight, -HalfDepth), Plaster);
    }

    void AddFrontPanel(float left, float right, float bottom, float top) =>
        _mesh.Quad(new(left, bottom, HalfDepth), new(right, bottom, HalfDepth), new(right, top, HalfDepth),
            new(left, top, HalfDepth), Plaster);

    void FrameFront()
    {
        Vector3 At(float x, float y) => new(x, y, HalfDepth);
        foreach (float x in Posts)
            AddBeam(At(x, Foundation), At(x, WallHeight - 0.3f));
        foreach (int side in new[] { -1, 1 })
        {
            AddBeam(At(side * HalfDoorway, 0.2f), At(side * HalfLength, 0.2f));
            AddBeam(At(side * HalfDoorway, 1.65f), At(side * HalfLength, 1.65f));
            // The slanting ones keep the frame from leaning over.
            AddBeam(At(side * HalfLength, 0.2f), At(side * 5.0f, 1.65f));
            AddBeam(At(side * 3.45f, 1.65f), At(side * 5.0f, WallHeight - 0.3f));
        }
        AddBeam(At(-HalfLength, WallHeight - 0.28f), At(HalfLength, WallHeight - 0.28f));
        AddBeam(At(-HalfDoorway, DoorHeight), At(HalfDoorway, DoorHeight));
    }

    void FrameGable(float x)
    {
        Vector3 At(float z, float y) => new(x, y, z);
        foreach (float z in new[] { -HalfDepth, -1.25f, 1.25f, HalfDepth })
            AddBeam(At(z, Foundation), At(z, WallHeight - 0.3f));
        foreach (float y in new[] { 0.2f, 1.65f, WallHeight - 0.28f })
            AddBeam(At(-HalfDepth, y), At(HalfDepth, y));
        float collar = WallHeight + 1.9f;
        float halfCollar = HalfDepth - 1.9f / RoofSlope;
        AddBeam(At(-halfCollar + 0.25f, collar), At(halfCollar - 0.25f, collar));
        AddBeam(At(0, WallHeight), At(0, RidgeHeight - 0.35f));
        AddBeam(At(-HalfDepth, 0.2f), At(-1.25f, 1.65f));
        AddBeam(At(HalfDepth, 0.2f), At(1.25f, 1.65f));
        AddBeam(At(-2.2f, WallHeight), At(-halfCollar * 0.5f, collar));
        AddBeam(At(2.2f, WallHeight), At(halfCollar * 0.5f, collar));
    }

    /// <summary>Square oak, half sunk into the wall. Hand-cut, so no two have the same color.</summary>
    void AddBeam(Vector3 from, Vector3 to) =>
        _mesh.Tube(from, to, 0.13f, 0.12f, 4, Oak.Jitter(_stage.Rng, 0.15f));

    // ---- Doorway ------------------------------------------------------------------------------------------

    /// <summary>A dark box behind the doorway, with last year's straw just catching the light.</summary>
    void FurnishInside()
    {
        const float back = 0.2f;
        _mesh.Quad(new(-HalfDoorway, 0, back), new(HalfDoorway, 0, back), new(HalfDoorway, DoorHeight, back),
            new(-HalfDoorway, DoorHeight, back), Shade);
        foreach (float x in new[] { -HalfDoorway, HalfDoorway })
        {
            _mesh.Quad(new(x, 0, back), new(x, 0, HalfDepth), new(x, DoorHeight, HalfDepth), new(x, DoorHeight, back),
                Shade);
        }
        _mesh.Quad(new(-HalfDoorway, DoorHeight, back), new(HalfDoorway, DoorHeight, back),
            new(HalfDoorway, DoorHeight, HalfDepth), new(-HalfDoorway, DoorHeight, HalfDepth), Shade);

        StackBales();
        if (_lamp != null) _stage.OnSwitch(_lamp, HangLamp);
    }

    /// <summary>
    /// A bulb under a tin shade, just inside the door. It lights the straw, and through the open door half the yard.
    /// </summary>
    void HangLamp()
    {
        var bulb = new Vector3(0.7f, DoorHeight - 0.55f, HalfDepth - 0.35f);
        _mesh.Tube(bulb + new Vector3(0, 0.12f, 0), bulb with { Y = DoorHeight }, 0.015f, 0.015f, 4, Shade);
        _mesh.Tube(bulb + new Vector3(0, 0.02f, 0), bulb + new Vector3(0, 0.20f, 0), 0.27f, 0.05f, 10, Hex(0x3E5A50));
        _mesh.Glow = 2.6f;
        _mesh.Ball(bulb, new(0.10f), detail: 1, Hex(0xFFD48A));
        _mesh.Glow = 0;
        // The light itself sits a little in front of the bulb, so that it finds its way out of the door.
        var light = _mesh.ToWorld(bulb + new Vector3(0, -0.1f, 0.3f));
        _stage.Lamps.Add(new Lamp(light, Hex(0xFFB05C), Power: 34, Reach: 17, Halo: 0.9f));
    }

    /// <summary>A stack that somebody has started to take from: every layer is a bale shorter.</summary>
    void StackBales()
    {
        var bale = new Vector3(0.86f, 0.44f, 0.55f);
        for (int layer = 0; layer < 4; layer++)
        {
            for (int i = 0; i < 4 - layer; i++)
            {
                var center = new Vector3(-1.4f + (i + layer % 2 * 0.3f) * 0.92f, (layer + 0.5f) * 0.47f, 2.4f);
                center += new Vector3(_stage.Between(-0.04f, 0.04f), 0, _stage.Between(-0.15f, 0.15f));
                _mesh.Box(center, bale, Hay.Jitter(_stage.Rng, 0.14f));
                foreach (float twine in new[] { -0.2f, 0.2f })
                    _mesh.Box(center + new Vector3(twine, 0, 0), new(0.03f, 0.46f, 0.57f), Hay * 0.6f);
            }
        }
    }

    /// <summary>
    /// Both leaves are swung wide open, against the wall but not quite. The roof comes down in front of them, so the
    /// further they stood out, the lower they would have to be to fit under it.
    /// </summary>
    void HangDoors()
    {
        const float bottom = 0.10f;
        const float top = 2.40f;
        const float middle = (bottom + top) / 2;
        foreach (int side in new[] { -1, 1 })
        {
            var hinge = new Vector3(side * HalfDoorway, 0, HalfDepth + 0.10f);
            _mesh.At(hinge, yawDegrees: side * -10, scale: 1, () =>
            {
                float width = HalfDoorway - 0.05f;
                for (int plank = 0; plank < 6; plank++)
                {
                    float x = side * (plank + 0.5f) * width / 6;
                    _mesh.Box(new(x, middle, 0), new(width / 6 - 0.02f, top - bottom, 0.07f),
                        DoorWood.Jitter(_stage.Rng, 0.10f));
                }
                foreach (float y in new[] { bottom + 0.32f, top - 0.32f })
                    _mesh.Box(new(side * width / 2, y, 0.06f), new(width, 0.16f, 0.06f), DoorWood * 0.8f);
            });
        }
    }

    // ---- Roof ---------------------------------------------------------------------------------------------

    /// <summary>Rows of tiles that overlap like the scales of a fish: the lower edge of each row stands out.</summary>
    void LayTiles(int front)
    {
        const int rows = 13;
        const int columns = 30;
        const float overhang = 0.35f;
        const float thickness = 0.09f;
        float eavesDepth = HalfDepth + Eaves;

        Vector3 PointAt(float column, float row, float lift)
        {
            float depth = eavesDepth * (1 - row / rows);
            float x = (column / columns * 2 - 1) * (HalfLength + overhang);
            return new Vector3(x, RidgeHeight - depth * RoofSlope + lift, front * depth);
        }

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                var color = Clay[_stage.Rng.Next(Clay.Length)].Jitter(_stage.Rng, 0.06f);
                var lowerLeft = PointAt(column, row, thickness + 0.03f);
                var lowerRight = PointAt(column + 1, row, thickness + 0.03f);
                _mesh.Quad(lowerLeft, lowerRight, PointAt(column + 1, row + 1, thickness * 0.4f),
                    PointAt(column, row + 1, thickness * 0.4f), color);
                _mesh.Quad(lowerLeft, lowerRight, PointAt(column + 1, row, 0), PointAt(column, row, 0), color * 0.7f);
            }
        }
    }

    void LayRidge() =>
        _mesh.Tube(new(-HalfLength - 0.4f, RidgeHeight + 0.02f, 0), new(HalfLength + 0.4f, RidgeHeight + 0.02f, 0),
            0.17f, 0.17f, 6, Clay[1]);

    /// <summary>Along the ridge, and scattered over the front of the roof, where the tiles are warm.</summary>
    void AddRoofPerches()
    {
        if (_perches == null) return;
        for (float x = -HalfLength + 0.8f; x <= HalfLength; x += 0.62f)
            _perches.Add(new Perch(_mesh.ToWorld(new(x, RidgeHeight + 0.17f, 0)), Vector3.UnitY));

        var outward = _mesh.ToWorldDir(new Vector3(0, 1, RoofSlope));
        for (int row = 0; row < 4; row++)
        {
            for (float x = -5.8f; x < 6; x += 1.5f)
            {
                float depth = 0.9f + row * 0.92f;
                float height = RidgeHeight - depth * RoofSlope + 0.10f;
                var spot = new Vector3(x + _stage.Between(-0.45f, 0.45f), height, depth);
                _perches.Add(new Perch(_mesh.ToWorld(spot), outward));
            }
        }
    }
}
