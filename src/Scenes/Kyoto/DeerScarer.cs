using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>
/// Shishi-odoshi: a bamboo tube on a pivot, open in front, slowly filled by a spout. When it is full it is heavy in
/// front, tips over, loses its water, and falls back on a stone: tock. It was meant to scare deer. No deer has ever
/// been seen here, so it works.
/// <para>
/// All that moves here follows from the time alone: the time gives the angle of the tube, and the angle tells the water
/// where to go. See <see cref="ScarerWater"/> for the water.
/// </para>
/// </summary>
static class DeerScarer
{
    // One round, in seconds.
    public const float Period = 9;
    public const float Tips = 5.8f;         // full, and too heavy in front
    public const float IsDown = 6.35f;
    public const float Returns = 7.75f;     // empty, and too heavy at the back
    const float Tock = 8.2f;

    // Angles in radians; above zero the open end, on the right, points up.
    const float WhenEmpty = 0.42f;
    const float WhenFull = 0.32f;
    const float WhenTipped = -0.56f;

    // The tube, in meters. It lies along X, and x = 0 is the pivot.
    public const float PivotHeight = 1.04f;
    public const float InnerRadius = 0.088f;
    const float Radius = 0.105f;
    const float BackEnd = -0.80f;
    const float Joint = 0.05f;              // a wall inside the bamboo; the water stays in front of it
    const float LastRing = 0.42f;
    const float MouthMiddle = 0.78f;
    const float Slant = 0.115f;             // how much further the lower lip sticks out than the middle

    /// <summary>The tip of the lower lip, seen from the pivot. Here the water leaves.</summary>
    public static readonly Vector3 Lip = new(MouthMiddle + Slant, -Radius, 0);

    static readonly Vector3 GreenBamboo = Hex(0x8FA04A);
    static readonly Vector3 DryBamboo = Hex(0xB9A35E);
    static readonly Vector3 CutBamboo = Hex(0xE2D3A0);
    static readonly Vector3 InsideOfTube = Hex(0x4A3E24);
    static readonly Vector3 Rope = Hex(0x3A332C);

    /// <param name="yaw">In degrees. At 0 the tube lies straight across the picture, below that its mouth turns toward
    /// us.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        stage.Solid.At(at, yaw, scale: 1, () => BuildFrame(stage));

