using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>Three overhead wires between wooden poles: the finest bird furniture ever invented.</summary>
public static class Wires
{
    const float WireGap = 0.85f;            // meters between neighboring wires
    const float InsulatorHeight = 0.2f;     // the wires hang this far above the crossbar
    const float Sag = 0.55f;                // how far a wire hangs down in the middle
    const int PiecesPerWire = 14;           // a curve is drawn as short straight pieces

    static readonly Vector3 Wood = Hex(0x4A3E36);
    static readonly Vector3 Porcelain = Hex(0xD8D8D0);
    static readonly Vector3 WireColor = Hex(0x22201F);

    /// <param name="spans">Number of stretches of wire; there is one pole more than that.</param>
    /// <param name="gap">Meters between perches along a wire.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, int spans, float height, List<Perch> perches,
        float gap)
    {
        var along = Vector3.Normalize((to - from) with { Y = 0 });
        var across = new Vector3(-along.Z, 0, along.X);

        Vector3 PoleFoot(int i)
        {
            var spot = Vector3.Lerp(from, to, i / (float)spans);
            return stage.OnGround(spot.X, spot.Z);
        }

        for (int i = 0; i <= spans; i++)
        {
            var foot = PoleFoot(i);
            AddPole(stage.Solid, foot, height, across);
            if (i == spans) break;

            var insulator = new Vector3(0, height + InsulatorHeight, 0);
            var nextFoot = PoleFoot(i + 1);
            for (int wire = -1; wire <= 1; wire++)
            {
                var start = foot + insulator + across * wire * WireGap;
                var end = nextFoot + insulator + across * wire * WireGap;
                AddWire(stage.Solid, start, end, perches, gap);
            }
        }
    }

    static void AddPole(MeshBuilder mesh, Vector3 foot, float height, Vector3 across)
    {
        var crossbar = foot + new Vector3(0, height, 0);
        mesh.Tube(foot - new Vector3(0, 0.3f, 0), foot + new Vector3(0, height + 0.45f, 0), 0.13f, 0.09f, 6, Wood);
        mesh.Tube(crossbar - across * 0.95f, crossbar + across * 0.95f, 0.06f, 0.06f, 4, Wood);
        for (int wire = -1; wire <= 1; wire++)
        {
            var bottom = crossbar + across * wire * WireGap;
            var top = foot + new Vector3(0, height + InsulatorHeight, 0) + across * wire * WireGap;
            mesh.Tube(bottom, top, 0.05f, 0.04f, 5, Porcelain);
        }
    }

    static void AddWire(MeshBuilder mesh, Vector3 start, Vector3 end, List<Perch> perches, float gap)
    {
        // 4t(1 - t) is a parabola: 0 at both poles and 1 halfway.
        Vector3 PointAt(float t) => Vector3.Lerp(start, end, t) - new Vector3(0, Sag * 4 * t * (1 - t), 0);

        for (int i = 0; i < PiecesPerWire; i++)
        {
            var pieceStart = PointAt(i / (float)PiecesPerWire);
            var pieceEnd = PointAt((i + 1) / (float)PiecesPerWire);
            mesh.Tube(pieceStart, pieceEnd, 0.018f, 0.018f, 3, WireColor, caps: false);
        }

        float length = Vector3.Distance(start, end);
        for (float distance = 0.6f; distance < length - 0.5f; distance += gap)
            perches.Add(new Perch(PointAt(distance / length) + new Vector3(0, 0.02f, 0), Vector3.UnitY));
    }
}
