using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Builds a wall the way a mason does: one course of stones on the other, every stone a little different and none
/// quite flush. A flat wall with a picture of stones on it would be cheaper, but then the light has nothing to play
/// with.
/// </summary>
public sealed class RuinedWall
{
    const float CourseHeight = 0.44f;       // meters
    const float StoneLength = 0.95f;
    const float Foundation = -0.6f;         // the first course lies below the ground
    const float FrameWidth = 0.30f;         // of the smooth stones around a window
    const float FrameStandsOut = 0.015f;    // into the opening, so that it covers the ends of the courses

    readonly Stage _stage;
    readonly MeshBuilder _mesh;
    readonly WallPlan _plan;
    readonly List<Perch>? _perches;

    RuinedWall(Stage stage, WallPlan plan, List<Perch>? perches)
    {
        _stage = stage;
        _mesh = stage.Solid;
        _plan = plan;
        _perches = perches;
    }

    /// <param name="perches">Gets a place on every stone that has nothing on top of it, and on the window
    /// sills.</param>
    public static void Add(Stage stage, WallPlan plan, List<Perch>? perches = null)
    {
        var wall = new RuinedWall(stage, plan, perches);
        wall.LayStones();
        foreach (var opening in plan.Openings)
            wall.AddWindow(opening);
    }

    // ---- Stones -------------------------------------------------------------------------------------------

    void LayStones()
    {
        float highest = Enumerable.Range(0, 200).Max(i => _plan.Top(i / 199f * _plan.Length));
        int courses = (int)MathF.Ceiling((highest - Foundation) / CourseHeight);
        for (int course = 0; course < courses; course++)
        {
            float bottom = Foundation + course * CourseHeight;
            // Every second course starts half a stone further on, so that no joint lies above another.
            float along = course % 2 * -StoneLength / 2;
            while (along < _plan.Length)
            {
                float length = StoneLength * _stage.Between(0.72f, 1.28f);
                float end = _plan.Length - along - length < 0.25f ? _plan.Length : along + length;
                LayStone(MathF.Max(along, 0), end, bottom);
                along = end;
            }
        }
    }

    /// <summary>One stone, or the two pieces that a window leaves of it.</summary>
    void LayStone(float from, float to, float bottom)
    {
        if (to - from < 0.03f) return;
        float middle = bottom + CourseHeight / 2;
        if (middle > _plan.Top((from + to) / 2)) return;
        foreach (var opening in _plan.Openings)
        {
            float half = opening.HalfWidthAt(middle);
            if (half <= 0 || opening.Center + half <= from || opening.Center - half >= to) continue;
            LayStone(from, MathF.Min(to, opening.Center - half), bottom);
            LayStone(MathF.Max(from, opening.Center + half), to, bottom);
            return;
        }
        AddStone(from, to, bottom);
    }

    void AddStone(float from, float to, float bottom)
    {
        float top = bottom + CourseHeight;
        float front = _stage.Between(0, 0.07f);
        float back = -_plan.Thickness - _stage.Between(0, 0.07f);
        // Rain runs down from the top and takes the dirt along, and moss likes the foot.
        float weather = 0.86f + 0.14f * SmoothStep(-0.5f, 5, bottom);
        var color = (_plan.Color * weather).Jitter(_stage.Rng, 0.17f);
        bool isOnTop = NextMiddle(top) > _plan.Top((from + to) / 2);

        // Where an arch ends in the lower half of a course, its point parts the stone above it.
        var arch = _plan.Openings.FirstOrDefault(opening => opening.Center > from && opening.Center < to
            && opening.Top > bottom && opening.Top <= bottom + CourseHeight / 2);
        float parting = arch?.Center ?? to;
        CutStone(from, parting, bottom, front, back, color, isOnTop);
        if (arch != null) CutStone(parting, to, bottom, front, back, color, isOnTop);

        if (isOnTop && to - from > 0.45f && top > 0.5f)
        {
            var outward = Vector3.Normalize(_plan.Place(from, 0, 1) - _plan.Place(from, 0, 0));
            _perches?.Add(new Perch(_plan.Place((from + to) / 2, top, -_plan.Thickness / 2), outward));
        }

        static float NextMiddle(float nextCourse) => nextCourse + CourseHeight / 2;
    }

