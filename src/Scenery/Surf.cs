using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Scenery;

/// <summary>
/// Builds one shoreline mesh for foam and spray. The shaders animate it in placeSurf and color it in shadeSurf.
/// </summary>
public static class Surf
{
    const float Width = 7;                  // meters that the foam reaches out to sea; repeated in both shaders
    const float BehindTheRock = -0.9f;      // the sheet starts inside the rock, so no gap can show
    const float SprayMark = -5;             // the shader knows a drop by a distance offshore below this
    const int CellsAcross = 9;

    /// <param name="shore">Points (X, Z) around the rock, about a meter apart.</param>
    /// <param name="level">Height of the sea.</param>
    /// <param name="spray">Drops per meter of shore.</param>
    /// <param name="isClosed">True if the last point joins the first again, as around an island.</param>
    /// <param name="seaIsLeft">On which side the water is, walking from the first point to the last and seen from
    /// above.</param>
    public static void Add(Stage stage, IReadOnlyList<Vector2> shore, float level, float spray, bool isClosed,
        bool seaIsLeft = true)
    {
        int pieces = isClosed ? shore.Count : shore.Count - 1;
        float along = stage.Between(0, 100);        // each rock counts its waves from another moment
        for (int i = 0; i < pieces; i++)
        {
            var from = At(shore, i, isClosed);
            var to = At(shore, i + 1, isClosed);
            float length = Vector2.Distance(from, to);
            var outwardFrom = Outward(shore, i, isClosed, seaIsLeft);
            var outwardTo = Outward(shore, i + 1, isClosed, seaIsLeft);
            AddSheet(stage.Surf, from, to, outwardFrom, outwardTo, level, along, along + length);

            float wanted = length * spray;
            int drops = (int)wanted + (stage.Rng.NextSingle() < wanted % 1 ? 1 : 0);
            for (int drop = 0; drop < drops; drop++)
            {
                float t = stage.Rng.NextSingle();
                var foot = Vector2.Lerp(from, to, t) + outwardFrom * stage.Between(-0.2f, 0.4f);
                AddDrop(stage, new Vector3(foot.X, level, foot.Y), outwardFrom, along + length * t);
            }
            along += length;
        }
    }

    static Vector2 At(IReadOnlyList<Vector2> shore, int index, bool isClosed) => isClosed
        ? shore[(index + shore.Count) % shore.Count]
        : shore[Math.Clamp(index, 0, shore.Count - 1)];

    /// <summary>At right angles to the line between the two neighbors.</summary>
    static Vector2 Outward(IReadOnlyList<Vector2> shore, int index, bool isClosed, bool seaIsLeft)
    {
        var line = At(shore, index + 1, isClosed) - At(shore, index - 1, isClosed);
        // +Z points toward the viewer, so on this map a turn to the left goes from X to -Z.
        var left = new Vector2(line.Y, -line.X) / MathF.Max(line.Length(), 1e-4f);
        return seaIsLeft ? left : -left;
    }

    static void AddSheet(MeshBuilder mesh, Vector2 from, Vector2 to, Vector2 outwardFrom, Vector2 outwardTo,
        float level, float alongFrom, float alongTo)
    {
        void AddCorner(bool isEnd, int cell)
        {
            float offshore = float.Lerp(BehindTheRock, Width, cell / (float)CellsAcross);
            var place = (isEnd ? to : from) + (isEnd ? outwardTo : outwardFrom) * offshore;
            var extra = new Vector2(offshore, isEnd ? alongTo : alongFrom);
            mesh.Raw(new Vector3(place.X, level + 0.06f, place.Y), Vector3.UnitY, Vector3.One, extra);
        }

        for (int cell = 0; cell < CellsAcross; cell++)
        {
            AddCorner(false, cell);
            AddCorner(true, cell);
            AddCorner(true, cell + 1);
            AddCorner(false, cell);
            AddCorner(true, cell + 1);
            AddCorner(false, cell + 1);
        }
    }

    /// <summary>
    /// A square that the shader rounds off. All four corners are in the same place; the normal slot says which corner
    /// each is. Spray is white, so the color slot is free to carry the direction of the throw and a random number.
    /// </summary>
    static void AddDrop(Stage stage, Vector3 from, Vector2 outward, float along)
    {
        bool isMist = stage.Rng.NextSingle() < 0.30f;
        float size = isMist ? stage.Between(0.5f, 1.1f) : stage.Between(0.05f, 0.11f);
        var direction = new Vector3(outward.X * 0.5f + 0.5f, outward.Y * 0.5f + 0.5f, stage.Rng.NextSingle());
        var extra = new Vector2(SprayMark - size, along);
        Vector3[] corners = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, -1, 0), new(1, 1, 0), new(-1, 1, 0)];
        foreach (var corner in corners)
            stage.Surf.Raw(from, corner, direction, extra);
    }
}
