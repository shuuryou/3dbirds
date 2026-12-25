using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>A boulder or a rocky islet.</summary>
public static class Rock
{
    const int Detail = 3;
    const float PerchGap = 1.0f;        // meters

    static readonly Vector3 GuanoColor = Hex(0xE4E0D4);
    static readonly Vector3 SnowColor = Hex(0xEDF2FA);

    /// <param name="size">Radius in each direction.</param>
    /// <param name="perchTries">
    /// How many random spots to try as a perch; those too close to another are dropped.
    /// </param>
    /// <param name="guano">Whitened on top by generations of birds.</param>
    /// <param name="snow">0 for none; 0.3 is a cap, 0.6 leaves only the steep sides bare.</param>
    public static void Add(Stage stage, Vector3 at, Vector3 size, Vector3 color, List<Perch>? perches = null,
        int perchTries = 0, bool guano = false, float snow = 0)
    {
        var rng = stage.Rng;
        var snowShades = new HashSet<Vector3>();

        Vector3 FacetColor(Vector3 direction)
        {
            float ragged = 0.35f * (Noise(direction.X * 4 + at.X, direction.Z * 4 + at.Z) - 0.5f);
            if (snow > 0 && direction.Y + ragged > 1 - snow)
            {
                var white = SnowColor.Jitter(rng, 0.03f);
                snowShades.Add(white);
                return white;
            }
            bool isWhite = guano && direction.Y > 0.72f + 0.2f * Noise(direction.X * 5 + at.X, direction.Z * 5);
            var shade = isWhite ? Mix(color, GuanoColor, 0.55f) : color * (0.85f + 0.2f * direction.Y);
            return shade.Jitter(rng, 0.08f);
        }

        int firstVertex = stage.Solid.VertexCount;
        stage.Solid.Blob(at, size, Detail, lumpiness: 0.11f, rng.Next(), FacetColor);
        if (snow > 0) SmoothSnow(stage.Solid, firstVertex, snowShades);
        if (perches == null) return;

        var spots = FlatSpots(stage.Solid, firstVertex, at, size);
        var shuffled = spots.OrderBy(_ => rng.Next()).ToList();
        foreach (var spot in shuffled.Take(perchTries))
        {
            if (perches.All(perch => Vector3.Distance(perch.Position, spot.Position) > PerchGap))
                perches.Add(spot);
        }
        stage.Obstacles.Add(new Obstacle(at, size));
    }

    /// <summary>
    /// Snow fills the dents, so its light changes less from facet to facet than that of the rock below. Turn the
    /// normals of the white triangles most of the way up; otherwise half of them would be in the shade, and blue.
    /// </summary>
    static void SmoothSnow(MeshBuilder mesh, int firstVertex, HashSet<Vector3> snowShades)
    {
        for (int i = firstVertex; i < mesh.VertexCount; i += 3)
        {
            if (!snowShades.Contains(mesh.Colors[i])) continue;
            var facing = FacingUp(mesh.Positions[i], mesh.Positions[i + 1], mesh.Positions[i + 2]);
            var normal = Vector3.Normalize(facing + 2 * Vector3.UnitY);
            for (int corner = 0; corner < 3; corner++)
                mesh.Normals[i + corner] = normal;
        }
    }

    /// <summary>
    /// The cross product of two edges is at right angles to both: the direction the triangle faces, or the opposite.
    /// </summary>
    static Vector3 FacingUp(Vector3 a, Vector3 b, Vector3 c)
    {
        var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        return normal.Y < 0 ? -normal : normal;
    }

    /// <summary>
    /// The rock is lumpy, so perches are read back from the triangles just added: the middle of every one that faces
    /// up. That way a bird sits on the actual surface.
    /// </summary>
    static List<Perch> FlatSpots(MeshBuilder mesh, int firstVertex, Vector3 at, Vector3 size)
    {
        var spots = new List<Perch>();
        for (int i = firstVertex; i < mesh.VertexCount; i += 3)
        {
            var a = mesh.Positions[i];
            var b = mesh.Positions[i + 1];
            var c = mesh.Positions[i + 2];
            var normal = FacingUp(a, b, c);

            var middle = (a + b + c) / 3;
            if (normal.Y > 0.72f && middle.Y > at.Y + size.Y * 0.3f)
                spots.Add(new Perch(middle, Vector3.Normalize((middle - at) / size)));
        }
        return spots;
    }
}
