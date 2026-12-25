using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Antarctica;

/// <summary>
/// A whaling boat that has been waiting for its crew for a hundred years. Pointed at both ends, so that it could go
/// backward when that was the better idea. Nothing rots here; the planks only turn gray.
/// </summary>
static class OldBoat
{
    const float HalfLength = 2.9f;          // meters
    const float HalfWidth = 0.95f;
    const int Sections = 14;
    const int Planks = 6;                   // on each side

    static readonly Vector3 Wood = Hex(0x8B8074);
    static readonly Vector3 DarkWood = Hex(0x5D534A);
    static readonly Vector3 Seam = Hex(0x3A332D);

    /// <param name="yaw">In degrees; at 0 it lies along Z.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        // it has sunk to one side
        var place = Matrix4x4.CreateRotationZ(0.22f) * Matrix4x4.CreateRotationX(-0.05f)
            * Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        Vector3 Hull(float section, int side, float up) => Vector3.Transform(HullPoint(section, side, up), place);
        // What stands inside has a thickness of its own, and must not come out through the planks.
        Vector3 Inside(float section, int side, float up, float margin) =>
            Vector3.Lerp(Hull(section, side, up), Hull(section, -side, up), margin);

        foreach (int side in new[] { -1, 1 })
        {
            for (int plank = 0; plank < Planks; plank++)
                AddPlank(stage, plank, (section, up) => Hull(section, side, up));
            for (int section = 0; section < Sections; section++)        // the rail
                AddRail(mesh, Hull(section, side, 1), Hull(section + 1, side, 1));
            for (int rib = 2; rib < Sections - 1; rib += 2)
            {
                for (float up = 0; up < 0.95f; up += 0.25f)
                    mesh.Tube(Inside(rib, side, up, 0.03f), Inside(rib, side, up + 0.25f, 0.03f), 0.035f, 0.035f, 5,
                        DarkWood);
            }
        }
        foreach (int end in new[] { 0, Sections })                      // the two posts
            mesh.Tube(Hull(end, 1, 0), Hull(end, 1, 1.22f), 0.07f, 0.06f, 6, DarkWood);
        foreach (float bench in new[] { 4.5f, 9.5f })
            mesh.Tube(Inside(bench, -1, 0.80f, 0.06f), Inside(bench, 1, 0.80f, 0.06f), 0.07f, 0.07f, 5, Wood);
        FillWithSnow(mesh, Hull);
    }

    /// <summary>One piece of it. Each runs on a little into the next, or the bend between them would show a crack.
    /// </summary>
    static void AddRail(MeshBuilder mesh, Vector3 from, Vector3 to)
    {
        var overlap = Vector3.Normalize(to - from) * 0.02f;
        mesh.Tube(from - overlap, to + overlap, 0.05f, 0.05f, 6, Wood);
    }

    /// <summary>A long strip along the hull. Here and there a piece has gone; it kept somebody warm.</summary>
    static void AddPlank(Stage stage, int plank, Func<float, float, Vector3> hull)
    {
        const float bare = 0.94f;           // the rest of its height is the dark seam below the next plank
        var color = Wood.Jitter(stage.Rng, 0.16f);
        int gone = plank >= Planks - 3 && stage.Rng.NextSingle() < 0.5f ? stage.Rng.Next(4, Sections - 4) : -9;
        for (int section = 0; section < Sections; section++)
        {
            if (section >= gone && section < gone + 2) continue;
            float low = plank / (float)Planks;
            float seam = (plank + bare) / Planks;
            float high = (plank + 1f) / Planks;
            stage.Solid.Quad(hull(section, low), hull(section + 1, low), hull(section + 1, seam), hull(section, seam),
                color);
            stage.Solid.Quad(hull(section, seam), hull(section + 1, seam), hull(section + 1, high),
                hull(section, high), Seam);
        }
    }

    static void FillWithSnow(MeshBuilder mesh, Func<float, int, float, Vector3> hull)
    {
        // Deeper at one end, where the wind has put it.
        float Level(float section) => 0.72f - 0.40f * SmoothStep(2, Sections, section);
        for (int section = 0; section < Sections; section++)
        {
            mesh.Quad(hull(section, -1, Level(section)), hull(section + 1, -1, Level(section + 1)),
                hull(section + 1, 1, Level(section + 1)), hull(section, 1, Level(section)), Hex(0xE6ECF6));
        }
    }

    /// <summary>A point on the hull.</summary>
    /// <param name="section">0 at the stern, and as many as there are at the bow.</param>
    /// <param name="up">0 at the keel, 1 at the rail.</param>
    static Vector3 HullPoint(float section, int side, float up)
    {
        float along = section / Sections * 2 - 1;
        float width = HalfWidth * (1 - MathF.Pow(MathF.Abs(along), 2.2f)) * MathF.Pow(MathF.Max(up, 0), 0.55f);
        float sheer = 0.42f * along * along;                            // the ends rise out of the waves
        return new Vector3(side * width, up * (0.80f + sheer) + 0.10f * along * along, along * HalfLength);
    }
}
