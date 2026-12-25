using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A shelter with three walls and a roof that slopes down to the back; in Finland it is called a laavu and it belongs
/// to whoever comes along. The open side faces +Z, and that is where the fire goes.
/// </summary>
public static class LeanTo
{
    const float HalfWidth = 2.5f;           // meters
    const float Back = -1.7f;               // Z of the back wall, and of the open front
    const float Front = 1.1f;
    const float BackHeight = 0.75f;
    const float FrontHeight = 2.65f;
    const float FloorHeight = 0.42f;
    const float LogRadius = 0.12f;
    const float SnowDepth = 0.50f;

    static readonly Vector3 Wood = Hex(0x7E6A58);
    static readonly Vector3 Ice = Hex(0xCFE2F6);

    /// <param name="yaw">Degrees: 0 opens toward the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            RaiseWalls(stage);
            LayFloor(stage);
            AddRoof(stage, perches);
            HangIcicles(stage);
            var radii = new Vector3(HalfWidth * 1.15f, FrontHeight * 0.75f, HalfWidth);
            stage.Obstacles.Add(new Obstacle(mesh.ToWorld(new(0, 1.2f, -0.3f)), radii));
        });
    }

    static void RaiseWalls(Stage stage)
    {
        LogWall.Add(stage, new(-HalfWidth, -0.1f, Back), new(HalfWidth, -0.1f, Back), BackHeight + 0.1f, LogRadius,
            Wood * 0.8f);
        foreach (int side in new[] { -1, 1 })
        {
            // Every log ends where the roof comes down on it.
            LogWall.Add(stage, new(side * HalfWidth, 0, Back), new(side * HalfWidth, 0, Front), FrontHeight,
                LogRadius, Wood * 0.8f,
                span: height => (Math.Clamp((height - BackHeight) / (FrontHeight - BackHeight), 0, 1), 1),
                outside: 0.12f);
            var post = new Vector3(side * HalfWidth, FrontHeight, Front + 0.1f);
            stage.Solid.Tube(post with { Y = -0.3f }, post, 0.13f, 0.11f, 8, Wood);
        }
        stage.Solid.Tube(new(-HalfWidth - 0.4f, FrontHeight, Front + 0.1f), new(HalfWidth + 0.4f, FrontHeight,
            Front + 0.1f), 0.12f, 0.12f, 8, Wood);
    }

    /// <summary>A broad bench to sit and sleep on, with a reindeer hide and a blanket that somebody left.</summary>
    static void LayFloor(Stage stage)
    {
        var mesh = stage.Solid;
        for (float z = Back + 0.25f; z < Front - 0.2f; z += 0.27f)
        {
            mesh.Box(new(0, FloorHeight, z), new(HalfWidth * 2 - 0.2f, 0.09f, 0.25f),
                (Wood * 0.95f).Jitter(stage.Rng, 0.12f));
        }
        mesh.Tube(new(-HalfWidth, FloorHeight - 0.16f, Front - 0.2f), new(HalfWidth, FloorHeight - 0.16f,
            Front - 0.2f), 0.13f, 0.13f, 8, Wood * 0.9f);
        mesh.Blob(new(-0.9f, FloorHeight + 0.07f, -0.1f), new(0.95f, 0.10f, 0.62f), 2, 0.18f, stage.Rng.Next(),
            direction => Mix(Hex(0x6E6258), Hex(0xD6CCC0), MathF.Abs(direction.Z)).Jitter(stage.Rng, 0.08f));
        for (int fold = 0; fold < 3; fold++)
        {
            mesh.Box(new(1.35f, FloorHeight + 0.09f + fold * 0.09f, -0.2f), new(0.72f, 0.085f, 0.52f),
                fold == 1 ? Hex(0xE8DCC8) : Hex(0xA8322C));
        }
    }

    static void AddRoof(Stage stage, List<Perch>? perches)
    {
        const float overhang = 0.45f;
        const float slope = (FrontHeight - BackHeight) / (Front - Back);
        var mesh = stage.Solid;

        // Seen from above, v runs from the low back edge to the high front edge.
        Vector3 Roof(float u, float v)
        {
            float z = float.Lerp(Back - overhang, Front + overhang, v);
            return new Vector3((u * 2 - 1) * (HalfWidth + 0.35f), BackHeight + (z - Back) * slope + 0.12f, z);
        }

        const int planks = 18;
        for (int plank = 0; plank < planks; plank++)
        {
            float left = plank / (float)planks;
            float right = (plank + 0.94f) / planks;
            var color = (Wood * 0.8f).Jitter(stage.Rng, 0.18f);
            var thick = new Vector3(0, 0.09f, 0);
            mesh.Quad(Roof(left, 0), Roof(right, 0), Roof(right, 1), Roof(left, 1), color);
            mesh.Quad(Roof(left, 1), Roof(right, 1), Roof(right, 1) + thick, Roof(left, 1) + thick, color * 1.2f);
        }
        var snow = new SnowBlanket((u, v) => Roof(u, v) + new Vector3(0, 0.08f, 0), SnowDepth);
        snow.AddTo(mesh, columns: 22, rows: 14);
        if (perches == null) return;
        for (float u = 0.08f; u < 0.95f; u += 0.12f)
            perches.Add(new Perch(mesh.ToWorld(snow.Top(u, 0.90f)), mesh.ToWorldDir(new(0, 0.6f, 1))));
    }

    static void HangIcicles(Stage stage)
    {
        for (int i = 0; i < 16; i++)
        {
            float x = stage.Between(-HalfWidth - 0.2f, HalfWidth + 0.2f);
            var root = new Vector3(x, FrontHeight + 0.42f, Front + 0.44f);
            float length = stage.Between(0.12f, 0.42f);
            stage.Solid.Tube(root, root - new Vector3(0, length, 0), 0.028f, 0, 4, Ice, caps: false);
        }
    }
}
