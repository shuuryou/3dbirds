using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Tea;

/// <summary>
/// A tray with a clean white cloth, a pot, milk, sugar, and one full cup. All places are seen from the middle of the
/// tray, and +Z is the way the carrier walks. One unit is <see cref="Scale"/> meters.
/// </summary>
sealed class TeaService : IDisposable
{
    /// <summary>Meters per unit: a tray that fits on a tortoise.</summary>
    public const float Scale = 0.57f;

    const float HalfWidth = 0.46f;          // of the tray
    const float HalfLength = 0.64f;
    const float CupRadius = 0.150f;
    const float TeaLevel = 0.150f;
    const float SaucerRadius = 0.235f;
    const float LumpSize = 0.075f;
    const float PotScale = 0.108f;

    static readonly Vector3 Silver = Hex(0xB9C0C6);
    static readonly Vector3 China = Hex(0xF7F6F1);
    static readonly Vector3 Blue = Hex(0x3F6FB4);
    static readonly Vector3 Tea = Hex(0x8A4A1C);
    static readonly Vector3 Linen = Hex(0xF4F2EA);

    /// <summary>Where the parakeet sits down: on the front rim, with its back to the driver.</summary>
    public static readonly Vector3 FrontRim = new(0, 0.055f, HalfLength - 0.02f);
    public static readonly Vector3 SugarBowl = new(-0.22f, 0, 0.36f);

    static readonly Vector3 CupPlace = new(0, 0, 0.16f);

    /// <summary>On the cloth where it hangs down, on the side that we see.</summary>
    static readonly Vector2 BlotOnCloth = new(0.465f, 0.735f);

    readonly FlexibleMesh _tray = new();
    readonly FlexibleMesh _cloth = new();
    readonly FlexibleMesh _pot = new();
    readonly FlexibleMesh _cup = new();
    readonly FlexibleMesh _sugar = new();
    readonly FlexibleMesh _lump = new();
    float _slosh;                           // radians: how much the tea is out of level
    float _sloshSpeed;
    float _blot;                            // 0 is a clean cloth, 1 is not

    /// <summary>How far the cup has slid forward from where it was put, in units of the tray.</summary>
    public float CupShift { get; set; }

    /// <summary>Radians: how far the cup hangs over an edge.</summary>
    public float CupTilt { get; set; }

    public bool IsSpoiled => _blot > 0;

    public TeaService()
    {
        _tray.Reshape(BuildTray);
        _cloth.Reshape(BuildCloth);
        _cup.Reshape(BuildCup);
        _sugar.Reshape(BuildSugarAndMilk);
        _lump.Reshape(mesh => mesh.Box(Vector3.Zero, new(LumpSize), China));
        // Mr Newell's teapot, for once with tea in it.
        _pot.Reshape(mesh => Copy(Teapot.Build(), mesh));
    }

    static void Copy(MeshBuilder from, MeshBuilder to)
    {
        for (int i = 0; i < from.VertexCount; i++)
            to.Raw(from.Positions[i], from.Normals[i], from.Colors[i], from.Extras[i]);
    }

    /// <summary>The surface of the tea.</summary>
    public Vector3 Surface => CupPlace + new Vector3(0, TeaLevel + 0.02f, CupShift);

    public static Vector3 BlotPlace => ClothAt(BlotOnCloth.X, BlotOnCloth.Y);

    // ---- What happens to the tea --------------------------------------------------------------------------

    /// <summary>
    /// Tea in a cup is a pendulum. It wants to be level, always goes too far, and calms down slowly. That is a spring
    /// with a brake, and three lines are enough for it.
    /// </summary>
    /// <param name="push">Radians per second, per second: how the cup is being moved about.</param>
    public void Update(float push, float dt)
    {
        const float stiffness = 130;
        const float brake = 2.2f;
        _sloshSpeed += (push - stiffness * _slosh - brake * _sloshSpeed) * dt;
        _slosh = Math.Clamp(_slosh + _sloshSpeed * dt, -0.32f, 0.32f);
        if (_blot > 0) _blot = MathF.Min(1, _blot + dt * 0.8f);
    }

