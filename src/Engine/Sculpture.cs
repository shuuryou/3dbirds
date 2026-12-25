using System.Numerics;

namespace Birds3D.Engine;

/// <summary>
/// Extracts the zero surface of a scalar field using surface nets. Positive values are inside. Each cell that
/// straddles zero contributes one vertex at the mean of its edge crossings.
/// </summary>
public static class Sculpture
{
    /// <summary>What a corner of the skin looks like: its color, and what goes into the slot for sway and glow.
    /// </summary>
    public readonly record struct Finish(Vector3 Color, Vector2 Extra);

    /// <param name="depth">Meters below the surface; roughly right is good enough.</param>
    /// <param name="low">The corner of the block with the smallest numbers. The shape has to fit inside the block,
    /// or it is cut off without a lid, which nobody notices under water.</param>
    /// <param name="high">The opposite corner.</param>
    /// <param name="cell">Size of the cubes in meters. Half the size is four times the triangles.</param>
    /// <param name="finish">Asked for every corner, with its place and the direction the surface faces there.</param>
    public static void AddSculpture(this MeshBuilder mesh, Func<Vector3, float> depth, Vector3 low, Vector3 high,
        float cell, Func<Vector3, Vector3, Finish> finish)
    {
        var size = (high - low) / cell;
        var (countX, countY, countZ) = ((int)size.X + 1, (int)size.Y + 1, (int)size.Z + 1);
        Vector3 GridPoint(int x, int y, int z) => low + new Vector3(x, y, z) * cell;

        var depths = new float[countX + 1, countY + 1, countZ + 1];
        for (int x = 0; x <= countX; x++)
        {
            for (int y = 0; y <= countY; y++)
            {
                for (int z = 0; z <= countZ; z++)
                    depths[x, y, z] = depth(GridPoint(x, y, z));
            }
        }

        // One corner per cube that has a piece of the surface in it.
        var skin = new (Vector3 Place, Vector3 Normal, Finish Finish)?[countX, countY, countZ];
        for (int x = 0; x < countX; x++)
        {
            for (int y = 0; y < countY; y++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    if (CrossingIn(depths, x, y, z) is not { } inCube) continue;
                    var place = GridPoint(x, y, z) + inCube * cell;
                    var normal = Outward(depth, place, cell * 0.5f);
                    skin[x, y, z] = (place, normal, finish(place, normal));
                }
            }
        }

        void AddCorner((int X, int Y, int Z) cube)
        {
            if (skin[cube.X, cube.Y, cube.Z] is not var (place, normal, look)) return;
            mesh.Raw(mesh.ToWorld(place), mesh.ToWorldNormal(normal), look.Color, look.Extra);
        }

        // Four cubes meet at every edge of the grid. If the surface crosses that edge, their four points are a tile.
        void AddTile((int X, int Y, int Z) a, (int X, int Y, int Z) b, (int X, int Y, int Z) c,
            (int X, int Y, int Z) d)
        {
            foreach (var cube in new[] { a, b, c, a, c, d })
                AddCorner(cube);
        }

        for (int x = 1; x < countX; x++)
        {
            for (int y = 1; y < countY; y++)
            {
                for (int z = 1; z < countZ; z++)
                {
                    bool isInside = depths[x, y, z] > 0;
                    if (isInside != depths[x + 1, y, z] > 0)
                        AddTile((x, y - 1, z - 1), (x, y, z - 1), (x, y, z), (x, y - 1, z));
                    if (isInside != depths[x, y + 1, z] > 0)
                        AddTile((x - 1, y, z - 1), (x, y, z - 1), (x, y, z), (x - 1, y, z));
                    if (isInside != depths[x, y, z + 1] > 0)
                        AddTile((x - 1, y - 1, z), (x, y - 1, z), (x, y, z), (x - 1, y, z));
                }
            }
        }
    }

    /// <summary>
    /// The average of all points where the surface crosses an edge of this cube, from 0 to 1 in each direction; null
    /// if it does not pass through here at all.
    /// </summary>
    static Vector3? CrossingIn(float[,,] depths, int x, int y, int z)
    {
        var sum = Vector3.Zero;
        int crossings = 0;
        // Corners are numbered 0..7, and each bit is a direction. An edge joins two numbers that differ in one bit.
        for (int corner = 0; corner < 8; corner++)
        {
            for (int bit = 1; bit < 8; bit *= 2)
            {
                if ((corner & bit) != 0) continue;
                float here = DepthAt(corner);
                float there = DepthAt(corner | bit);
                if (here > 0 == there > 0) continue;
                sum += Vector3.Lerp(Corner(corner), Corner(corner | bit), here / (here - there));
                crossings++;
            }
        }
        return crossings == 0 ? null : sum / crossings;

        float DepthAt(int corner) => depths[x + (corner & 1), y + (corner >> 1 & 1), z + (corner >> 2)];
        static Vector3 Corner(int corner) => new(corner & 1, corner >> 1 & 1, corner >> 2);
    }

    /// <summary>The way out is where the depth goes down fastest. Compare a little to either side of the
    /// point.</summary>
    static Vector3 Outward(Func<Vector3, float> depth, Vector3 place, float step)
    {
        float Slope(Vector3 aside) => depth(place - aside) - depth(place + aside);
        var slope = new Vector3(Slope(new(step, 0, 0)), Slope(new(0, step, 0)), Slope(new(0, 0, step)));
        return slope.LengthSquared() < 1e-12f ? Vector3.UnitY : Vector3.Normalize(slope);
    }

    /// <summary>
    /// The smaller of two numbers, but with the corner rounded off. For ice that has been in the water for a while.
    /// </summary>
    /// <param name="roundness">Over how many meters the two flow into each other.</param>
    public static float SoftMin(float a, float b, float roundness)
    {
        float closeness = MathF.Max(roundness - MathF.Abs(a - b), 0) / roundness;
        return MathF.Min(a, b) - closeness * closeness * roundness / 4;
    }

    /// <summary>The same for the larger one: two lumps that have grown together.</summary>
    public static float SoftMax(float a, float b, float roundness) => -SoftMin(-a, -b, roundness);
}
