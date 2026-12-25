using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The square tiled roof of a temple. It gets steeper toward the top, and its corners turn up, so that something of
/// many tons seems to float. Both come out of one short formula, <see cref="PointOn"/>; all the rest only asks it
/// where to be.
/// </summary>
/// <param name="Eave">From the middle to the edge, in meters.</param>
/// <param name="Top">The same at the upper end: near 0 for a point, more if another story stands on it.</param>
/// <param name="Lift">How far the corners turn up, in meters.</param>
/// <param name="Wall">From the middle to the wall below, where the rafters begin.</param>
/// <param name="TileGap">Meters from one row of round tiles to the next.</param>
public sealed record CurvedRoof(float Eave, float Top, float Height, float Lift, float Wall, float TileGap = 0.42f)
{
    const int Sides = 4;

    static readonly Vector3 Tile = Hex(0x5E6A74);
    static readonly Vector3 DarkTile = Hex(0x434C55);
    static readonly Vector3 LightTile = Hex(0x7C8890);

    /// <summary>For a roof far away: the same outline with a quarter of the triangles.</summary>
    public bool IsFar { get; init; }

    /// <summary>How many a row of tiles is made of, from top to edge.</summary>
    int Pieces => IsFar ? 3 : 6;

    public Vector3 Wood { get; init; } = Hex(0xC4452A);
    public Vector3 RafterEnds { get; init; } = Hex(0xEBC25A);

    /// <summary>A point on the side that faces us.</summary>
    /// <param name="across">-1 at the left corner, 1 at the right.</param>
    /// <param name="down">0 at the top, 1 at the edge.</param>
    public Vector3 PointOn(float across, float down)
    {
        float turnedUp = MathF.Pow(MathF.Abs(across), 3.5f) * down * down;
        float half = float.Lerp(Top, Eave, down) + 0.35f * Lift * turnedUp;
        float height = Height * MathF.Pow(MathF.Max(1 - down, 0), 1.65f) + Lift * turnedUp;
        return new Vector3(across * half, height, half);
    }

    /// <summary>Around the origin of the mesh, with the edge at height 0.</summary>
    public void Add(MeshBuilder mesh)
    {
        for (int side = 0; side < Sides; side++)
        {
            mesh.At(Matrix4x4.CreateRotationY(side * MathF.Tau / Sides), () =>
            {
                mesh.AddSurface(IsFar ? 10 : 20, IsFar ? 4 : 8, (u, v) => PointOn(u * 2 - 1, v),
                    (_, v, _) => Mix(Tile, DarkTile, 1 - v));
                AddTileRows(mesh);
                AddUnderside(mesh);
                AddCorner(mesh);
            });
        }
    }

    /// <summary>
    /// Round tiles lie in straight rows from the top to the edge. Toward the corners a row begins further down,
    /// because there the roof only becomes wide enough lower.
    /// </summary>
    void AddTileRows(MeshBuilder mesh)
    {
        int rows = (int)(Eave / TileGap);
        for (int row = -rows; row <= rows; row++)
        {
            float x = row * TileGap;
            float start = MathF.Max(0, (MathF.Abs(x) - Top) / (Eave - Top));
            if (start > 0.96f) continue;
            Vector3 Place(int piece)
            {
                float down = float.Lerp(start, 1, piece / (float)Pieces);
                return PointOn(Math.Clamp(x / float.Lerp(Top, Eave, down), -1, 1), down);
            }

            for (int piece = 0; piece < Pieces; piece++)
                mesh.Tube(Place(piece), Place(piece + 1), 0.065f, 0.065f, IsFar ? 3 : 4, Tile * 1.12f, caps: false);
            if (IsFar) continue;
            mesh.Tube(Place(Pieces), Place(Pieces) + new Vector3(0, 0, 0.05f), 0.10f, 0.10f, 7, LightTile);
        }
    }

    /// <summary>Row after row of painted rafters. From below they are the best part of the building.</summary>
    void AddUnderside(MeshBuilder mesh)
    {
        var thickness = new Vector3(0, 0.16f, 0);
        int rafters = (int)(Eave * 2 / (IsFar ? 0.8f : 0.30f));
        for (int i = 0; i < rafters; i++)
        {
            float left = i * 2f / rafters - 1;
            float right = (i + 1) * 2f / rafters - 1;
            float middle = (left + right) / 2;
            var edgeLeft = PointOn(left, 1);
            var edgeRight = PointOn(right, 1);
            mesh.Quad(edgeLeft, edgeRight, edgeRight - thickness, edgeLeft - thickness, DarkTile);

            var wallLeft = new Vector3(left * Wall, 0.25f, Wall);
            var wallRight = new Vector3(right * Wall, 0.25f, Wall);
            mesh.Quad(edgeLeft - thickness, edgeRight - thickness, wallRight, wallLeft, Wood * 0.55f);
            if (IsFar) continue;
            var tip = PointOn(middle, 0.965f) with { Y = PointOn(middle, 1).Y - 0.24f };
            var root = new Vector3(middle * Wall, 0.17f, Wall);
            mesh.Tube(root, tip, 0.05f, 0.05f, 4, Wood, caps: false);
            mesh.Box(tip, new Vector3(0.10f, 0.10f, 0.03f), RafterEnds);
        }
    }

    /// <summary>The ridge over a corner, with a tile at the end that sticks up.</summary>
    void AddCorner(MeshBuilder mesh)
    {
        for (int piece = 0; piece < Pieces; piece++)
        {
            var from = PointOn(1, piece / (float)Pieces);
            var to = PointOn(1, (piece + 1f) / Pieces);
            mesh.Tube(from, to, 0.13f, 0.13f, 6, DarkTile * 1.1f, caps: false);
        }
        var end = PointOn(1, 1);
        mesh.Tube(end - new Vector3(0.1f, 0.05f, 0.1f), end + new Vector3(0.10f, 0.30f, 0.10f), 0.13f, 0.06f, 6,
            LightTile);
    }

    /// <summary>A row for birds just above the edge that faces us.</summary>
    /// <param name="place">Where <see cref="Add"/> put the roof.</param>
    public PerchRow RowAlongEdge(Matrix4x4 place)
    {
        const int steps = 14;
        var line = Enumerable.Range(0, steps + 1).Select(i =>
        {
            float across = (i * 2f / steps - 1) * 0.86f;
            return Vector3.Transform(PointOn(across, 0.94f) + new Vector3(0, 0.05f, 0), place);
        });
        return new PerchRow(line, Vector3.TransformNormal(Vector3.UnitZ, place));
    }
}