    /// <summary>Something fell into it.</summary>
    public void Plop() => _sloshSpeed += 3.2f;

    /// <summary>One drop, on a white cloth.</summary>
    public void Spoil() => _blot = 0.01f;

    // ---- Shapes -------------------------------------------------------------------------------------------

    static Vector3 OnOval(float angle, float widen, float y) =>
        new(MathF.Cos(angle) * (HalfWidth + widen), y, MathF.Sin(angle) * (HalfLength + widen));

    static void BuildTray(MeshBuilder mesh)
    {
        const int pieces = 40;
        for (int i = 0; i < pieces; i++)
        {
            float angle = i * MathF.Tau / pieces;
            float next = (i + 1) * MathF.Tau / pieces;
            mesh.Tri(Vector3.Zero, OnOval(angle, 0, 0), OnOval(next, 0, 0), Silver);
            mesh.Quad(OnOval(angle, 0, 0), OnOval(next, 0, 0), OnOval(next, 0.035f, 0.05f),
                OnOval(angle, 0.035f, 0.05f), Silver * 1.1f);
            mesh.Tube(OnOval(angle, 0.035f, 0.05f), OnOval(next, 0.035f, 0.05f), 0.014f, 0.014f, 5, Silver,
                caps: false);
        }
    }

    /// <param name="u">Around, from 0 to 1.</param>
    /// <param name="v">0 is the middle; from 0.62 on it hangs down.</param>
    static Vector3 ClothAt(float u, float v)
    {
        const float edge = 0.62f;
        float angle = u * MathF.Tau;
        float flat = MathF.Min(v / edge, 1);
        float hanging = MathF.Max(v - edge, 0) / (1 - edge);
        float fold = 0.028f * MathF.Sin(angle * 11) * hanging;
        float scallop = 1 - 0.13f * MathF.Abs(MathF.Sin(angle * 11));
        float widen = 0.07f * flat + 0.05f * MathF.Sqrt(hanging) + fold;
        var rim = OnOval(angle, widen, 0);
        // The shell falls away toward its edge, and the cloth follows it.
        return new Vector3(rim.X * flat, -0.012f - 0.045f * flat * flat - 0.21f * hanging * scallop, rim.Z * flat);
    }

    static void BuildCloth(MeshBuilder mesh) => mesh.AddSurface(88, 14, (u, v) => ClothAt(-u, v), (_, v, _) =>
        v > 0.93f ? Mix(Linen, Blue, 0.35f) : Linen);

    /// <summary>A pot, a cup, a bowl: an outline that is turned about an axis.</summary>
    static void Turn(MeshBuilder mesh, Vector3 foot, Vector2[] outline, Func<float, Vector3> color)
    {
        mesh.AddSurface(24, (outline.Length - 1) * 3, (u, v) =>
        {
            var place = PointOnCurve(outline, point => new Vector3(point, 0), (1 - v) * (outline.Length - 1));
            return foot + OnCircle(-u * MathF.Tau, place.X, place.Y);
        }, (_, v, _) => color(1 - v));
    }

    static void BuildCup(MeshBuilder mesh)
    {
        Turn(mesh, Vector3.Zero, [new(0.05f, 0.012f), new(0.12f, 0.012f), new(SaucerRadius, 0.045f)],
            up => up > 0.86f ? Blue : China);
        Turn(mesh, new(0, 0.02f, 0),
            [new(0.075f, 0), new(0.115f, 0.045f), new(0.138f, 0.10f), new(CupRadius + 0.006f, 0.165f)],
            up => up is > 0.80f and < 0.95f ? Blue : China);
        mesh.Hose([new(0.135f, 0.14f, 0), new(0.215f, 0.14f, 0), new(0.21f, 0.08f, 0), new(0.125f, 0.07f, 0)],
            [0.014f, 0.014f, 0.014f, 0.014f], sides: 6, China);
    }