        var place = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        var pivot = Matrix4x4.CreateTranslation(0, PivotHeight, 0) * place;
        stage.Props.Add(new Prop(BuildTube(), time => Matrix4x4.CreateRotationZ(AngleAt(time % Period)) * pivot));
        ScarerWater.Add(stage, place);
    }

    /// <summary>Everything that stands still, around the foot of the pivot.</summary>
    static void BuildFrame(Stage stage)
    {
        var mesh = stage.Solid;
        foreach (int side in new[] { -1, 1 })
        {
            var post = new Vector3(0, 0, side * 0.24f);
            var top = post + new Vector3(0, PivotHeight + 0.14f, 0);
            mesh.Tube(post - new Vector3(0, 0.2f, 0), top, 0.05f, 0.05f, 7, DryBamboo);
        }
        mesh.Tube(new(0, PivotHeight, -0.32f), new(0, PivotHeight, 0.32f), 0.025f, 0.025f, 5, Rope);
        AddSpout(mesh);
        AddBasin(stage, new(ScarerWater.BasinX, 0, 0));
        Pond.AddBoulder(stage, new(-0.80f, 0.22f, 0), new(0.36f, 0.38f, 0.32f));        // what it falls back on
    }

    /// <param name="phase">Seconds since this round began.</param>
    public static float AngleAt(float phase)
    {
        // The fuller, the more it hesitates.
        float heavy = SmoothStep(Period * 0.35f, Tips, phase);
        float level = float.Lerp(WhenEmpty, WhenFull, heavy);
        float down = SmoothStep(Tips, IsDown, phase) * SmoothStep(Tock, Returns, phase);
        // Falling back it hits the stone, and bounces twice.
        float sinceTock = phase >= Tock ? phase - Tock : phase + Period - Tock;
        float bounce = 0.07f * MathF.Abs(MathF.Sin(sinceTock * 14)) * MathF.Exp(-sinceTock * 6);
        // On the way down it has not been there yet.
        if (phase is > Tips and < Tock) bounce = 0;
        return float.Lerp(level - bounce, WhenTipped, down);
    }

    static MeshBuilder BuildTube()
    {
        var mesh = new MeshBuilder();
        float[] rings = [BackEnd, -0.35f, Joint, LastRing];
        for (int i = 1; i < rings.Length; i++)
        {
            var from = new Vector3(rings[i - 1], 0, 0);
            var to = new Vector3(rings[i], 0, 0);
            var halfRing = new Vector3(0.015f, 0, 0);
            mesh.Tube(from, to, Radius, Radius * 0.97f, MouthSides, GreenBamboo, caps: i == 1,
                endColor: GreenBamboo * 0.82f);
            mesh.Tube(to - halfRing, to + halfRing, Radius * 1.08f, Radius * 1.08f, MouthSides, DryBamboo);
        }
        AddMouth(mesh);
        return mesh;
    }

    const int MouthSides = 14;

    /// <summary>
    /// The open end, cut at a slant like the tip of a quill: the lower lip sticks out and catches the water. Nothing is
    /// really hollow here. An opening is a rim, and behind it a second, narrower tube that is dark and faces inward.
    /// </summary>
    static void AddMouth(MeshBuilder mesh)
    {
        for (int i = 0; i < MouthSides; i++)
        {
            float angle = i * MathF.Tau / MouthSides;
            float next = (i + 1) * MathF.Tau / MouthSides;
            var outer = OnCut(angle, Radius);
            var nextOuter = OnCut(next, Radius);
            var inner = OnCut(angle, InnerRadius);
            var nextInner = OnCut(next, InnerRadius);
            mesh.Quad(outer with { X = LastRing }, nextOuter with { X = LastRing }, nextOuter, outer, GreenBamboo);
            mesh.Quad(outer, nextOuter, nextInner, inner, CutBamboo);
            var deep = inner with { X = Joint };
            var nextDeep = nextInner with { X = Joint };
            var dark = InsideOfTube * 0.3f;
            mesh.Tri(inner, nextInner, nextDeep, InsideOfTube, InsideOfTube, dark);
            mesh.Tri(inner, nextDeep, deep, InsideOfTube, dark, dark);
            mesh.Tri(deep, nextDeep, new(Joint, 0, 0), dark);
        }
    }

    /// <summary>A point on the slanting cut. Angle 0 is the top of the tube, where the cut is furthest back.</summary>
    static Vector3 OnCut(float angle, float radius)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return new Vector3(MouthMiddle - Slant * cos, radius * cos, radius * sin);
    }

    static void AddSpout(MeshBuilder mesh)
    {
        var foot = new Vector3(1.32f, 0, -0.55f);
        var top = foot + new Vector3(0, 1.95f, 0);
        var mouth = ScarerWater.SpoutMouth;
        mesh.Tube(foot - new Vector3(0, 0.2f, 0), top + new Vector3(0, 0.12f, 0), 0.075f, 0.07f, 8, DryBamboo);
        mesh.Tube(top - new Vector3(0, 0.08f, 0), mouth, 0.045f, 0.045f, 7, GreenBamboo);
        mesh.Tube(top - new Vector3(0, 0.14f, 0), top, 0.085f, 0.085f, 8, Rope);
    }

    /// <summary>A hollowed stone, always full to the brim.</summary>
    static void AddBasin(Stage stage, Vector3 at)
    {
        const float brim = ScarerWater.BasinLevel;
        var stone = Hex(0x85847C);
        Pond.AddBoulder(stage, at - new Vector3(0, 0.16f, 0), new(0.54f, 0.34f, 0.48f));
        stage.Solid.Tube(at + new Vector3(0, 0.08f, 0), at + new Vector3(0, brim, 0), 0.40f, 0.44f, 14, stone);
        stage.Solid.Tube(at + new Vector3(0, brim, 0), at + new Vector3(0, brim + 0.004f, 0), 0.36f, 0.36f, 14,
            Hex(0x3E5A5C));
    }
}
