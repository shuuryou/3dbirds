using System.Numerics;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A tall, narrow town house with its half-timbered gable to the street, as they stand shoulder to shoulder around
/// old German squares. Every floor juts out a little over the one below. For the middle distance, after dark: the
/// windows are lit, and so is the front, from below.
/// </summary>
public sealed class GabledHouse
{
    const float Depth = 9;                  // meters
    const float GroundFloor = 3.2f;
    const float Floor = 2.6f;
    const float JutsOut = 0.18f;
    const float RoofSteepness = 1.55f;      // rise per meter

    static readonly Vector3 WindowLight = Hex(0xFFCF86);
    static readonly Vector3 Slate = Hex(0x343945);
    static readonly Vector3 Snow = Hex(0xC2CFEC);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly float _halfWidth;
    readonly int _floors;
    readonly Vector3 _plaster;
    readonly Vector3 _timber;
    readonly bool _hasSnow;
    readonly float _light;
    readonly Households? _households;       // only where the windows follow the clock

    GabledHouse(Stage stage, float width, int floors, Vector3 plaster, Vector3 timber, bool hasSnow,
        float light)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _halfWidth = width / 2;
        _floors = floors;
        _plaster = plaster * new Vector3(1, 0.88f, 0.70f);       // as it looks in warm light
        _timber = timber;
        _hasSnow = hasSnow;
        _light = light;
        _households = stage.DayCycle?.Households;
    }

    /// <param name="at">Middle of the front, at street level.</param>
    /// <param name="floors">Upper floors between the shop and the gable.</param>
    /// <param name="yaw">Degrees: 0 turns the gable to the viewer, more turns it to the right.</param>
    /// <param name="light">Of the windows and the floodlights: 1 is a big city, 0.5 a small town.</param>
    /// <param name="hasSnow">On the roof, and on every beam that sticks out far enough.</param>
    public static void Add(Stage stage, Vector3 at, float width, int floors, Vector3 plaster, Vector3 timber,
        float yaw = 0, bool hasSnow = false, float light = 1)
    {
        var house = new GabledHouse(stage, width, floors, plaster, timber, hasSnow, light);
        stage.OnSwitch(house._households?.Floodlights, () => stage.Solid.At(at, yaw, scale: 1, house.Build));
    }

    /// <summary>
    /// A place on the thick beam under the gable, where one can screw in a hook. Take the same position, yaw and floors
    /// as for the house itself.
    /// </summary>
    /// <param name="along">Meters from the middle of the front; more is to the right.</param>
    public static Vector3 OnGableBeam(Vector3 at, float yaw, int floors, float along)
    {
        var onBeam = new Vector3(along, GroundFloor + floors * Floor + 0.08f, (floors + 1) * JutsOut + 0.06f);
        return at + Vector3.Transform(onBeam, Matrix4x4.CreateRotationY(yaw * MathF.PI / 180));
    }

    void Build()
    {
        AddShop();
        for (int floor = 0; floor < _floors; floor++)
            AddFloor(floor);
        AddGable();
        if (_hasSnow) AddSnow();
    }

    float Front(int floor) => (floor + 1) * JutsOut;

    /// <summary>The floodlights stand on the street, so the front gets darker toward the top.</summary>
    float Floodlight(float height) => MathF.Max(0.62f - height * 0.026f, 0.10f) * _light;

    void AddPanel(float left, float right, float bottom, float top, float z, Vector3 color) =>
        _mesh.Quad(new(left, bottom, z), new(right, bottom, z), new(right, top, z), new(left, top, z), color);

    void AddShop()
    {
        var sandstone = Hex(0xA05A48);
        _mesh.Glow = Floodlight(0);
        AddPanel(-_halfWidth, _halfWidth, 0, GroundFloor, 0, sandstone);
        int arches = (int)(_halfWidth * 2 / 2.1f);
        float step = _halfWidth * 2 / arches;
        for (int i = 0; i < arches; i++)
        {
            float middle = -_halfWidth + (i + 0.5f) * step;
            _mesh.Glow = _stage.Between(0.7f, 1.5f) * _light;
            BeginPane(_households?.Shop);
            AddPanel(middle - step * 0.34f, middle + step * 0.34f, 0.1f, 2.3f, 0.08f, WindowLight);
            // An arch, from four corners.
            _mesh.Quad(new(middle - step * 0.34f, 2.3f, 0.08f), new(middle + step * 0.34f, 2.3f, 0.08f),
                new(middle + step * 0.17f, 2.7f, 0.08f), new(middle - step * 0.17f, 2.7f, 0.08f), WindowLight);
            EndPane();
        }
        _mesh.Glow = 0;
        AddSides(0, GroundFloor, 0);
    }

    void AddFloor(int floor)
    {
        float bottom = GroundFloor + floor * Floor;
        float top = bottom + Floor;
        float z = Front(floor);
        _mesh.Glow = Floodlight(bottom);
        AddPanel(-_halfWidth, _halfWidth, bottom, top, z, _plaster);
        AddSides(bottom, top, z);

        float beamZ = z + 0.06f;
        AddPanel(-_halfWidth, _halfWidth, bottom - 0.08f, bottom + 0.22f, beamZ, _timber);
        AddPanel(-_halfWidth, _halfWidth, bottom + 0.80f, bottom + 0.95f, beamZ, _timber);

        int windows = Math.Max((int)(_halfWidth * 2 / 1.35f), 2);
        float step = _halfWidth * 2 / windows;
        for (int i = 0; i <= windows; i++)
        {
            float x = -_halfWidth + i * step;
            AddPanel(x - 0.11f, x + 0.11f, bottom, top, beamZ, _timber);
        }
        for (int i = 0; i < windows; i++)
        {
            float x = -_halfWidth + (i + 0.5f) * step;
            AddWindow(x, bottom + 1.0f, step * 0.50f, 1.15f, beamZ);
            // Under every window a slanting brace, leaning the other way next door.
            float lean = (i % 2 == 0 ? 1 : -1) * step * 0.36f;
            AddBrace(x - lean, bottom + 0.2f, x + lean, bottom + 0.8f, beamZ);
        }
    }

    void AddSides(float bottom, float top, float front)
    {
        foreach (float x in new[] { -_halfWidth, _halfWidth })
        {
            _mesh.Quad(new(x, bottom, front), new(x, bottom, -Depth), new(x, top, -Depth), new(x, top, front),
                _plaster * 0.8f);
        }
    }

    void AddWindow(float x, float bottom, float width, float height, float z)
    {
        bool isLit = _stage.Rng.NextSingle() < 0.55f;
        float outerGlow = _mesh.Glow;
        _mesh.Glow = isLit ? _stage.Between(0.6f, 1.4f) * _light : 0;
        var color = isLit ? WindowLight.Jitter(_stage.Rng, 0.15f) : Hex(0x1D2432);
        if (_households != null && !isLit)
        {
            // Dark now, at nine in the evening. But it has a light as well, for another hour.
            color = WindowLight;
            _mesh.Glow = 0.9f * _light;
        }
        BeginPane(_households?.Next(isUpLate: isLit));
        AddPanel(x - width / 2, x + width / 2, bottom, bottom + height, z + 0.02f, color);
        EndPane();
        _mesh.Glow = outerGlow;
        AddPanel(x - 0.04f, x + 0.04f, bottom, bottom + height, z + 0.05f, _plaster);
    }

    /// <summary>What is added until <see cref="EndPane"/> is glass, and lit by somebody's own lamp.</summary>
    void BeginPane(LightSwitch? lamp)
    {
        _mesh.Switch = lamp;
        _mesh.IsPane = lamp != null;
    }

    void EndPane()
    {
        _mesh.Switch = _households?.Floodlights;
        _mesh.IsPane = false;
    }

    void AddBrace(float x, float y, float toX, float toY, float z)
    {
        var halfWidth = new Vector3(0.10f, 0, 0);
        var foot = new Vector3(x, y, z);
        var head = new Vector3(toX, toY, z);
        _mesh.Quad(foot - halfWidth, foot + halfWidth, head + halfWidth, head - halfWidth, _timber);
    }

    void AddGable()
    {
        float bottom = GroundFloor + _floors * Floor;
        float z = Front(_floors);
        float rise = _halfWidth * RoofSteepness;
        var left = new Vector3(-_halfWidth, bottom, z);
        var right = new Vector3(_halfWidth, bottom, z);
        var peak = new Vector3(0, bottom + rise, z);
        _mesh.Glow = Floodlight(bottom);
        _mesh.Tri(left, right, peak, _plaster);

        float beamZ = z + 0.06f;
        for (float y = 0; y < rise * 0.85f; y += Floor)
        {
            float half = _halfWidth * (1 - y / rise);
            AddPanel(-half, half, bottom + y - 0.08f, bottom + y + 0.2f, beamZ, _timber);
            int posts = Math.Max((int)(half * 2 / 1.4f), 1);
            for (int i = 0; i < posts; i++)
            {
                float x = -half + (i + 0.5f) * half * 2 / posts;
                bool isUnderRoof = MathF.Abs(x) + 0.5f < half * (1 - Floor * 0.6f / rise);
                if (!isUnderRoof) continue;
                AddGableWindow(x, y, bottom, beamZ);
            }
        }
        // The bargeboards along both edges.
        var thick = new Vector3(0, 0.34f, 0.1f);
        _mesh.Quad(left, peak, peak + thick, left + thick, _timber);
        _mesh.Quad(right, peak, peak + thick, right + thick, _timber);
        _mesh.Glow = 0;

        var back = new Vector3(0, 0, -Depth - z);
        var eaves = new Vector3(0.35f, -0.35f * RoofSteepness, 0.25f);
        var above = new Vector3(0, 0.25f, 0.25f);
        var roof = _hasSnow ? Snow : Slate;
        _mesh.Quad(right + eaves, peak + above, peak + above + back, right + eaves + back, roof);
        _mesh.Quad(left + eaves with { X = -eaves.X }, peak + above, peak + above + back,
            left + eaves with { X = -eaves.X } + back, roof);
    }

    /// <summary>How far the slanting edge of the gable is above its foot, at this distance from the middle.</summary>
    float RoofAbove(float x) => (_halfWidth - MathF.Abs(x)) * RoofSteepness;

    /// <summary>A window between two posts. Where the roof comes too close, it is the small one of an attic.</summary>
    /// <param name="y">The beam it stands on, in meters above the foot of the gable.</param>
    void AddGableWindow(float x, float y, float bottom, float z)
    {
        const float toRoof = 0.10f;         // what is left of the wall beside the upper corner
        float width = 0.65f;
        float sill = y + 0.75f;
        float top = MathF.Min(sill + 1.0f, RoofAbove(MathF.Abs(x) + width / 2 + toRoof));
        if (top < sill + 0.7f)
        {
            width = 0.42f;
            sill = y + 0.38f;
            top = MathF.Min(sill + 0.8f, RoofAbove(MathF.Abs(x) + width / 2 + toRoof));
        }
        AddWindow(x, bottom + sill, width, top - sill, z);
        float toPost = width / 2 + 0.275f;
        AddPost(x - toPost, y + 0.2f, y + 1.9f, bottom, z);
        AddPost(x + toPost, y + 0.2f, y + 1.9f, bottom, z);
    }

    /// <summary>An upright beam. If it reaches the roof, it is cut off at the slant of the roof.</summary>
    void AddPost(float x, float from, float to, float bottom, float z)
    {
        const float halfWidth = 0.10f;
        float left = x - halfWidth;
        float right = x + halfWidth;
        float leftTop = MathF.Max(MathF.Min(to, RoofAbove(left)), from);
        float rightTop = MathF.Max(MathF.Min(to, RoofAbove(right)), from);
        _mesh.Quad(new(left, bottom + from, z), new(right, bottom + from, z), new(right, bottom + rightTop, z),
            new(left, bottom + leftTop, z), _timber);
    }

    /// <summary>A thick white edge along the gable, seen from the front, and a line on every ledge.</summary>
    void AddSnow()
    {
        const float thickness = 0.42f;      // measured upward, on a steep roof
        float bottom = GroundFloor + _floors * Floor;
        float z = Front(_floors) + 0.27f;
        var peak = new Vector3(0, bottom + _halfWidth * RoofSteepness + 0.25f, z);
        var up = new Vector3(0, thickness, 0);
        foreach (int side in new[] { -1, 1 })
        {
            var eaves = new Vector3(side * (_halfWidth + 0.35f), bottom - 0.35f * RoofSteepness, z);
            _mesh.Quad(eaves, peak, peak + up, eaves + up * 0.6f, Snow * 1.1f);
        }
        for (int floor = 0; floor <= _floors; floor++)
        {
            float ledge = GroundFloor + floor * Floor + 0.24f;
            _mesh.Box(new(0, ledge, Front(floor) + 0.07f), new(_halfWidth * 2, 0.07f, 0.16f), Snow);
        }
    }
}
