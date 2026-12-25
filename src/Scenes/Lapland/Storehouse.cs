using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Lapland;

/// <summary>
/// A njalla, the larder of the Sami: a little log house on one tall stump, so that no bear or wolverine can get at the
/// dried meat. It has nevertheless looked like the house of a witch to every traveler since.
/// </summary>
static class Storehouse
{
    const float StumpHeight = 1.9f;         // meters
    const float HalfWidth = 0.85f;
    const float HalfDepth = 0.95f;
    const float Wall = 1.05f;
    const float Ridge = 1.75f;

    static readonly Vector3 GrayWood = Hex(0x75675C);

    /// <param name="yaw">Degrees to the left; the door is in the gable, which faces +Z.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch> perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            mesh.Tube(new(0, -0.3f, 0), new(0, 0.55f, 0), 0.42f, 0.24f, 9, GrayWood * 0.8f);
            mesh.Tube(new(0, 0.55f, 0), new(0, StumpHeight, 0), 0.24f, 0.21f, 9, GrayWood * 0.9f);
            for (int i = 0; i < 5; i++)     // the roots still hold on to the ground
                mesh.Tube(new(0, 0.35f, 0), OnCircle(i * 1.3f + 0.4f, 0.85f, -0.05f), 0.13f, 0.06f, 5, GrayWood * 0.8f);
            LeanLadder(mesh);
        });
        mesh.At(at + new Vector3(0, StumpHeight, 0), yaw, scale: 1, () =>
        {
            StackWalls(stage);
            AddRoof(mesh, perches);
        });
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 2.4f, 0), new(1.5f, 2.2f, 1.5f)));
    }

    /// <summary>One log with notches cut into it. Bears have never got the hang of it.</summary>
    static void LeanLadder(MeshBuilder mesh)
    {
        var foot = new Vector3(0.1f, -0.1f, 2.0f);
        var top = new Vector3(0.05f, StumpHeight + 0.12f, HalfDepth + 0.12f);
        mesh.Tube(foot, top, 0.10f, 0.08f, 7, GrayWood * 1.1f);
        for (float along = 0.18f; along < 0.95f; along += 0.17f)
        {
            var step = Vector3.Lerp(foot, top, along) + new Vector3(0, 0.08f, 0.04f);
            mesh.Box(step, new(0.26f, 0.05f, 0.12f), GrayWood * 0.75f);
        }
    }

    static void StackWalls(Stage stage)
    {
        const float logRadius = 0.095f;
        for (int beam = -1; beam <= 1; beam += 2)
            stage.Solid.Box(new(beam * 0.45f, 0, 0), new(0.16f, 0.16f, HalfDepth * 2 + 0.7f), GrayWood * 0.8f);
        foreach (int side in new[] { -1, 1 })
        {
            LogWall.Add(stage, new(side * HalfWidth, 0.08f, -HalfDepth), new(side * HalfWidth, 0.08f, HalfDepth), Wall,
                logRadius, GrayWood, outside: 0.16f);
            LogWall.Add(stage, new(-HalfWidth, 0.17f, side * HalfDepth), new(HalfWidth, 0.17f, side * HalfDepth),
                Ridge - 0.3f, logRadius, GrayWood, span: height =>
                {
                    float aboveWall = Math.Clamp((height - Wall) / (Ridge - Wall), 0, 1);
                    return (aboveWall / 2, 1 - aboveWall / 2);
                }, outside: 0.16f);
        }
        stage.Solid.Box(new(0, 0.62f, HalfDepth + 0.10f), new(0.62f, 0.80f, 0.10f), Hex(0x4A3A32));
        stage.Solid.Box(new(0.2f, 0.62f, HalfDepth + 0.17f), new(0.05f, 0.18f, 0.05f), Hex(0xC2BBB0));
    }

    static void AddRoof(MeshBuilder mesh, List<Perch> perches)
    {
        const float eaves = 0.42f;
        const float slope = (Ridge - Wall) / HalfWidth;

        // Here the ridge runs along Z, from the back to the door.
        Vector3 Roof(float u, float v)
        {
            float x = (u * 2 - 1) * (HalfWidth + eaves);
            return new Vector3(x, Ridge + 0.05f - MathF.Abs(x) * slope, (v * 2 - 1) * (HalfDepth + eaves));
        }

        foreach (float u in new[] { 0f, 1f })
        {
            var thick = new Vector3(0, 0.10f, 0);
            mesh.Quad(Roof(0.5f, 0), Roof(0.5f, 1), Roof(u, 1), Roof(u, 0), GrayWood * 0.6f);
            mesh.Quad(Roof(0.5f, 1), Roof(u, 1), Roof(u, 1) + thick, Roof(0.5f, 1) + thick, GrayWood);
            mesh.Quad(Roof(u, 0), Roof(u, 1), Roof(u, 1) + thick, Roof(u, 0) + thick, GrayWood);
        }
        var snow = new SnowBlanket((u, v) => Roof(u, v) + new Vector3(0, 0.08f, 0), 0.60f);
        snow.AddTo(mesh, columns: 14, rows: 12);
        foreach (float v in new[] { 0.2f, 0.5f, 0.8f })
            perches.Add(new Perch(mesh.ToWorld(snow.Top(0.5f, v)), Vector3.UnitY));
        perches.Add(new Perch(mesh.ToWorld(snow.Top(0.24f, 0.75f)), mesh.ToWorldDir(new(-1, 0.5f, 0.6f))));
        perches.Add(new Perch(mesh.ToWorld(snow.Top(0.76f, 0.62f)), mesh.ToWorldDir(new(1, 0.5f, 0.6f))));
    }
}
