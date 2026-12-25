using System.Numerics;
using Birds3D.Engine;
using Raylib_cs;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Rain;

/// <summary>
/// Eight curved ribs define the canopy. Linear interpolation between adjacent ribs keeps each panel taut.
/// Coordinates are in meters from the handle base, with +Y along the shaft.
/// </summary>
sealed class Umbrella : IDisposable
{
    public const int Ribs = 8;
    public const float Radius = 1.15f;      // from the stick to the tip of a rib
    public const float RimHeight = 1.02f;
    const float DomeHeight = 0.50f;         // from the rim to the crown
    const float Crown = RimHeight + DomeHeight;
    const float Spread = 1.12f;             // radians: a rib is this much of a circle, seen from the side
    const float HemRise = 0.10f;            // between two ribs the cloth is shorter, as a share of its length
    const float TipLength = 0.045f;         // how far a rib sticks out of the cloth
    const int BentRib = 3;

    // The grid of every panel
    const int Columns = 8;
    const int Rows = 10;

    static readonly Vector3 Yellow = Hex(0xF6B21A);
    static readonly Vector3 Patch = Hex(0xB8402C);
    static readonly Vector3 Steel = Hex(0x8D959B);
    static readonly Vector3 Wood = Hex(0x8A4E26);
    static readonly Vector3 Snow = Hex(0xEEF3FC);

    /// <summary>The best view, and the worst place in the rain: on the crown, just in front of the tip.</summary>
    static readonly Vector3 TopSeat = new(0, Crown - 0.02f, 0.25f);

    readonly FlexibleMesh _cloth = new();
    readonly FlexibleMesh _snow = new();
    readonly MeshBuilder _frameShape = BuildFrame();
    Mesh? _frame;
    float _time;

    /// <summary>Where the lowest point of the handle is.</summary>
    public Vector3 Foot { get; set; }

    /// <summary>Radians that it leans over: X to the right, Y toward the viewer.</summary>
    public Vector2 Lean { get; set; }

    /// <summary>Radians that it is turned around its own stick.</summary>
    public float Turn { get; set; }

    /// <summary>How much the wind shakes the cloth: 0 is calm, 1 is a gust.</summary>
    public float Shiver { get; set; } = 0.1f;

    /// <summary>Meters of snow on top.</summary>
    public float SnowDepth { get; set; }

    public Umbrella() => Update(0);

    // ---- Where things are ---------------------------------------------------------------------------------

    /// <summary>From the umbrella to the world: turn it around its stick, tip it over, and put it somewhere.</summary>
    Matrix4x4 Place
    {
        get
        {
            float angle = Lean.Length();
            var tip = Matrix4x4.Identity;
            // To tip over to the right is to turn about an axis that points away from us, and so on all around.
            if (angle > 1e-4f) tip = Matrix4x4.CreateFromAxisAngle(new Vector3(Lean.Y, 0, -Lean.X) / angle, angle);
            return Matrix4x4.CreateRotationY(Turn) * tip * Matrix4x4.CreateTranslation(Foot);
        }
    }

    /// <summary>Where somebody stands on top. It does not turn along with the stick, but it does lean.</summary>
    public Vector3 Top
    {
        get
        {
            var turnBack = Matrix4x4.CreateRotationY(-Turn);
            return Vector3.Transform(Vector3.Transform(TopSeat, turnBack), Place);
        }
    }

    /// <summary>Roughly the middle of it, for whoever looks at it.</summary>
    public Vector3 Middle => Vector3.Transform(new Vector3(0, RimHeight, 0), Place);

    /// <summary>Where the water gathers and lets go.</summary>
    public Vector3 RibTip(int number) => Vector3.Transform(TipOf(number), Place);

    static Vector3 TipOf(int rib)
    {
        var end = OnRib(rib, 1);
        return end + Vector3.Normalize(end - OnRib(rib, 0.94f)) * TipLength;
    }

