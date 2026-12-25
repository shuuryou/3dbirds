using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Telegraph poles that have stood in the wind for eighty years, each of which has come to its own conclusion about
/// what is upright. Seen along a road into the distance they show how perspective works: always the same gap, always
/// smaller.
/// </summary>
public static class TelegraphLine
{
    const float Sag = 0.9f;                 // how far a wire hangs down in the middle, in meters
    const int PiecesPerWire = 8;
    static readonly float[] WiresAcross = [-0.85f, 0.85f];

    static readonly Vector3 Wood = Hex(0x4B3A33);
    static readonly Vector3 WireColor = Hex(0x1E1B1E);

    /// <param name="step">From one pole to the next.</param>
    /// <param name="lean">The most that a pole leans over, in radians.</param>
    /// <param name="perches">Receives the wires of the first stretch only; the others are too far away.</param>
    public static void Add(Stage stage, Vector3 first, Vector3 step, int poles, float height, float lean,
        List<Perch>? perches, float gap = 0.9f)
    {
        var along = Vector3.Normalize(step);
        var across = new Vector3(-along.Z, 0, along.X);
        Vector3[]? previous = null;
        for (int pole = 0; pole < poles; pole++)
        {
            var foot = first + step * pole;
            foot.Y = stage.Ground(foot.X, foot.Z);
            // The first one has to carry other things as well, and stands straight.
            float sideways = pole == 0 ? 0 : stage.Between(-lean, lean);
            float forward = pole == 0 ? 0 : stage.Between(-lean, lean) * 0.5f;
            var up = Vector3.Normalize(Vector3.UnitY + across * sideways + along * forward);
            var ends = AddPole(stage.Solid, foot, up, across, height);
            for (int wire = 0; previous != null && wire < ends.Length; wire++)
                AddWire(stage.Solid, previous[wire], ends[wire], pole == 1 ? perches : null, gap);
            previous = ends;
        }
    }

    /// <summary>Returns where the wires are tied to it.</summary>
    static Vector3[] AddPole(MeshBuilder mesh, Vector3 foot, Vector3 up, Vector3 across, float height)
    {
        mesh.Tube(foot - up * 0.3f, foot + up * (height + 0.5f), 0.15f, 0.10f, 6, Wood);
        var arm = Vector3.Normalize(across - up * Vector3.Dot(across, up));
        var crossing = foot + up * height;
        mesh.Tube(crossing - arm * 1.1f, crossing + arm * 1.1f, 0.055f, 0.055f, 4, Wood);
        foreach (int side in new[] { -1, 1 })
            mesh.Tube(crossing + arm * (side * 0.6f), crossing - up * 0.6f, 0.025f, 0.025f, 3, Wood);
        return [.. WiresAcross.Select(place =>
        {
            var end = crossing + arm * place;
            mesh.Tube(end, end + up * 0.2f, 0.05f, 0.04f, 5, Hex(0x7FA79A));
            return end + up * 0.2f;
        })];
    }

    static void AddWire(MeshBuilder mesh, Vector3 start, Vector3 end, List<Perch>? perches, float gap)
    {
        Vector3 PointAt(float t) => Vector3.Lerp(start, end, t) - new Vector3(0, Sag * 4 * t * (1 - t), 0);
        for (int i = 0; i < PiecesPerWire; i++)
        {
            mesh.Tube(PointAt(i / (float)PiecesPerWire), PointAt((i + 1f) / PiecesPerWire), 0.02f, 0.02f, 3, WireColor,
                caps: false);
        }
        if (perches == null) return;
        float length = Vector3.Distance(start, end);
        for (float distance = 1; distance < length - 1; distance += gap)
        {
            // Between the ends of a piece the drawn wire is straight and lies a little higher than the curve.
            float place = distance / length * PiecesPerWire;
            int piece = (int)place;
            var spot = Vector3.Lerp(PointAt(piece / (float)PiecesPerWire), PointAt((piece + 1f) / PiecesPerWire),
                place - piece);
            perches.Add(new Perch(spot + new Vector3(0, 0.02f, 0), Vector3.UnitY));
        }
    }
}
