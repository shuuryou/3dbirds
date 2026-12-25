using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>
/// The water of the <see cref="DeerScarer"/>. It is never simulated. There are four simple shapes, the stream from the
/// spout, the water that rises in the tube, the gush when it tips, and foam in the basin, and each is stretched and
/// moved to where the tube wants it at that moment. All places are seen from the foot of the pivot, in meters.
/// </summary>
static class ScarerWater
{
    public const float BasinX = 1.02f;
    public const float BasinLevel = 0.25f;
    public static readonly Vector3 SpoutMouth = new(StreamX, 1.69f, 0);

    /// <summary>The stream falls inside the lower lip while the tube rests, and passes it while it is tipped.</summary>
    const float StreamX = 0.77f;
    const float GushLandsAt = 1.08f;

    static readonly Vector3 Water = Hex(0xBFD8E0);
    static readonly Vector3 Foam = Hex(0xEAF4F6);
    static readonly Matrix4x4 Nowhere = Matrix4x4.CreateScale(0);

    /// <param name="place">Where the foot of the pivot is, and how it is turned.</param>
    public static void Add(Stage stage, Matrix4x4 place)
    {
        AddProp(stage, place, BuildStream(), StretchStream);
        AddProp(stage, place, BuildSurface(), RaiseSurface);
        AddProp(stage, place, BuildGush(), BendGush);
        AddProp(stage, place, BuildFoam(), StirFoam);
    }

    /// <param name="pose">Asked with the seconds since this round of the tube began.</param>
    static void AddProp(Stage stage, Matrix4x4 place, MeshBuilder mesh, Func<float, Matrix4x4> pose) =>
        stage.Props.Add(new Prop(mesh, time => pose(time % DeerScarer.Period) * place));

    // ---- The stream from the spout ------------------------------------------------------------------------

    /// <summary>One meter of falling water, which is thinner the faster it falls.</summary>
    static MeshBuilder BuildStream()
    {
        var mesh = new MeshBuilder { Glow = 0.2f };
        mesh.Tube(Vector3.Zero, -Vector3.UnitY, 0.020f, 0.013f, 6, Water, caps: false);
        return mesh;
    }

    static Matrix4x4 StretchStream(float phase)
    {
        float length = SpoutMouth.Y - StreamEnd(phase);
        return Matrix4x4.CreateScale(1, length, 1) * Matrix4x4.CreateTranslation(SpoutMouth);
    }

    /// <summary>The height at which it lands: on the bottom of the tube, or in the basin.</summary>
    static float StreamEnd(float phase)
    {
        float angle = DeerScarer.AngleAt(phase);
        if (LipAt(angle).X < StreamX) return BasinLevel;
        // Straight down from the spout, how far along the tube is that?
        var (sin, cos) = MathF.SinCos(angle);
        float along = (StreamX - DeerScarer.InnerRadius * sin) / cos;
        return DeerScarer.PivotHeight + along * sin - DeerScarer.InnerRadius * cos;
    }

    static Vector3 LipAt(float angle) =>
        Vector3.Transform(DeerScarer.Lip, Matrix4x4.CreateRotationZ(angle))
        + new Vector3(0, DeerScarer.PivotHeight, 0);

    // ---- The water in the tube ----------------------------------------------------------------------------

    static MeshBuilder BuildSurface()
    {
        var mesh = new MeshBuilder { Glow = 0.05f };
        mesh.Tube(new(0, -0.001f, 0), Vector3.Zero, 1, 1, 16, Hex(0x7FA3AC));
        return mesh;
    }

    /// <summary>
    /// Water stays level, however the tube leans. Cut a round tube level while it leans, and the cut is an ellipse:
    /// the flatter the tube lies, the longer it gets.
    /// </summary>
    static Matrix4x4 RaiseSurface(float phase)
    {
        const float lowest = 0.15f;         // meters along the tube
        const float brimful = 0.60f;
        if (phase > DeerScarer.Tips + 0.1f) return Nowhere;
        float fill = phase / DeerScarer.Tips;
        float angle = DeerScarer.AngleAt(phase);
        var (sin, cos) = MathF.SinCos(angle);
        float along = float.Lerp(lowest, brimful, fill);
        return Matrix4x4.CreateScale(DeerScarer.InnerRadius / sin, 1, DeerScarer.InnerRadius)
            * Matrix4x4.CreateTranslation(along * cos, DeerScarer.PivotHeight + along * sin, 0);
    }

