using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A small open boat, about five meters long, with its bow toward +Z.</summary>
public static class RowingBoat
{
    const int Sections = 10;                // from stern to bow
    const float PaintLine = 0.72f;          // share of the side that is white; above it is a blue band
    const int Left = -1;
    const int Right = 1;
    const float FloorHeight = 0.35f;        // share of the side

    static readonly Vector3 PaintedWood = Hex(0xA47C50);
    static readonly Vector3 BareWood = Hex(0xA98A62);

    /// <param name="yaw">In degrees.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            for (int i = 0; i < Sections; i++)
            {
                AddSide(mesh, i, Left);
                AddSide(mesh, i, Right);
            }
            for (int i = 0; i < Sections; i++)
            {
                mesh.Quad(Inside(i, Left, FloorHeight, 0.90f), Inside(i + 1, Left, FloorHeight, 0.90f),
                    Inside(i + 1, Right, FloorHeight, 0.90f), Inside(i, Right, FloorHeight, 0.90f), Hex(0x9A7C58));
            }
            foreach (int end in new[] { 0, Sections })          // a post where the two sides meet
                mesh.Tube(Hull(end, Right, 0), Hull(end, Right, 1.08f), 0.05f, 0.05f, 6, PaintedWood);
            AddBench(mesh, from: 2.5f, to: 3.2f);
            AddBench(mesh, from: 5.8f, to: 6.5f);
        });
    }

    /// <summary>A board across the boat, between two places along its length, counted in sections.</summary>
    static void AddBench(MeshBuilder mesh, float from, float to)
    {
        const float height = 0.77f;             // share of the side
        const float thickness = 0.07f;          // meters
        var thick = new Vector3(0, thickness, 0);
        // It is cut to the shape of the hull, so its corners nearly touch the side and none sticks out.
        var (a, b) = (Inside(from, Left, height, 0.96f), Inside(from, Right, height, 0.96f));
        var (c, d) = (Inside(to, Right, height, 0.96f), Inside(to, Left, height, 0.96f));
        mesh.Quad(a, b, c, d, BareWood);
        mesh.Quad(a + thick, b + thick, c + thick, d + thick, BareWood);
        mesh.Quad(a, b, b + thick, a + thick, BareWood);
        mesh.Quad(d, c, c + thick, d + thick, BareWood);
    }

    static void AddSide(MeshBuilder mesh, int section, int side)
    {
        var bottom = Hull(section, side, 0);
        var nextBottom = Hull(section + 1, side, 0);
        var line = Hull(section, side, PaintLine);
        var nextLine = Hull(section + 1, side, PaintLine);
        var rim = Hull(section, side, 1);
        var nextRim = Hull(section + 1, side, 1);

        mesh.Quad(bottom, nextBottom, nextLine, line, Hex(0xF1EDE2));
        mesh.Quad(line, nextLine, nextRim, rim, Hex(0x2F6E8E));
        // Tubes that meet at an angle leave a crack on the outer side of the bend, so each runs on into the next.
        var overlap = Vector3.Normalize(nextRim - rim) * 0.02f;
        mesh.Tube(rim - overlap, nextRim + overlap, 0.045f, 0.045f, 4, PaintedWood);
    }

    /// <summary>A point on the hull; <paramref name="up"/> is 0 at the bottom and 1 at the rim.</summary>
    static Vector3 Hull(float section, int side, float up)
    {
        float along = section / Sections * 2 - 1;               // -1 stern, 1 bow
        // The high power keeps it wide for most of its length and pinches it only near the ends, where it comes down
        // to nothing: there the two sides meet.
        float halfWidth = 0.97f * (1 - MathF.Pow(MathF.Abs(along), 2.6f));
        float flare = 0.55f + 0.45f * up;
        float height = -0.35f + up * (0.9f + 0.25f * along * along);
        return new Vector3(side * halfWidth * flare, height, along * 2.6f);
    }

    /// <summary>
    /// The same point, but a little closer to the middle of the boat. The hull is made of flat triangles that cut the
    /// corners of its curve, so whatever lies exactly on the curve would come out through them.
    /// </summary>
    /// <param name="share">Of the way from the middle to the side, and to the ends.</param>
    static Vector3 Inside(float section, int side, float up, float share) =>
        Hull(section, side, up) * new Vector3(share, 1, share);
}
