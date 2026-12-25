using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A bare branching tree: birch in winter, larch, old orchard. It grows by recursion: a limb is a few tapering tubes
/// that sprout thinner limbs, which do the same, until they are twigs.
/// </summary>
public sealed class BareTree
{
    const int DeepestLimb = 4;              // 0 is the trunk, 4 the last twigs
    const float ThinnestTwig = 0.011f;      // meters; anything thinner flickers on screen

    static readonly Vector3 BirchWhite = Hex(0xE4E0D8);
    static readonly Vector3 SnowColor = Hex(0xF2F6FC);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly Vector3 _foot;
    readonly float _height;
    readonly Vector3 _bark;
    readonly List<Perch>? _perches;
    readonly bool _birch;
    readonly float _snow;

    BareTree(Stage stage, Vector3 foot, float height, Vector3 bark, List<Perch>? perches, bool birch, float snow)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _foot = foot;
        _height = height;
        _bark = bark;
        _perches = perches;
        _birch = birch;
        _snow = snow;
    }

    /// <param name="birch">White bark with dark scars on the trunk and main limbs.</param>
    /// <param name="snow">Chance that a branch carries snow, 0..1.</param>
    public static void Add(Stage stage, Vector3 at, float height, Vector3 bark, List<Perch>? perches,
        bool birch = false, float snow = 0)
    {
        new BareTree(stage, at, height, bark, perches, birch, snow).Grow();
    }

    void Grow()
    {
        var almostUp = new Vector3(_stage.Between(-0.06f, 0.06f), 1, _stage.Between(-0.06f, 0.06f));
        var root = _foot + new Vector3(0, -0.2f, 0);
        GrowLimb(root, Vector3.Normalize(almostUp), _height * 0.72f, _height * 0.019f + 0.03f, depth: 0);
        _mesh.Sway = 0;
    }

    void GrowLimb(Vector3 start, Vector3 direction, float length, float radius, int depth)
    {
        bool isTrunk = depth == 0;
        int segments = isTrunk ? 5 : 2;
        for (int i = 0; i < segments; i++)
        {
            var end = start + direction * (length / segments);
            float endRadius = radius * (isTrunk ? 0.86f : 0.75f);
            AddSegment(start, end, radius, endRadius, depth);

            bool liesFlatEnough = depth is 1 or 2 && direction.Y < 0.85f;
            if (_snow > 0 && liesFlatEnough && _stage.Rng.NextSingle() < _snow)
                AddSnow(start, end, radius, endRadius);

            bool isLast = i == segments - 1;
            if (depth >= 1 && (isLast || depth == 1)) AddPerch(end, endRadius);

            start = end;
            radius = endRadius;
            direction = Bend(direction);
            if (isTrunk && i >= 1)
            {
                for (int k = 0; k < 2; k++)
                {
                    float sideLength = length * _stage.Between(0.34f, 0.5f) * (1.15f - i * 0.12f);
                    Sprout(start, direction, sideLength, radius * 0.55f, depth: 1);
                }
            }
        }
        ForkAtEnd(start, direction, length, radius, depth);
    }

    void ForkAtEnd(Vector3 end, Vector3 direction, float length, float radius, int depth)
    {
        if (depth >= DeepestLimb) return;
        if (depth == 0)
        {
            for (int k = 0; k < 3; k++)
                Sprout(end, direction, length * 0.3f, radius * 0.8f, depth: 1);
            return;
        }
        int forks = depth == 1 ? 3 : 2;
        for (int k = 0; k < forks; k++)
            Sprout(end, direction, length * _stage.Between(0.55f, 0.75f), radius * 0.8f, depth + 1);
    }

    /// <summary>Starts a thinner limb that leans away from its parent in a random direction.</summary>
    void Sprout(Vector3 from, Vector3 parentDirection, float length, float radius, int depth)
    {
        var sideways = OnCircle(_stage.Between(0, MathF.Tau), 1);
        var direction = parentDirection * 0.75f + sideways * _stage.Between(0.45f, 0.8f) + new Vector3(0, 0.25f, 0);
        GrowLimb(from, Vector3.Normalize(direction), length, MathF.Max(radius, ThinnestTwig), depth);
    }

    /// <summary>No limb is straight: after each segment it turns a little, more often up than down.</summary>
    Vector3 Bend(Vector3 direction)
    {
        var nudge = new Vector3(_stage.Between(-1, 1), _stage.Between(-0.2f, 0.7f), _stage.Between(-1, 1));
        return Vector3.Normalize(direction + nudge * 0.13f);
    }

    void AddSegment(Vector3 start, Vector3 end, float radius, float endRadius, int depth)
    {
        var color = _birch && depth < 2
            ? BirchWhite.Jitter(_stage.Rng, 0.05f)
            : _bark.Jitter(_stage.Rng, 0.12f);
        int sides = depth switch { 0 => 7, 1 => 4, _ => 3 };
        _mesh.Sway = depth * 0.22f;
        _mesh.Tube(start, end, radius, endRadius, sides, color, caps: false);
        if (_birch && depth == 0) AddScars(start, end, radius, endRadius, sides);
    }

    void AddScars(Vector3 start, Vector3 end, float radius, float endRadius, int sides)
    {
        for (int i = 0; i < 7; i++)
        {
            float along = _stage.Rng.NextSingle();
            float angle = _stage.Between(0, MathF.Tau);
            float height = _stage.Between(0.03f, 0.08f);
            BirchBark.AddScar(_mesh, start, end, radius, endRadius, sides, along, angle, height);
        }
    }

    void AddSnow(Vector3 start, Vector3 end, float radius, float endRadius)
    {
        var onTopOfStart = start + new Vector3(0, radius * 0.8f, 0);
        var onTopOfEnd = end + new Vector3(0, endRadius * 0.8f, 0);
        _mesh.Tube(onTopOfStart, onTopOfEnd, radius * 0.75f, endRadius * 0.75f, 3, SnowColor, caps: false);
    }

    void AddPerch(Vector3 branch, float radius)
    {
        if (_perches == null || branch.Y <= _foot.Y + _height * 0.3f) return;
        var outward = (branch - _foot) with { Y = 0 } + new Vector3(0, 0.6f, 0);
        _perches.Add(new Perch(branch + new Vector3(0, radius, 0), Vector3.Normalize(outward)));
    }
}