    /// <summary>Six sides. The ends are upright, except beside an arch: there they follow its curve.</summary>
    void CutStone(float from, float to, float bottom, float front, float back, Vector3 color, bool isOnTop)
    {
        float top = bottom + CourseHeight;
        var (fromLow, toLow) = BesideOpenings(from, to, bottom, height: bottom);
        var (fromHigh, toHigh) = BesideOpenings(from, to, bottom, height: top);

        Vector3 At(float along, float up, float outward) => _plan.Place(along, up, outward);
        _mesh.Quad(At(fromLow, bottom, front), At(toLow, bottom, front), At(toHigh, top, front),
            At(fromHigh, top, front), color);
        _mesh.Quad(At(fromLow, bottom, back), At(toLow, bottom, back), At(toHigh, top, back),
            At(fromHigh, top, back), color * _plan.InnerShade);
        foreach (var (low, high) in new[] { (fromLow, fromHigh), (toLow, toHigh) })
            _mesh.Quad(At(low, bottom, front), At(high, top, front), At(high, top, back), At(low, bottom, back),
                color);

        // The upper side of a stone that sticks out shows as well, but only as a thin line.
        float inside = isOnTop ? back : 0;
        _mesh.Quad(At(fromHigh, top, front), At(toHigh, top, front), At(toHigh, top, inside),
            At(fromHigh, top, inside), color * 1.12f);
    }

    /// <summary>Where a stone begins and ends at a height within its course, so that it stays out of every opening.
    /// </summary>
    (float From, float To) BesideOpenings(float from, float to, float bottom, float height)
    {
        const float touching = 0.001f;
        float middle = bottom + CourseHeight / 2;
        foreach (var opening in _plan.Openings)
        {
            if (middle < opening.Sill || bottom >= opening.Top) continue;
            float edge = opening.HalfWidthAt(MathF.Max(height, opening.Sill));
            float edgeAtMiddle = opening.HalfWidthAt(middle);       // where LayStone has cut it
            if ((from + to) / 2 > opening.Center)
            {
                bool isCut = from < opening.Center + edgeAtMiddle + touching;
                from = isCut ? opening.Center + edge : MathF.Max(from, opening.Center + edge);
                to = MathF.Max(from, to);
            }
            else
            {
                bool isCut = to > opening.Center - edgeAtMiddle - touching;
                to = isCut ? opening.Center - edge : MathF.Min(to, opening.Center - edge);
                from = MathF.Min(from, to);
            }
        }
        return (from, to);
    }

    // ---- Windows ------------------------------------------------------------------------------------------

    void AddWindow(GothicOpening opening)
    {
        AddFrame(opening);
        if (opening.HasTracery) AddTracery(opening);
        if (opening.Sill < 0.5f) return;
        for (int i = -1; i <= 1; i += 2)
        {
            var spot = _plan.Place(opening.Center + i * opening.HalfWidth * 0.5f, opening.Sill, -0.1f);
            _perches?.Add(new Perch(spot, Vector3.UnitZ));
        }
        // The sill itself.
        AddBlock(opening.Center - opening.HalfWidth - 0.35f, opening.Center + opening.HalfWidth + 0.35f,
            opening.Sill - 0.20f, opening.Sill);
    }

    void AddBlock(float from, float to, float bottom, float top)
    {
        float front = 0.18f;
        float back = -_plan.Thickness - 0.1f;
        var color = _plan.Color * 1.1f;
        Vector3 At(float along, float up, float outward) => _plan.Place(along, up, outward);
        _mesh.Quad(At(from, bottom, front), At(to, bottom, front), At(to, top, front), At(from, top, front), color);
        _mesh.Quad(At(from, top, front), At(to, top, front), At(to, top, back), At(from, top, back), color);
        _mesh.Quad(At(from, bottom, front), At(to, bottom, front), At(to, bottom, 0), At(from, bottom, 0), color);
        foreach (float end in new[] { from, to })
            _mesh.Quad(At(end, bottom, front), At(end, top, front), At(end, top, 0), At(end, bottom, 0), color);
    }