    // ---- The formula --------------------------------------------------------------------------------------

    /// <param name="along">0 at the crown, 1 at the tip.</param>
    static Vector3 OnRib(int rib, float along)
    {
        float angle = along * Spread;
        float outward = Radius * MathF.Sin(angle) / MathF.Sin(Spread);
        float share = (MathF.Cos(angle) - MathF.Cos(Spread)) / (1 - MathF.Cos(Spread));     // 1 at the crown, 0 below
        float height = RimHeight + DomeHeight * share;
        if (rib % Ribs == BentRib)
        {
            float bend = MathF.Max(along - 0.5f, 0) * 2;
            height += 0.30f * bend * bend;
            outward -= 0.10f * bend * bend;
        }
        return OnCircle(-(rib % Ribs) * MathF.Tau / Ribs, outward, height);
    }

    /// <summary>A point of the cloth between one rib (across = 0) and the next (across = 1).</summary>
    Vector3 OnCloth(int panel, float across, float along)
    {
        float fromRibs = 4 * across * (1 - across);         // 0 on both ribs, 1 halfway
        along *= 1 - HemRise * fromRibs;
        var point = Vector3.Lerp(OnRib(panel, along), OnRib(panel + 1, along), across);
        // The wind can only shake what is not held: more toward the hem, and nothing at the ribs.
        float wave = MathF.Sin(_time * 21 + panel * 1.9f - along * 6) + 0.5f * MathF.Sin(_time * 34 + panel * 4.1f);
        float shake = 0.045f * Shiver * wave * fromRibs * along;
        return point + new Vector3(0, shake, 0);
    }

    public void Update(float dt)
    {
        _time += dt;
        _cloth.Reshape(BuildCloth);
        if (SnowDepth > 0) _snow.Reshape(BuildSnow);
    }

    // ---- Cloth --------------------------------------------------------------------------------------------

    void BuildCloth(MeshBuilder mesh)
    {
        for (int panel = 0; panel < Ribs; panel++)
        {
            // Every panel was cut from another part of the roll, and some have seen more sun than others.
            var color = Yellow * (panel % 2 == 0 ? 1 : 0.90f);
            AddOutside(mesh, panel, color);
            AddLining(mesh, panel, color * 0.94f);
        }
        AddPatch(mesh);
    }

    /// <summary>Each panel is a surface of its own. One for all eight would round off the edges along the ribs.
    /// </summary>
    void AddOutside(MeshBuilder mesh, int panel, Vector3 color)
    {
        mesh.Glow = 0.12f;
        mesh.AddSurface(Columns, Rows, (u, v) => OnCloth(panel, u, v),
            (_, v, _) => v > 0.9f ? color * 0.86f : color);       // a hem
    }

    /// <summary>
    /// A surface only has one bright side. So the inside is a second one that looks the other way, two centimeters
    /// below the first. The cloth is thin: some of the daylight comes through, and that is the glow.
    /// </summary>
    void AddLining(MeshBuilder mesh, int panel, Vector3 color)
    {
        var below = new Vector3(0, -0.020f, 0);
        mesh.Glow = 0.20f;
        mesh.AddSurface(Columns, Rows, (u, v) => OnCloth(panel, 1 - u, v) + below, (_, _, _) => color);
    }

    /// <summary>Red, because that was what was left in the sewing box.</summary>
    void AddPatch(MeshBuilder mesh)
    {
        const int panel = 5;
        var above = new Vector3(0, 0.012f, 0);
        mesh.Glow = 0.12f;
        mesh.AddSurface(3, 3, (u, v) => OnCloth(panel, 0.30f + 0.38f * u, 0.50f + 0.26f * v) + above,
            (_, _, _) => Patch);
    }