    // ---- The gush -----------------------------------------------------------------------------------------

    /// <summary>
    /// From (0, 0, 0), where it leaves the lip, to (1, -1, 0), where it lands. Whatever is thrown forward and falls
    /// draws a parabola.
    /// </summary>
    static MeshBuilder BuildGush()
    {
        const int pieces = 9;
        var mesh = new MeshBuilder { Glow = 0.2f };
        Vector3[] Edge(float t)
        {
            var middle = new Vector3(t, -t * t, 0);
            var wide = new Vector3(0, 0, float.Lerp(0.085f, 0.060f, t));
            var thick = new Vector3(0.10f, 0.10f, 0);
            return [middle - wide, middle + thick, middle + wide, middle - thick];
        }
        for (int piece = 0; piece < pieces; piece++)
        {
            var above = Edge(piece / (float)pieces);
            var below = Edge((piece + 1f) / pieces);
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                mesh.Quad(above[i], above[next], below[next], below[i], piece % 2 == 0 ? Water : Foam);
            }
        }
        return mesh;
    }

    const float GushStarts = DeerScarer.Tips + 0.33f;
    const float GushLands = GushStarts + 0.20f;
    const float LipRunsDry = DeerScarer.Returns - 0.35f;
    const float GushIsOver = LipRunsDry + 0.25f;

    static Matrix4x4 BendGush(float phase)
    {
        if (phase is < GushStarts or > GushIsOver) return Nowhere;
        // It comes from just inside the mouth, over the lip.
        var lip = LipAt(DeerScarer.AngleAt(phase)) + new Vector3(-0.05f, 0.05f, 0);
        var landing = new Vector3(GushLandsAt, BasinLevel, 0);
        // First it hangs from the lip and reaches further and further down. At the end the last of it falls away from
        // the lip, so then it shrinks toward the water.
        float reach = SmoothStep(GushStarts, GushLands, phase);
        float rest = SmoothStep(GushIsOver, LipRunsDry, phase);
        var start = rest < 1 ? Vector3.Lerp(landing, lip, rest) : lip;
        var size = (landing - lip) * reach * rest;
        float width = float.Lerp(0.35f, 1.1f, SmoothStep(LipRunsDry, GushLands, phase));
        return Matrix4x4.CreateScale(size.X, -size.Y, width) * Matrix4x4.CreateTranslation(start);
    }

    // ---- Foam in the basin --------------------------------------------------------------------------------

    static MeshBuilder BuildFoam()
    {
        const int bubbles = 7;
        var mesh = new MeshBuilder { Glow = 0.12f };
        for (int i = 0; i < bubbles; i++)
            mesh.Ball(OnCircle(i * MathF.Tau / bubbles, 0.6f + 0.2f * (i % 2)), new(0.42f, 0.30f, 0.42f), 1, Foam);
        return mesh;
    }

    /// <summary>A little where the stream lands, and a lot where the tube empties itself.</summary>
    static Matrix4x4 StirFoam(float phase)
    {
        float gush = SmoothStep(GushLands - 0.05f, GushLands + 0.15f, phase)
            * SmoothStep(GushIsOver + 0.5f, LipRunsDry, phase);
        bool isStream = StreamEnd(phase) <= BasinLevel;
        float size = MathF.Max(isStream ? 0.055f : 0, 0.15f * gush);
        if (size <= 0) return Nowhere;
        float simmer = 1 + 0.12f * MathF.Sin(phase * 31);
        float x = float.Lerp(StreamX, GushLandsAt - 0.04f, gush);
        return Matrix4x4.CreateScale(size * simmer, size * 0.6f, size / simmer)
            * Matrix4x4.CreateRotationY(phase * 2)
            * Matrix4x4.CreateTranslation(x, BasinLevel, 0);
    }
}
