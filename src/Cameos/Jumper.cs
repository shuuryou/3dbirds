using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// An Icelandic jumper, stitch by stitch: every stitch is one small square, and its color comes from a knitting chart
/// such as knitters use. This one was knitted from the neck down, in one long thread that goes round and round. So with
/// the right end in your bill it also comes off that way, from the hem up.
/// </summary>
/// <param name="skin">
/// The body it is worn on: the place for a point from 0 (the hem) to 1 (the collar), and an angle in radians around the
/// body, with 0 on its left and a quarter turn on its back.
/// </param>
public sealed class Jumper(Func<float, float, Vector3> skin) : IDisposable
{
    /// <summary>The last rows at the neck are knotted, and hold.</summary>
    const int CollarRows = 6;
    const int Repeats = 7;                  // of the chart, around the body

    public static readonly Vector3 Blue = Hex(0x35496B);
    public static readonly Vector3 White = Hex(0xF1EBDD);
    public static readonly Vector3 Red = Hex(0xB23B2B);
    static readonly Vector3 Gray = Hex(0x93A0AE);

    /// <summary>
    /// From the collar at the top to the hem at the bottom, eight stitches that repeat all the way around.
    /// A dot is the blue wool, w is white, r is red and g is gray.
    /// </summary>
    static readonly string[] Chart =
    [
        "r.r.r.r.",         // the collar
        "r.r.r.r.",
        "r.r.r.r.",
        "wwwwwwww",
        "wrwwwrww",
        "wwwwwwww",
        "........",         // and what hangs from it
        "g...g...",
        "gg.ggg.g",
        "wgwwwgww",
        "wwwwwwww",
        "wwwrwwww",         // the diamonds
        "wwrrrwww",
        "wrrwrrww",
        "rrwwwrrw",
        "wrrwrrww",
        "wwrrrwww",
        "wwwrwwww",
        "wwwwwwww",
        ".w...w..",
        "..w.w.w.",
        "...w...w",
        "........",
        "g...g...",
        "........",
        "..g...g.",
        "........",
        "g...g...",
        "........",
        "wwwwwwww",
        "wrwwwrww",
        "rrrwrrrw",
        "wrwwwrww",
        "wwwwwwww",
        "........",
        "r.r.r.r.",         // the hem, in ribs
        "r.r.r.r.",
        "r.r.r.r.",
    ];

    static readonly int Rows = Chart.Length;
    static readonly int Stitches = Chart[0].Length * Repeats;

    /// <summary>How many rows can come off before the thread meets the knot.</summary>
    public static readonly float LooseRows = Rows - CollarRows;

    readonly FlexibleMesh _mesh = new();

    /// <summary>In rows, counted from the hem. 3.25 is three rows and a quarter of the way around the fourth.</summary>
    public float Unraveled { get; set; }

    static Vector3 Wool(int row, int stitch) => Chart[Rows - 1 - row][stitch % Chart[0].Length] switch
    {
        'w' => White,
        'r' => Red,
        'g' => Gray,
        _ => Blue,
    };

    /// <summary>The color of the thread that came out when this many rows were gone.</summary>
    public static Vector3 WoolAt(float unraveled)
    {
        float place = Math.Clamp(unraveled, 0, Rows - 0.001f);
        int row = (int)place;
        return Wool(row, (int)((place - row) * Stitches));
    }

    /// <summary>Where the thread leaves the jumper, and the angle around the body at which it does.</summary>
    public (Vector3 Place, float Angle) LooseEnd
    {
        get
        {
            float angle = Unraveled % 1 * MathF.Tau;
            return (skin(Unraveled / Rows, angle), angle);
        }
    }

    /// <summary>
    /// A stitch that is gone stays in the mesh, folded up to nothing against the ones that are left: a flexible mesh
    /// must keep its number of triangles.
    /// </summary>
    public void Reshape() => _mesh.Reshape(mesh =>
    {
        int wholeRows = (int)Unraveled;
        float started = Unraveled - wholeRows;                 // share of the next row that is gone already

        Vector3 Corner(int row, int stitch, bool isGoneHere)
        {
            float lowest = wholeRows + (isGoneHere ? 1 : 0);
            return skin(MathF.Max(row, lowest) / Rows, stitch * MathF.Tau / Stitches);
        }

        for (int stitch = 0; stitch < Stitches; stitch++)
        {
            bool isGone = (stitch + 0.5f) / Stitches < started;
            var from = Corner(0, stitch, isGone);
            var to = Corner(0, stitch + 1, isGone);
            for (int row = 0; row < Rows; row++)
            {
                var nextFrom = Corner(row + 1, stitch, isGone);
                var nextTo = Corner(row + 1, stitch + 1, isGone);
                AddStitch(mesh, from, to, nextFrom, nextTo, Wool(row, stitch));
                (from, to) = (nextFrom, nextTo);
            }
        }
    });

    /// <summary>
    /// Seen from close by a stitch is a little V. Two triangles, one a shade darker than the other, are enough of a V.
    /// </summary>
    static void AddStitch(MeshBuilder mesh, Vector3 from, Vector3 to, Vector3 nextFrom, Vector3 nextTo, Vector3 color)
    {
        var across = Vector3.Cross(to - from, nextFrom - from);
        // A stitch that is folded up has no direction, and nobody will see it either.
        var normal = across.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(across);
        void Add(Vector3 corner, Vector3 shade) =>
            mesh.Raw(mesh.ToWorld(corner), mesh.ToWorldNormal(normal), shade, default);

        Add(from, color * 0.86f);
        Add(to, color * 0.86f);
        Add(nextFrom, color * 0.86f);
        Add(to, color);
        Add(nextTo, color);
        Add(nextFrom, color);
    }

    public void Draw(Renderer renderer, Matrix4x4 place) => _mesh.Draw(renderer, place);

    public void Dispose() => _mesh.Dispose();
}
