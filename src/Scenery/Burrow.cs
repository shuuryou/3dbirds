using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The front door of a puffin: a hole in a grassy bank, with bare earth around it from all the coming and going. Nobody
/// digs into the terrain, which is a height for every place and can have no caves. The bank is built on top of it
/// instead: a brow of turf that begins at the hole and runs out into the meadow behind, with a short tunnel below.
/// </summary>
public sealed class Burrow
{
    /// <summary>How far the tunnel goes in before it is pitch-dark, in meters.</summary>
    public const float Depth = 0.55f;

    const int Pieces = 14;                  // of the arch
    const float Front = 0.12f;              // the hole is a little in front of the threshold
    const float RimWidth = 1.12f;           // the bare edge around the hole, as a share of its size

    static readonly Vector3 Dark = Hex(0x0C0A09);
    static readonly Vector3 Earth = Hex(0x5A4030);
    static readonly Vector3 DryEarth = Hex(0x86664A);

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly Vector3 _threshold;
    readonly Matrix4x4 _turn;
    readonly float _size;

    Burrow(Stage stage, Vector3 threshold, float yaw, float size)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _threshold = threshold;
        _turn = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(threshold);
        _size = size;
    }

    /// <param name="threshold">
    /// The middle of the doorstep, on the ground. The ground should stay level for a meter behind it, or it would show
    /// inside the tunnel.
    /// </param>
    /// <param name="yaw">Degrees; 0 looks at the viewer.</param>
    /// <param name="size">Width of the hole in meters.</param>
    /// <param name="turf">The color of the meadow at (x, z), so that the bank does not stand out from it.</param>
    public static void Add(Stage stage, Vector3 threshold, float yaw, float size, Func<float, float, Vector3> turf)
    {
        var burrow = new Burrow(stage, threshold, yaw, size);
        burrow.DigTunnel(turf);
        burrow.AddRim();
        burrow.RaiseBank(turf);
        burrow.GrowFringe(turf);
        burrow.ScatterEarth();
    }

    /// <summary>
    /// From the burrow's own directions to the world: right and forward as seen from the hole, and up from the ground
    /// at that place. So everything follows the slope.
    /// </summary>
    Vector3 Place(float right, float forward, float up)
    {
        var flat = Vector3.Transform(new Vector3(right, 0, forward), _turn);
        return _stage.OnGround(flat.X, flat.Z) + new Vector3(0, up, 0);
    }

    /// <summary>
    /// The outline of the hole, flat below and round above, and as crooked as anything that was dug with a bill and
    /// two feet.
    /// </summary>
    /// <param name="angle">0 at the right foot of the arch, half a turn at the left one.</param>
    /// <param name="wider">1 is the hole itself.</param>
    /// <returns>How far to the right, and how far up.</returns>
    Vector2 Arch(float angle, float wider)
    {
        const float heightOfWidth = 0.80f;
        float crooked = (0.90f + 0.20f * Noise(angle * 3.1f, _threshold.X)) * wider;
        return new Vector2(
            MathF.Cos(angle) * _size / 2 * crooked,
            MathF.Max(MathF.Sin(angle), 0) * _size * heightOfWidth * crooked);
    }

    static float AngleAt(int piece) => piece * MathF.PI / Pieces;

    void DigTunnel(Func<float, float, Vector3> turf)
    {
        const float narrowerInside = 0.85f;
        Vector3 Wall(float u, float inward)
        {
            var arch = Arch(u * MathF.PI, float.Lerp(1, narrowerInside, inward));
            return Place(arch.X, Front - inward * (Depth + Front), arch.Y);
        }
        _mesh.AddSurface(Pieces, 4, Wall, (_, inward, _) => Mix(Earth, Dark, SmoothStep(0, 0.7f, inward)));

        // The darkness at the end, as a fan of triangles.
        for (int i = 0; i < Pieces; i++)
            _mesh.Tri(Place(0, -Depth, 0), Wall(i / (float)Pieces, 1), Wall((i + 1f) / Pieces, 1), Dark);

        // A floor of trodden earth, which comes out of the hole and gets lost in the grass.
        const float doorstep = 0.55f;
        // Inside, where nobody can tell, it lies a little higher, to be safe from the coarse tiles of the terrain.
        float Lift(float v) => float.Lerp(0.07f, 0.025f, SmoothStep(-0.2f, Front, Forward(v)));
        float Forward(float v) => float.Lerp(-Depth, Front + doorstep, v);
        _mesh.AddSurface(8, 10,
            (u, v) => Place((u - 0.5f) * _size * 1.1f, Forward(v), Lift(v)),
            (u, v, _) =>
            {
                var place = Place((u - 0.5f) * _size * 1.1f, Forward(v), 0);
                float outside = SmoothStep(Front, Front + doorstep, Forward(v));
                float toTheSide = MathF.Abs(u - 0.5f) * 2;
                float isGrass = SmoothStep(0.5f, 1, outside + toTheSide * toTheSide * SmoothStep(0, 0.2f, outside));
                var earth = Mix(Dark, Mix(Earth, DryEarth, 0.5f), SmoothStep(-0.35f, Front, Forward(v)));
                return Mix(earth, turf(place.X, place.Z), isGrass);
            });
    }

    /// <summary>The cut edge of the turf around the hole, where the soil shows.</summary>
    void AddRim()
    {
        Vector3 Edge(int piece, float wider)
        {
            var arch = Arch(AngleAt(piece), wider);
            return Place(arch.X, Front, arch.Y);
        }
        for (int i = 0; i < Pieces; i++)
        {
            var shade = Mix(Earth, DryEarth, _stage.Rng.NextSingle());
            _mesh.Quad(Edge(i, 1), Edge(i + 1, 1), Edge(i + 1, RimWidth), Edge(i, RimWidth), Mix(Dark, shade, 0.5f));
        }
    }

    /// <summary>
    /// The brow of turf. It starts as the arch, stays level for a moment and then sinks into the meadow on all sides
    /// but the front.
    /// </summary>
    /// <param name="outward">0 at the edge of the hole, 1 where the bank has gone back into the ground.</param>
    Vector3 Brow(float angle, float outward)
    {
        var arch = Arch(angle, RimWidth);
        float right = float.Lerp(arch.X, MathF.Cos(angle) * _size * 2.2f, outward);
        float forward = float.Lerp(Front, -MathF.Sin(angle) * _size * 2.6f, outward);
        float height = MathF.Pow(1 - SmoothStep(0, 1, outward), 1.6f);
        // Its far edge goes below the ground, so that no gap can show.
        float sunk = 0.09f * SmoothStep(0.3f, 1, outward);
        return Place(right, forward, arch.Y * height + 0.03f - sunk);
    }

    void RaiseBank(Func<float, float, Vector3> turf)
    {
        Vector3 Point(float u, float v) => Brow((1 - u) * MathF.PI, 1 - v);
        _mesh.AddSurface(columns: 24, rows: 10, Point, (u, v, _) =>
        {
            var place = Point(u, v);
            return turf(place.X, place.Z);
        });
    }

    /// <summary>Long grass hangs over the entrance; nobody ever stands on that spot.</summary>
    void GrowFringe(Func<float, float, Vector3> turf)
    {
        for (int i = 0; i < Pieces * 5; i++)
        {
            float outward = 0.35f * _stage.Rng.NextSingle();
            var foot = Brow(AngleAt(i % (Pieces + 1)), outward);
            Turf.AddTuft(_stage, foot, blades: 7, _size * 0.34f, turf(foot.X, foot.Z));
        }
    }

    /// <summary>What came out of the hole lies in front of it.</summary>
    void ScatterEarth()
    {
        for (int i = 0; i < 14; i++)
        {
            float x = _threshold.X + _stage.Between(-0.6f, 0.6f) * _size;
            float z = _threshold.Z + _stage.Between(0.2f, 1.3f) * _size;
            float radius = _stage.Between(0.04f, 0.11f);
            _stage.Solid.Blob(_stage.OnGround(x, z), new(radius, radius * 0.6f, radius), detail: 0, lumpiness: 0.2f, i,
                _ => Mix(Earth, DryEarth, _stage.Rng.NextSingle()));
        }
    }
}