    /// <summary>
    /// It begins on the crown and lies thickest there. Further down it is too steep, and it slides off.
    /// </summary>
    void BuildSnow(MeshBuilder mesh)
    {
        const float clearOfCloth = 0.012f;  // meters; at exactly the same height the two would flicker
        float reach = 0.56f * SmoothStep(0, 0.05f, SnowDepth);
        mesh.AddSurface(columns: 32, rows: 8, (u, v) =>
        {
            float around = u * Ribs;
            int panel = Math.Clamp((int)MathF.Floor(around), 0, Ribs - 1);
            var circle = OnCircle(u * MathF.Tau, 2.5f);     // noise from a circle fits together where it closes
            float ragged = reach * (0.86f + 0.28f * Noise(circle.X + 7, circle.Z));
            float thick = SnowDepth * MathF.Sqrt(MathF.Max(1 - MathF.Pow(v, 5), 0));
            return OnCloth(panel, around - panel, v * ragged) + new Vector3(0, thick + clearOfCloth, 0);
        }, (_, _, _) => Snow);
    }

    // ---- Steel and wood -----------------------------------------------------------------------------------

    static MeshBuilder BuildFrame()
    {
        var mesh = new MeshBuilder();
        var runner = new Vector3(0, RimHeight + 0.06f, 0);  // the ring that one pushes up to open it
        mesh.Tube(new(0, 0.40f, 0), new(0, Crown + 0.06f, 0), 0.020f, 0.020f, 8, Steel);
        mesh.Tube(new(0, Crown, 0), new(0, Crown + 0.11f, 0), 0.034f, 0.016f, 8, Wood);
        mesh.Tube(runner, runner + new Vector3(0, 0.07f, 0), 0.036f, 0.036f, 8, Steel * 0.7f);
        for (int rib = 0; rib < Ribs; rib++)
            AddRib(mesh, rib, runner);
        AddHandle(mesh);
        return mesh;
    }

    static void AddRib(MeshBuilder mesh, int rib, Vector3 runner)
    {
        const int pieces = 9;
        var underCloth = new Vector3(0, -0.034f, 0);
        for (int i = 0; i < pieces; i++)
        {
            var from = OnRib(rib, i / (float)pieces) + underCloth;
            var to = OnRib(rib, (i + 1f) / pieces) + underCloth;
            mesh.Tube(from, to, 0.010f, 0.010f, 4, Steel, caps: false);
        }
        mesh.Tube(OnRib(rib, 0.97f), TipOf(rib), 0.012f, 0.012f, 5, Steel);
        mesh.Ball(TipOf(rib), new Vector3(0.022f), detail: 1, Steel);
        mesh.Tube(runner, OnRib(rib, 0.5f) + underCloth, 0.008f, 0.008f, 4, Steel, caps: false);
    }

    /// <summary>A walking stick of a handle, so that one can hang it over an arm, and forget it on a tram.</summary>
    static void AddHandle(MeshBuilder mesh)
    {
        const float bend = 0.10f;           // meters: the radius of the hook
        const float thickness = 0.034f;
        Vector3[] path =
        [
            new(0, 0.46f, 0), new(0, 0.28f, 0), new(0, bend, 0), new(0, 0.029f, bend * 0.29f),
            new(0, 0, bend), new(0, 0.029f, bend * 1.71f), new(0, bend, bend * 2), new(0, 0.17f, bend * 2),
        ];
        mesh.Hose(path, [thickness * 0.8f, thickness, thickness, thickness], sides: 8, Wood);
        mesh.Ball(path[^1], new Vector3(thickness), detail: 1, Wood);
    }

    // ---- On stage -----------------------------------------------------------------------------------------

    public void Draw(Renderer renderer)
    {
        var place = Place;
        renderer.Draw(_frame ??= _frameShape.Upload(), place);
        _cloth.Draw(renderer, place);
        if (SnowDepth > 0) _snow.Draw(renderer, place);
    }

    public void Dispose()
    {
        _cloth.Dispose();
        _snow.Dispose();
        if (_frame is { } frame) Raylib.UnloadMesh(frame);
        _frame = null;
    }
}
