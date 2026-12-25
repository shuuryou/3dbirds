using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A gabled house. It is built around its own origin, with the ridge along X and the front facing +Z; the mesh
/// builder then turns it and puts it in place.
/// </summary>
public sealed class House
{
    const float RoofThickness = 0.14f;
    const float PlankGap = 0.55f;
    const float PerchGap = 0.62f;
    const float ChimneyWidth = 0.8f;
    const float BesideChimney = 0.2f;       // meters that a bird on the ridge keeps between itself and the bricks

    static readonly Vector3 SnowColor = Hex(0xF5F9FF);
    static readonly Vector3 StepColor = Hex(0x8F8A84);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly HouseStyle _style;
    readonly List<Perch>? _perches;
    readonly float _halfWidth;
    readonly float _halfDepth;
    readonly float _ridge;                  // height of the top of the roof
    readonly float _slopeLength;            // from the ridge down to the top of the wall
    readonly float _chimney;                // where along the ridge it stands, if there is one
    int _windows;                           // so far

    House(Stage stage, HouseStyle style, List<Perch>? perches)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _style = style;
        _perches = perches;
        _halfWidth = style.Width / 2;
        _halfDepth = style.Depth / 2;
        _ridge = style.Wall + style.Roof;
        _slopeLength = MathF.Sqrt(_halfDepth * _halfDepth + style.Roof * style.Roof);
        _chimney = _halfWidth * 0.55f;
    }

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    /// <param name="perches">Receives places along the ridge, the gutter and the front of the roof.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, HouseStyle style, List<Perch>? perches)
    {
        var house = new House(stage, style, perches);
        stage.Solid.At(at, yaw, scale: 1, house.Build);
    }

    void Build()
    {
        AddWall(new(-_halfWidth, -_style.Foundation, _halfDepth), new(_halfWidth, -_style.Foundation, _halfDepth));
        AddWall(new(-_halfWidth, -_style.Foundation, -_halfDepth), new(_halfWidth, -_style.Foundation, -_halfDepth));
        AddGableEnd(-_halfWidth);
        AddGableEnd(_halfWidth);
        if (_style.Planks) AddFrontPlanks();
        AddRoofSide(1);
        AddRoofSide(-1);
        float door = -_halfWidth * 0.35f;
        AddDoor(door);
        AddFrontWindows(door);
        if (_style.HasChimney) AddChimney();

        var radii = new Vector3(
            _halfWidth * 1.15f, (_style.Wall + _style.Roof) * 0.72f, _halfWidth * 1.0f);
        _stage.Obstacles.Add(new Obstacle(_mesh.ToWorld(new(0, _style.Wall * 0.7f, 0)), radii));
    }

    void AddWall(Vector3 footA, Vector3 footB)
    {
        var topA = footA with { Y = _style.Wall };
        var topB = footB with { Y = _style.Wall };
        _mesh.Quad(footA, footB, topB, topA, _style.WallColor);
    }

    /// <summary>A short side: wall, the triangle under the roof, and two windows.</summary>
    void AddGableEnd(float x)
    {
        AddWall(new(x, -_style.Foundation, _halfDepth), new(x, -_style.Foundation, -_halfDepth));
        _mesh.Tri(new(x, _style.Wall, _halfDepth), new(x, _style.Wall, -_halfDepth), new(x, _ridge, 0),
            _style.WallColor * 0.97f);

        float outside = x + MathF.Sign(x) * 0.02f;
        if (_style.Planks)
        {
            for (float z = -_halfDepth + 0.4f; z < _halfDepth; z += PlankGap)
            {
                _mesh.Box(new(outside, _style.Wall * 0.5f, z), new(0.04f, _style.Wall, 0.06f),
                    _style.WallColor * 0.8f);
            }
        }
        AddWindow(new(outside, _style.Wall * 0.52f, 0), onGableEnd: true, 1.0f, 1.0f);
        AddWindow(new(outside, _style.Wall + _style.Roof * 0.36f, 0), onGableEnd: true, 0.7f, 0.7f);
    }

    void AddFrontPlanks()
    {
        for (float x = -_halfWidth + 0.4f; x < _halfWidth; x += PlankGap)
        {
            _mesh.Box(new(x, _style.Wall * 0.5f, _halfDepth + 0.02f), new(0.06f, _style.Wall, 0.04f),
                _style.WallColor * 0.8f);
        }
    }

    // ---- Roof ---------------------------------------------------------------------------------------------

    /// <param name="side">1 for the front half of the roof, -1 for the back.</param>
    void AddRoofSide(int side)
    {
        var down = Vector3.Normalize(new Vector3(0, -_style.Roof, _halfDepth * side));
        var outward = Vector3.Normalize(new Vector3(0, _halfDepth, _style.Roof * side));

        AddSlab(down, outward, lift: 0, RoofThickness, inset: 0, _style.RoofColor);
        if (_style.Snow > 0)
            AddSlab(down, outward, lift: RoofThickness, _style.Snow, inset: 0.10f, SnowColor);
        else
            AddRoofSeams(down, outward);

        bool isFront = side == 1;
        if (_perches != null && isFront) AddRoofPerches(_perches, down, outward);
    }

    /// <summary>A sloping plank as large as half the roof; used for the roof itself and for the snow on it.</summary>
    /// <param name="lift">Distance above the bottom of the roof.</param>
    /// <param name="inset">How much smaller it is than the roof on every side.</param>
    void AddSlab(Vector3 down, Vector3 outward, float lift, float thickness, float inset, Vector3 color)
    {
        float overhang = _style.Eaves * 0.8f;
        var ridge = new Vector3(0, _ridge, 0);
        var top = ridge + outward * lift;
        var bottom = ridge + down * (_slopeLength + _style.Eaves - inset) + outward * lift;
        var left = new Vector3(-_halfWidth - overhang + inset, 0, 0);
        var right = new Vector3(_halfWidth + overhang - inset, 0, 0);
        var thick = outward * thickness;
        var edgeColor = color * 0.95f;

        _mesh.Quad(top + left + thick, top + right + thick, bottom + right + thick, bottom + left + thick, color);
        _mesh.Quad(top + left, top + right, bottom + right, bottom + left, color * 0.8f);

        // Two slabs that only touch at their lower corners leave a groove along the ridge. Fill it up to the line
        // where their surfaces would meet, so that birds on the ridge have something under their feet.
        var peak = new Vector3(0, _ridge + (lift + thickness) / outward.Y, 0);
        _mesh.Quad(top + left + thick, top + right + thick, peak + right, peak + left, color);
        _mesh.Tri(top + left, top + left + thick, peak + left, edgeColor);
        _mesh.Tri(top + right, top + right + thick, peak + right, edgeColor);
        _mesh.Quad(bottom + left, bottom + right, bottom + right + thick, bottom + left + thick, edgeColor);
        _mesh.Quad(top + left, bottom + left, bottom + left + thick, top + left + thick, edgeColor);
        _mesh.Quad(top + right, bottom + right, bottom + right + thick, top + right + thick, edgeColor);
    }

    /// <summary>Dark lines from ridge to gutter, which make a plain slab read as roofing.</summary>
    void AddRoofSeams(Vector3 down, Vector3 outward)
    {
        float overhang = _style.Eaves * 0.8f;
        var seamWidth = new Vector3(0.05f, 0, 0);
        for (float x = -_halfWidth - overhang + 0.3f; x < _halfWidth + overhang; x += 0.5f)
        {
            var top = new Vector3(x, _ridge, 0) + outward * 0.15f;
            var bottom = top + down * (_slopeLength + _style.Eaves);
            top -= down * 0.15f * MathF.Abs(outward.Z) / outward.Y;         // up to the very ridge
            _mesh.Quad(top, top + seamWidth, bottom + seamWidth, bottom, _style.RoofColor * 0.75f);
        }
    }

    void AddRoofPerches(List<Perch> perches, Vector3 down, Vector3 outward)
    {
        float surface = RoofThickness + _style.Snow;
        for (float x = -_halfWidth; x <= _halfWidth; x += PerchGap)
        {
            if (!IsInChimney(x))
            {
                var ridge = new Vector3(x, _ridge + surface / outward.Y * 0.96f, 0);
                perches.Add(new Perch(_mesh.ToWorld(ridge), Vector3.UnitY));
            }

            // Above the gutter, looking out.
            float toGutter = _slopeLength + _style.Eaves - 0.28f;
            var gutter = new Vector3(x + 0.2f, _ridge, 0) + down * toGutter + outward * surface;
            perches.Add(new Perch(_mesh.ToWorld(gutter), _mesh.ToWorldDir(outward + new Vector3(0, 0, 0.5f))));

            // Here and there on the slope.
            if (_stage.Rng.NextSingle() >= 0.6f) continue;
            float share = _stage.Between(0.25f, 0.75f);
            var slope = new Vector3(x, _ridge, 0) + down * _slopeLength * share + outward * surface;
            perches.Add(new Perch(_mesh.ToWorld(slope), _mesh.ToWorldDir(outward)));
        }
    }

    /// <summary>The chimney goes right through the ridge, and nobody can sit where the bricks are.</summary>
    bool IsInChimney(float x) =>
        _style.HasChimney && MathF.Abs(x - _chimney) < ChimneyWidth / 2 + BesideChimney;

    // ---- Details ------------------------------------------------------------------------------------------

    void AddDoor(float x)
    {
        _mesh.Box(new(x, 1.0f, _halfDepth + 0.03f), new(1.15f, 2.15f, 0.08f), _style.TrimColor);
        _mesh.Box(new(x, 0.98f, _halfDepth + 0.06f), new(0.92f, 2.0f, 0.10f), _style.DoorColor);
        _mesh.Box(new(x, 0.0f, _halfDepth + 0.5f), new(1.7f, 0.24f, 1.0f), StepColor);
    }

    /// <summary>Evenly spread, but a window that would overlap the door moves aside.</summary>
    void AddFrontWindows(float door)
    {
        for (int i = 0; i < _style.Windows; i++)
        {
            float x = -_halfWidth + _style.Width * (i + 0.5f) / _style.Windows;
            if (MathF.Abs(x - door) < 1.2f) x = door + (x > door ? 1.6f : -1.6f);
            if (MathF.Abs(x) < _halfWidth - 0.6f)
                AddWindow(new(x, _style.Wall * 0.55f, _halfDepth + 0.03f), onGableEnd: false, 1.05f, 1.05f);
        }
    }

    void AddWindow(Vector3 center, bool onGableEnd, float width, float height)
    {
        // The same window fits both walls: on a gable end, "across" runs along Z instead of X.
        Vector3 Size(float across, float up, float thickness) =>
            onGableEnd ? new(thickness, up, across) : new(across, up, thickness);

        _mesh.Box(center, Size(width + 0.2f, height + 0.2f, 0.08f), _style.TrimColor);
        _mesh.Glow = _style.WindowGlow;
        _mesh.Switch = _style.Lamps is { Length: > 0 } lamps ? lamps[_windows++ % lamps.Length] : null;
        _mesh.IsPane = _mesh.Switch != null;
        _mesh.Box(center, Size(width, height, 0.11f), _style.WindowColor);
        _mesh.IsPane = false;
        _mesh.Switch = null;
        _mesh.Glow = 0;
        _mesh.Box(center, Size(0.06f, height, 0.14f), _style.TrimColor);
        _mesh.Box(center, Size(width, 0.06f, 0.14f), _style.TrimColor);
        if (_style.Snow > 0)
        {
            var sill = center + new Vector3(0, -height / 2 - 0.05f, 0);
            _mesh.Box(sill, Size(width + 0.3f, 0.10f, 0.28f), SnowColor);
        }
    }

    void AddChimney()
    {
        var center = new Vector3(_chimney, _ridge - 0.1f, -0.35f);
        _mesh.Box(center, new(ChimneyWidth, 2.2f, ChimneyWidth), _style.ChimneyColor);
        _mesh.Box(center + new Vector3(0, 1.15f, 0), new(0.98f, 0.18f, 0.98f), _style.ChimneyColor * 0.8f);
        if (_style.Snow > 0)
            _mesh.Box(center + new Vector3(0, 1.30f, 0), new(0.95f, 0.14f, 0.95f), SnowColor);

        var opening = _mesh.ToWorld(center + new Vector3(0, 1.35f, 0));
        _stage.Smoke.Add(new SmokeSource(opening, Size: 1, Drift: new(0.55f, 0, 0.1f)));
    }
}
