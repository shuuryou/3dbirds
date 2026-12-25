using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A small cabin of round logs, under far too much snow or without any, with somebody at home. The ridge runs along X
/// and the front faces +Z. It brings one <see cref="Lamp"/>, for the light that falls out of the window onto the snow.
/// </summary>
public static class LogCabin
{
    const float HalfWidth = 2.7f;           // meters
    const float HalfDepth = 2.1f;
    const float Wall = 2.15f;
    const float Ridge = 3.75f;
    const float LogRadius = 0.14f;
    const float Eaves = 0.55f;
    const float SnowDepth = 0.62f;
    const float DoorX = -1.15f;
    const float WindowX = 1.0f;

    static readonly Vector3 Wood = Hex(0x7A5236);
    static readonly Vector3 Trim = Hex(0xB8492F);
    static readonly Vector3 LampLight = Hex(0xFFB055);
    static readonly Vector3 Cedar = Hex(0x6B6058);
    static readonly Vector3 Moss = Hex(0x5F6B3E);
    static readonly Vector3 Stone = Hex(0x5E5A5C);

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    /// <param name="snow">Meters of it on the roof. With 0 one can see the shingles.</param>
    /// <param name="foundation">Meters of stone under the logs, for a cabin on a slope.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch>? perches, float snow = SnowDepth,
        float foundation = 0)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            if (foundation > 0) LayFoundation(mesh, foundation);
            StackWalls(stage);
            AddRoof(stage, perches, snow);
            AddDoor(mesh);
            AddWindow(stage, hasSnow: snow > 0);
            AddChimney(stage);
            var radii = new Vector3(HalfWidth * 1.25f, Ridge * 0.72f, HalfWidth * 1.2f);
            stage.Obstacles.Add(new Obstacle(mesh.ToWorld(new(0, Wall * 0.7f, 0)), radii));
        });
    }

    /// <summary>Two courses of fieldstones, and a long one under the doorstep.</summary>
    static void LayFoundation(MeshBuilder mesh, float depth)
    {
        const int courses = 2;
        const float top = 0.02f;            // just inside the lowest logs
        const float thickness = 0.36f;
        float courseHeight = (depth + top) / courses;
        var rng = new Random(7);            // its own, so that nothing else in the scene moves

        // A wall from one corner to the next: along X for the front and the back, along Z for the ends.
        void LayStones(Vector3 from, Vector3 to, int course)
        {
            float length = Vector3.Distance(from, to);
            var along = (to - from) / length;
            var across = new Vector3(along.Z, 0, along.X);
            float place = 0;
            while (place < length)
            {
                float stone = MathF.Min(0.45f + 0.5f * rng.NextSingle(), length - place);
                float bulge = 0.08f * rng.NextSingle();
                var size = along * (stone - 0.02f) + across * (thickness + bulge) + new Vector3(0, courseHeight, 0);
                float height = top - (course + 0.5f) * courseHeight;
                var middle = from + along * (place + stone / 2) + new Vector3(0, height, 0);
                mesh.Box(middle, size, (Stone * 1.25f).Jitter(rng, 0.2f));
                place += stone;
            }
        }

        for (int course = 0; course < courses; course++)
        {
            foreach (int side in new[] { -1, 1 })
            {
                LayStones(new(-HalfWidth, 0, side * HalfDepth), new(HalfWidth, 0, side * HalfDepth), course);
                LayStones(new(side * HalfWidth, 0, -HalfDepth), new(side * HalfWidth, 0, HalfDepth), course);
            }
        }
        mesh.Box(new(DoorX, -depth / 2 - 0.1f, HalfDepth + LogRadius + 0.5f), new(1.3f, depth, 0.8f), Stone * 1.2f);
    }

    static void StackWalls(Stage stage)
    {
        foreach (int side in new[] { -1, 1 })
        {
            LogWall.Add(stage, new(-HalfWidth, -0.1f, side * HalfDepth), new(HalfWidth, -0.1f, side * HalfDepth),
                Wall + 0.1f, LogRadius, Wood);
            // Logs that cross at a corner lie half a log higher. Above the wall they get shorter toward the ridge.
            LogWall.Add(stage, new(side * HalfWidth, 0.03f, -HalfDepth), new(side * HalfWidth, 0.03f, HalfDepth),
                Ridge - 0.2f, LogRadius, Wood, span: height =>
                {
                    float aboveWall = Math.Clamp((height - Wall) / (Ridge - Wall), 0, 1);
                    return (aboveWall / 2, 1 - aboveWall / 2);
                });
        }
    }

    static void AddRoof(Stage stage, List<Perch>? perches, float snowDepth)
    {
        var mesh = stage.Solid;
        float halfLength = HalfWidth + Eaves;
        float slope = (Ridge - Wall) / HalfDepth;
        float reach = HalfDepth + Eaves;

        // A roof as a formula: straight down on both sides of the ridge.
        Vector3 Roof(float u, float v)
        {
            float z = (v * 2 - 1) * reach;
            return new Vector3((u * 2 - 1) * halfLength, Ridge + 0.12f - MathF.Abs(z) * slope, z);
        }

        foreach (float v in new[] { 0f, 1f })
        {
            var thick = new Vector3(0, 0.14f, 0);
            mesh.Quad(Roof(0, 0.5f), Roof(1, 0.5f), Roof(1, v), Roof(0, v), Wood * 0.55f);
            mesh.Quad(Roof(0, v), Roof(1, v), Roof(1, v) + thick, Roof(0, v) + thick, Wood * 0.8f);
            foreach (float u in new[] { 0f, 1f })
            {
                mesh.Quad(Roof(u, 0.5f), Roof(u, v), Roof(u, v) + thick, Roof(u, 0.5f) + thick, Trim);
            }
        }

        if (snowDepth <= 0)
        {
            LayShingles(stage, (u, v) => Roof(u, v) + new Vector3(0, 0.14f, 0));
            return;
        }
        var snow = new SnowBlanket((u, v) => Roof(u, v) + new Vector3(0, 0.12f, 0), snowDepth);
        snow.AddTo(mesh, columns: 22, rows: 22);
        if (perches == null) return;
        for (float u = 0.08f; u < 0.95f; u += 0.105f)
        {
            perches.Add(new Perch(mesh.ToWorld(snow.Top(u, 0.5f)), Vector3.UnitY));
            float down = stage.Between(0.66f, 0.92f);
            perches.Add(new Perch(mesh.ToWorld(snow.Top(u + 0.04f, down)), mesh.ToWorldDir(new(0, 0.5f, 1))));
        }
    }

    /// <summary>Split cedar, row over row from the eaves to the ridge, and moss where it stays damp.</summary>
    static void LayShingles(Stage stage, Func<float, float, Vector3> roof)
    {
        const int rows = 8;                 // on either side of the ridge
        const int columns = 20;
        var thickness = new Vector3(0, 0.05f, 0);
        foreach (int side in new[] { -1, 1 })
        {
            for (int row = 0; row < rows; row++)
            {
                float lower = 0.5f + side * 0.5f * (1 - row / (float)rows);
                float upper = 0.5f + side * 0.5f * MathF.Max(1 - (row + 1.25f) / rows, 0);
                for (int column = 0; column < columns; column++)
                {
                    float left = column / (float)columns;
                    float right = (column + 0.96f) / columns;
                    bool isMossy = Noise(left * 5, row * 0.7f + side) > 0.62f;
                    var color = (isMossy ? Moss : Cedar).Jitter(stage.Rng, 0.16f);
                    stage.Solid.Quad(roof(left, lower) + thickness, roof(right, lower) + thickness, roof(right, upper),
                        roof(left, upper), color);
                    stage.Solid.Quad(roof(left, lower), roof(right, lower), roof(right, lower) + thickness,
                        roof(left, lower) + thickness, color * 0.6f);
                }
            }
        }
    }

    static void AddDoor(MeshBuilder mesh)
    {
        const float front = HalfDepth + LogRadius;
        mesh.Box(new(DoorX, 0.95f, front), new(1.12f, 1.98f, 0.10f), Trim);
        for (int plank = 0; plank < 4; plank++)
        {
            float x = DoorX - 0.345f + plank * 0.23f;
            mesh.Box(new(x, 0.93f, front + 0.04f), new(0.215f, 1.80f, 0.08f), Wood * (0.75f + 0.12f * (plank % 2)));
        }
        mesh.Box(new(DoorX + 0.3f, 0.95f, front + 0.11f), new(0.05f, 0.22f, 0.06f), Hex(0x2A2624));
        mesh.Box(new(DoorX, -0.02f, front + 0.55f), new(1.5f, 0.2f, 1.0f), Wood * 0.8f);
    }

    static void AddWindow(Stage stage, bool hasSnow)
    {
        var mesh = stage.Solid;
        var center = new Vector3(WindowX, 1.18f, HalfDepth + LogRadius);
        mesh.Box(center, new(1.36f, 1.10f, 0.10f), Trim);
        mesh.Glow = 0.95f;
        mesh.Box(center, new(1.12f, 0.86f, 0.14f), LampLight);
        mesh.Glow = 0;
        mesh.Box(center, new(0.06f, 0.86f, 0.18f), Trim);
        mesh.Box(center, new(1.12f, 0.06f, 0.18f), Trim);
        var sill = center + new Vector3(0, -0.56f, 0.13f);
        if (hasSnow)
        {
            var cushion = new SnowBlanket((u, v) => sill + new Vector3(u * 1.5f - 0.75f, 0, v * 0.3f - 0.15f), 0.16f);
            cushion.AddTo(mesh, 8, 5);
        }
        stage.Lamps.Add(new Lamp(mesh.ToWorld(center + new Vector3(0, 0, 0.9f)), LampLight, Power: 5, Reach: 7));
    }

    static void AddChimney(Stage stage)
    {
        var mesh = stage.Solid;
        var middle = new Vector3(1.5f, Ridge + 0.15f, -0.5f);
        mesh.Box(middle, new(0.72f, 1.9f, 0.72f), Stone);
        mesh.Box(middle + new Vector3(0, 0.95f, 0), new(0.86f, 0.12f, 0.86f), Stone * 0.8f);
        stage.Smoke.Add(new SmokeSource(mesh.ToWorld(middle + new Vector3(0, 1.1f, 0)), Size: 0.75f,
            Drift: new(0.35f, 0, 0.05f)));
    }
}
