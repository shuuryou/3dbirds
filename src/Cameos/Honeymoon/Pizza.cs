using System.Numerics;
using Birds3D.Engine;
using Raylib_cs;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.Honeymoon;

/// <summary>
/// The wedding breakfast, cut into eight. One mesh of one slice is enough: a pizza is the same slice eight times, each
/// turned a little further.
/// </summary>
sealed class Pizza : IDisposable
{
    public const int Slices = 8;
    const float Radius = 0.46f;             // meters. It is a large one.
    const float SliceAngle = MathF.Tau / Slices;

    Mesh? _slice;
    Mesh? _tray;

    /// <summary>Where a slice lies as long as nobody has taken it.</summary>
    public static Matrix4x4 InTray(int slice) => Matrix4x4.CreateRotationY(slice * SliceAngle);

    /// <param name="size">1 is whole; it gets smaller while somebody eats it.</param>
    public void DrawSlice(Renderer renderer, Matrix4x4 place, float size = 1) =>
        renderer.Draw(_slice ??= BuildSlice().Upload(), Matrix4x4.CreateScale(size) * place);

    public void DrawTray(Renderer renderer, Matrix4x4 place) =>
        renderer.Draw(_tray ??= BuildTray().Upload(), place);

    /// <summary>The point is at the origin and the crust toward +Z.</summary>
    static MeshBuilder BuildSlice()
    {
        const int steps = 4;
        const float half = SliceAngle / 2 * 0.94f;
        var mesh = new MeshBuilder();
        var cheese = Hex(0xF2C24E);
        var crust = Hex(0xC98840);
        Vector3 OnArc(float share, float radius, float y)
        {
            float angle = float.Lerp(-half, half, share);
            return new Vector3(MathF.Sin(angle) * radius, y, MathF.Cos(angle) * radius);
        }

        for (int i = 0; i < steps; i++)
        {
            float from = i / (float)steps;
            float to = (i + 1f) / steps;
            mesh.Tri(new(0, 0.035f, 0), OnArc(from, Radius * 0.88f, 0.035f), OnArc(to, Radius * 0.88f, 0.035f), cheese);
            mesh.Tri(default, OnArc(from, Radius * 0.88f, 0), OnArc(to, Radius * 0.88f, 0), crust * 0.9f);
            mesh.Tube(OnArc(from, Radius * 0.93f, 0.035f), OnArc(to, Radius * 0.93f, 0.035f), 0.052f, 0.052f, 6, crust);
        }
        foreach (int side in new[] { 0, 1 })                    // the cut
        {
            mesh.Quad(default, OnArc(side, Radius * 0.88f, 0), OnArc(side, Radius * 0.88f, 0.035f), new(0, 0.035f, 0),
                Hex(0xD8573A));
        }
        foreach (var (share, radius) in new[] { (0.30f, 0.66f), (0.72f, 0.48f), (0.5f, 0.28f) })
        {
            var salami = OnArc(share, radius * Radius, 0.035f);
            mesh.Tube(salami, salami + new Vector3(0, 0.014f, 0), 0.058f, 0.055f, 8, Hex(0xBE3428));
        }
        var leaf = OnArc(0.35f, 0.42f * Radius, 0.055f);
        mesh.Quad(leaf, leaf + new Vector3(0.04f, 0.01f, 0.03f), leaf + new Vector3(0.02f, 0, 0.09f),
            leaf + new Vector3(-0.03f, 0.01f, 0.04f), Hex(0x3F8A3C));
        return mesh;
    }

    static MeshBuilder BuildTray()
    {
        var mesh = new MeshBuilder();
        mesh.Tube(new(0, -0.03f, 0), new(0, -0.005f, 0), Radius * 1.08f, Radius * 1.12f, 24, Hex(0xB9BEC4));
        return mesh;
    }

    public void Dispose()
    {
        if (_slice is { } slice) Raylib.UnloadMesh(slice);
        if (_tray is { } tray) Raylib.UnloadMesh(tray);
        _slice = _tray = null;
    }
}