    /// <summary>
    /// Smooth, pale stones all around the edge, on both sides of the wall and through its whole depth.
    /// </summary>
    void AddFrame(GothicOpening opening)
    {
        var edge = opening.Outline().ToArray();
        var middle = new Vector2(opening.Center, opening.Spring);
        float front = 0.13f;
        float back = -_plan.Thickness - 0.08f;

        // Away from the opening: sideways at the feet, and straight away from the middle in the arch.
        Vector2 Away(Vector2 point, float distance) =>
            point.Y <= opening.Spring + 0.01f
                ? point + new Vector2(MathF.Sign(point.X - middle.X) * distance, 0)
                : point + Vector2.Normalize(point - middle) * distance;
        Vector2 Inner(Vector2 point) => Away(point, -FrameStandsOut);
        Vector2 Outer(Vector2 point) => Away(point, FrameWidth);

        Vector3 At(Vector2 point, float outward) => _plan.Place(point.X, point.Y, outward);
        for (int i = 0; i < edge.Length - 1; i++)
        {
            int pieces = (int)MathF.Max(Vector2.Distance(edge[i], edge[i + 1]) / 0.6f, 1);
            for (int piece = 0; piece < pieces; piece++)
            {
                var a = Vector2.Lerp(edge[i], edge[i + 1], piece / (float)pieces);
                var b = Vector2.Lerp(edge[i], edge[i + 1], (piece + 1f) / pieces);
                var color = (_plan.Color * 1.14f).Jitter(_stage.Rng, 0.09f);
                var (innerA, innerB) = (Inner(a), Inner(b));
                var (outerA, outerB) = (Outer(a), Outer(b));
                _mesh.Quad(At(innerA, front), At(innerB, front), At(outerB, front), At(outerA, front), color);
                _mesh.Quad(At(innerA, front), At(innerB, front), At(innerB, back), At(innerA, back), color * 0.95f);
                _mesh.Quad(At(outerA, front), At(outerB, front), At(outerB, 0), At(outerA, 0), color);
                _mesh.Quad(At(innerA, back), At(innerB, back), At(outerB, back), At(outerA, back),
                    color * _plan.InnerShade);
            }
        }
    }

    /// <summary>
    /// Two narrow arches inside the wide one, with a ring above them. Stone lace, and it is a wonder that any of it is
    /// still there.
    /// </summary>
    void AddTracery(GothicOpening opening)
    {
        // Only one circle touches both small arches from above and the large one from within. These are its radius and
        // the height of its middle above the feet of the small arches, for an opening with a half width of 1.
        const float ringRadius = 0.63f;
        const float ringHeight = 1.287f;
        const int ringPieces = 24;

        float half = opening.HalfWidth / 2;
        float spring = opening.Spring - opening.HalfWidth * 0.35f;
        foreach (int side in new[] { -1, 1 })
        {
            var light = new GothicOpening(opening.Center + side * half, opening.Sill, half, spring);
            AddBar([.. light.Outline(4)], 0.055f);
        }
        var middle = new Vector2(opening.Center, spring + opening.HalfWidth * ringHeight);
        Vector2 OnRing(int piece)
        {
            var (sine, cosine) = MathF.SinCos(piece * MathF.Tau / ringPieces);
            return middle + new Vector2(cosine, sine) * opening.HalfWidth * ringRadius;
        }
        AddBar([.. Enumerable.Range(0, ringPieces + 1).Select(OnRing)], 0.05f);
    }

    void AddBar(Vector2[] path, float radius)
    {
        float inWall = -_plan.Thickness * 0.5f;
        for (int i = 0; i < path.Length - 1; i++)
        {
            _mesh.Tube(_plan.Place(path[i].X, path[i].Y, inWall), _plan.Place(path[i + 1].X, path[i + 1].Y, inWall),
                radius, radius, 5, _plan.Color * 1.1f, caps: false);
        }
    }
}