    static void BuildSugarAndMilk(MeshBuilder mesh)
    {
        Turn(mesh, SugarBowl, [new(0.055f, 0), new(0.095f, 0.04f), new(0.105f, 0.10f)],
            up => up > 0.85f ? Blue : China);
        for (int i = 0; i < 5; i++)
        {
            var place = SugarBowl + OnCircle(i * 2.4f, i == 0 ? 0 : 0.045f, 0.10f + 0.02f * (i % 2));
            mesh.At(Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(place), () =>
                mesh.Box(Vector3.Zero, new(LumpSize * 0.8f), Vector3.One));
        }
        var jug = new Vector3(0.27f, 0, 0.02f);
        Turn(mesh, jug, [new(0.06f, 0), new(0.095f, 0.06f), new(0.065f, 0.15f), new(0.085f, 0.21f)],
            up => up > 0.88f ? Blue : China);
    }

    // ---- On stage -----------------------------------------------------------------------------------------

    /// <param name="tray">From the tray to the world, <see cref="Scale"/> included.</param>
    public void Draw(Renderer renderer, Matrix4x4 tray)
    {
        _cloth.Draw(renderer, tray);
        _tray.Draw(renderer, tray, SurfaceKind.Glossy);
        // The famous pot points along X; here the spout looks ahead.
        var pot = Matrix4x4.CreateScale(PotScale) * Matrix4x4.CreateRotationY(-MathF.PI / 2 - 0.5f)
            * Matrix4x4.CreateTranslation(0, 0.005f, -0.27f) * tray;
        _pot.Draw(renderer, pot, SurfaceKind.Glossy, new Vector4(Hex(0x5B8FC0), 1));
        _sugar.Draw(renderer, tray, SurfaceKind.Glossy);

        var cup = Matrix4x4.CreateRotationX(CupTilt)
            * Matrix4x4.CreateTranslation(CupPlace + new Vector3(0, 0, CupShift)) * tray;
        _cup.Draw(renderer, cup, SurfaceKind.Glossy);
        var tea = Matrix4x4.CreateScale(CupRadius * 0.94f, 0.006f, CupRadius * 0.94f)
            * Matrix4x4.CreateRotationX(_slosh)
            * Matrix4x4.CreateTranslation(0, TeaLevel, 0);
        renderer.DrawBall(tea * cup, new Vector4(Tea, 1), SurfaceKind.Glossy);
        if (_blot > 0) DrawBlot(renderer, tray);
    }

    /// <summary>It lands small, and then it spreads. They always do.</summary>
    void DrawBlot(Renderer renderer, Matrix4x4 tray)
    {
        float size = 0.035f + 0.045f * SmoothStep(0, 1, _blot);
        var stain = Mix(Hex(0x7A4A26), Linen, 0.10f);
        var flat = Matrix4x4.CreateScale(0.020f, size, size * 1.15f) * Matrix4x4.CreateTranslation(BlotPlace);
        renderer.DrawBall(flat * tray, new Vector4(stain, 1));
        float run = 0.075f * SmoothStep(0.4f, 1, _blot);
        var drip = Matrix4x4.CreateScale(0.018f, run, 0.013f)
            * Matrix4x4.CreateTranslation(BlotPlace - new Vector3(0, run * 0.8f, 0));
        renderer.DrawBall(drip * tray, new Vector4(stain, 1));
    }

    public void DrawLump(Renderer renderer, Vector3 place, float turn)
    {
        var tumble = Matrix4x4.CreateFromYawPitchRoll(turn, turn * 0.7f, 0.3f);
        _lump.Draw(renderer, Matrix4x4.CreateScale(Scale) * tumble * Matrix4x4.CreateTranslation(place));
    }

    public static void DrawDrop(Renderer renderer, Vector3 place, Vector3 velocity, float radius)
    {
        // A falling drop is not pear-shaped, but it is stretched a little along its way.
        var way = Vector3.Normalize(velocity + new Vector3(0, 1e-3f, 0));
        renderer.DrawRod(place - way * radius * 1.3f, place + way * radius * 1.3f, radius * 0.55f, Tea);
        renderer.DrawBall(Matrix4x4.CreateScale(radius) * Matrix4x4.CreateTranslation(place), new Vector4(Tea, 1),
            SurfaceKind.Glossy);
    }

    public void Dispose()
    {
        foreach (var mesh in new[] { _tray, _cloth, _pot, _cup, _sugar, _lump })
            mesh.Dispose();
    }
}
