using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Venice;

/// <summary>
/// The postcard across the water: a white church with a dome, its brick bell tower, and the low roofs of the monastery.
/// Far enough away that the haze does half of the work.
/// </summary>
static class ChurchIsland
{
    static readonly Vector3 Marble = Hex(0xF6F0E4);
    static readonly Vector3 Lead = Hex(0x8FA3AE);
    static readonly Vector3 Brick = Hex(0xC07055);
    static readonly Vector3 Tiles = Hex(0xBE7450);
    static readonly Vector3 Shade = Hex(0x54636C);

    /// <param name="at">The front of the church, on the surface of the water.</param>
    public static void Add(Stage stage, Vector3 at, float yaw)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            mesh.Box(new(2, 0.3f, -14), new(58, 1.8f, 34), Marble * 0.86f);     // the quay all around
            BuildFront(mesh);
            BuildNave(mesh);
            BuildDome(mesh, new(0, 0, -22));
            BuildBellTower(mesh, new(17, 0, -24));
            BuildMonastery(mesh);
        });
        PlantTrees(stage, at);
    }

    /// <summary>
    /// A Greek temple in front of a wider and lower one: that is how Palladio hid the shape of a church.
    /// </summary>
    static void BuildFront(MeshBuilder mesh)
    {
        AddTemple(mesh, halfWidth: 10.5f, height: 8.5f, gable: 3.2f, z: -1.0f);
        AddTemple(mesh, halfWidth: 5.8f, height: 12.8f, gable: 3.0f, z: 0);
        foreach (float x in new[] { -4.9f, -2.3f, 2.3f, 4.9f })
            mesh.Tube(new(x, 2.8f, 0.35f), new(x, 12.4f, 0.35f), 0.62f, 0.54f, 8, Marble);
        mesh.Box(new(0, 3.6f, 0.1f), new(2.4f, 5.2f, 0.3f), Shade);
        foreach (int side in new[] { -1, 1 })
            mesh.Box(new(side * 8.0f, 5.2f, -0.9f), new(1.6f, 3.0f, 0.3f), Shade * 1.5f);
        mesh.Tube(new(0, 16.2f, -0.4f), new(0, 18, -0.4f), 0.35f, 0.15f, 6, Marble);
    }

    static void AddTemple(MeshBuilder mesh, float halfWidth, float height, float gable, float z)
    {
        mesh.Box(new(0, 1 + height / 2, z - 0.5f), new(halfWidth * 2, height, 1), Marble * 0.86f);
        mesh.Box(new(0, height + 0.9f, z - 0.3f), new(halfWidth * 2 + 1, 0.7f, 1.8f), Marble * 0.96f);
        var peak = new Vector3(0, height + 1.2f + gable, z);
        Vector3 left = new(-halfWidth - 0.5f, height + 1.2f, z), right = left with { X = halfWidth + 0.5f };
        mesh.Tri(left, right, peak, Marble);
        var back = new Vector3(0, 0, -1.2f);
        mesh.Quad(left, peak, peak + back, left + back, Marble * 0.9f);
        mesh.Quad(right, peak, peak + back, right + back, Marble * 0.9f);
    }

    static void BuildNave(MeshBuilder mesh)
    {
        AddHouse(mesh, new(0, 0, -17), new(11, 11.8f, 32), roof: 3.0f, Marble * 0.94f);
        AddHouse(mesh, new(0, 0, -22), new(27, 11.4f, 9), roof: 2.4f, Marble * 0.92f);
    }

    /// <summary>
    /// Half a ball on a drum, and a smaller one of the same on top. The dome is a <see cref="Surface"/>: u runs around
    /// it, v from the top down.
    /// </summary>
    static void BuildDome(MeshBuilder mesh, Vector3 at)
    {
        const float radius = 5.6f;
        const float drum = 17.2f;
        Vector3 Up(float y) => at + new Vector3(0, y, 0);
        mesh.Tube(Up(12), Up(drum), radius, radius, 20, Marble);
        mesh.Tube(Up(drum), Up(drum + 0.6f), radius + 0.5f, radius + 0.5f, 20, Marble);
        for (int i = 0; i < 10; i++)
            mesh.Box(Up(15) + OnCircle((i + 0.5f) * MathF.Tau / 10, radius), new(0.9f, 2.6f, 0.9f), Shade);
        mesh.AddSurface(columns: 24, rows: 8,
            (u, v) =>
            {
                float down = v * MathF.PI / 2;
                float rib = 1 + 0.02f * MathF.Cos(u * MathF.Tau * 12);
                return Up(drum + 0.6f + 6.4f * MathF.Cos(down)) + OnCircle(-u * MathF.Tau,
                    radius * rib * MathF.Sin(down));
            },
            (_, _, _) => Lead);
        mesh.Tube(Up(24), Up(26.6f), 1.1f, 1.0f, 8, Marble);
        mesh.Tube(Up(26.6f), Up(28.3f), 1.25f, 0.1f, 8, Lead);
    }

    static void BuildBellTower(MeshBuilder mesh, Vector3 at)
    {
        Vector3 Up(float y) => at + new Vector3(0, y, 0);
        mesh.Box(Up(13), new(5.0f, 26, 5.0f), Brick);
        foreach (float x in new[] { -2.1f, -0.7f, 0.7f, 2.1f })              // flat pilasters: lines of shadow
            mesh.Box(Up(13) + new Vector3(x, 0, 2.55f), new(0.45f, 25, 0.25f), Brick * 1.10f);
        mesh.Box(Up(26.4f), new(6.0f, 0.9f, 6.0f), Marble);
        mesh.Box(Up(29.0f), new(3.9f, 4.6f, 3.9f), Shade);
        foreach (float x in new[] { -2.2f, 0, 2.2f })
        {
            foreach (float z in new[] { -2.2f, 2.2f })
                mesh.Box(Up(29) + new Vector3(x, 0, z), new(0.8f, 4.6f, 0.8f), Marble);
        }
        mesh.Box(Up(31.6f), new(6.0f, 0.9f, 6.0f), Marble);
        mesh.Tube(Up(32), Up(34), 2.5f, 2.4f, 12, Marble);
        mesh.Tube(Up(34), Up(41), 2.7f, 0.1f, 12, Hex(0x7FA396));
        mesh.Ball(Up(41.5f), new(0.5f, 0.5f, 0.5f), detail: 1, Hex(0xE0B048));
    }

    static void BuildMonastery(MeshBuilder mesh)
    {
        AddHouse(mesh, new(21, 0, -8), new(17, 7.2f, 9), roof: 2.2f, Hex(0xE0A27C));
        AddHouse(mesh, new(-17, 0, -12), new(12, 6.4f, 9), roof: 2.2f, Hex(0xE6C08C));
        AddWindows(mesh, new(21, 0, -3.4f), halfWidth: 7.4f, count: 8);
        AddWindows(mesh, new(-17, 0, -7.4f), halfWidth: 5, count: 5);
    }

    static void AddWindows(MeshBuilder mesh, Vector3 middle, float halfWidth, int count)
    {
        foreach (float y in new[] { 2.9f, 5.6f })
        {
            for (int i = 0; i < count; i++)
            {
                float x = float.Lerp(-halfWidth, halfWidth, i / (count - 1f));
                mesh.Box(middle + new Vector3(x, y, 0), new(0.8f, 1.2f, 0.2f), Shade);
            }
        }
    }

    /// <summary>Four walls and a gable roof, with the ridge along the longer side.</summary>
    static void AddHouse(MeshBuilder mesh, Vector3 foot, Vector3 size, float roof, Vector3 walls)
    {
        mesh.Box(foot + new Vector3(0, size.Y / 2, 0), size, walls);
        float x = size.X / 2 + 0.4f;
        float z = size.Z / 2 + 0.4f;
        bool isLongInX = size.X > size.Z;
        var ridge = foot + new Vector3(0, size.Y + roof, 0);
        var ridgeEnd = isLongInX ? new Vector3(x, 0, 0) : new Vector3(0, 0, z);
        Vector3 Corner(int sideX, int sideZ) => foot + new Vector3(sideX * x, size.Y, sideZ * z);
        if (isLongInX)
        {
            mesh.Quad(Corner(-1, 1), Corner(1, 1), ridge + ridgeEnd, ridge - ridgeEnd, Tiles);
            mesh.Quad(Corner(-1, -1), Corner(1, -1), ridge + ridgeEnd, ridge - ridgeEnd, Tiles);
            mesh.Tri(Corner(-1, 1), Corner(-1, -1), ridge - ridgeEnd, walls);
            mesh.Tri(Corner(1, 1), Corner(1, -1), ridge + ridgeEnd, walls);
            return;
        }
        mesh.Quad(Corner(1, -1), Corner(1, 1), ridge + ridgeEnd, ridge - ridgeEnd, Tiles);
        mesh.Quad(Corner(-1, -1), Corner(-1, 1), ridge + ridgeEnd, ridge - ridgeEnd, Tiles);
        mesh.Tri(Corner(-1, 1), Corner(1, 1), ridge + ridgeEnd, walls);
    }

    static void PlantTrees(Stage stage, Vector3 at)
    {
        for (int i = 0; i < 16; i++)
        {
            bool isLeft = i % 3 == 0;
            var foot = at + new Vector3(isLeft ? stage.Between(-26, -20) : stage.Between(27, 36), 1,
                stage.Between(-24, -9));
            float size = stage.Between(2.0f, 3.4f);
            stage.Solid.Blob(foot + new Vector3(0, size, 0), new(size, size * 1.1f, size), detail: 1, lumpiness: 0.15f,
                stage.Rng.Next(), direction => Hex(0x55764A) * (0.85f + 0.2f * direction.Y));
        }
    }
}
