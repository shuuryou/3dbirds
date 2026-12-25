using System.Numerics;

namespace Birds3D.Engine;

/// <summary>Joins elliptical cross sections along a spline to form a continuous surface.</summary>
public static class Loft
{
    const int RingsPerPoint = 5;

    /// <param name="spine">The points that the curve passes through.</param>
    /// <param name="radii">Half the width (X) and half the height (Y) of the ring at each of those points.</param>
    /// <param name="sideways">Roughly the direction of the width at the start.</param>
    /// <param name="color">
    /// Asked at every corner with (along, up): along runs from 0 to 1, up from -1 (underneath) to 1 (on top).
    /// </param>
    public static void AddLoft(this MeshBuilder mesh, Vector3[] spine, Vector2[] radii, int sides, Vector3 sideways,
        Func<float, float, Vector3> color)
    {
        int rings = (spine.Length - 1) * RingsPerPoint + 1;
        var skin = PlaceRings(spine, radii, rings, sides, sideways);

        // Six triangles meet in every corner. Animals are built again in every frame, so work it out once and not six
        // times. The last corner of a ring is the first one again, seen from the other side.
        var extra = new Vector2(mesh.Sway, mesh.Glow);
        var corners = new (Vector3 Position, Vector3 Normal, Vector3 Color)[rings, sides + 1];
        for (int side = 0; side <= sides; side++)
        {
            float up = MathF.Sin(side * MathF.Tau / sides);
            for (int ring = 0; ring < rings; ring++)
            {
                var normal = NormalAt(skin, ring, side % sides);
                corners[ring, side] = (mesh.ToWorld(skin[ring, side % sides]), mesh.ToWorldNormal(normal),
                    color(ring / (rings - 1f), up));
            }
        }

        void AddCorner(int ring, int side)
        {
            var corner = corners[ring, side];
            mesh.Raw(corner.Position, corner.Normal, corner.Color, extra);
        }

        for (int ring = 0; ring < rings - 1; ring++)
        {
            for (int side = 0; side < sides; side++)
            {
                AddCorner(ring, side);
                AddCorner(ring + 1, side);
                AddCorner(ring + 1, side + 1);
                AddCorner(ring, side);
                AddCorner(ring + 1, side + 1);
                AddCorner(ring, side + 1);
            }
        }
        CloseEnd(mesh, skin, ring: 0, color(0, 0));
        CloseEnd(mesh, skin, ring: rings - 1, color(1, 0));
    }

    /// <summary>A flat lid, so that nobody looks into the tube. Make the last radius small for a round end.</summary>
    static void CloseEnd(MeshBuilder mesh, Vector3[,] skin, int ring, Vector3 color)
    {
        int sides = skin.GetLength(1);
        for (int side = 1; side < sides - 1; side++)
            mesh.Tri(skin[ring, 0], skin[ring, side], skin[ring, side + 1], color);
    }

    /// <summary>
    /// Every ring needs to know which way is sideways. Working that out afresh for each would make the skin twist
    /// wherever the curve turns, so each ring takes the direction of the one before and only corrects it a little.
    /// </summary>
    static Vector3[,] PlaceRings(Vector3[] spine, Vector2[] radii, int rings, int sides, Vector3 sideways)
    {
        var skin = new Vector3[rings, sides];
        for (int ring = 0; ring < rings; ring++)
        {
            float place = ring / (float)RingsPerPoint;
            var center = Mathematics.PointOnCurve(spine, place);
            var along = Mathematics.PointOnCurve(spine, place + 0.1f) - Mathematics.PointOnCurve(spine, place - 0.1f);
            var up = Vector3.Normalize(Vector3.Cross(along, sideways));
            sideways = Vector3.Normalize(Vector3.Cross(up, along));

            var radius = RadiusAt(radii, place);
            for (int side = 0; side < sides; side++)
            {
                float angle = side * MathF.Tau / sides;
                skin[ring, side] = center
                    + sideways * (MathF.Cos(angle) * radius.X)
                    + up * (MathF.Sin(angle) * radius.Y);
            }
        }
        return skin;
    }

    /// <summary>Between two points the radius follows an S-curve, so the outline has no corners.</summary>
    static Vector2 RadiusAt(Vector2[] radii, float place)
    {
        int index = Math.Min((int)place, radii.Length - 2);
        return Vector2.Lerp(radii[index], radii[index + 1], Mathematics.SmoothStep(0, 1, place - index));
    }

    /// <summary>
    /// The direction the skin faces, found by comparing the neighbors on all four sides. Two directions that lie in
    /// a surface have a cross product that stands upright on it.
    /// </summary>
    static Vector3 NormalAt(Vector3[,] skin, int ring, int side)
    {
        int lastRing = skin.GetLength(0) - 1;
        int sides = skin.GetLength(1);
        var alongSkin = skin[Math.Min(ring + 1, lastRing), side] - skin[Math.Max(ring - 1, 0), side];
        var aroundSkin = skin[ring, (side + 1) % sides] - skin[ring, (side + sides - 1) % sides];
        var normal = Vector3.Cross(aroundSkin, alongSkin);
        // At a pointed end all corners of the ring coincide; any direction will do there.
        return normal.LengthSquared() < 1e-16f ? Vector3.UnitY : Vector3.Normalize(normal);
    }
}
