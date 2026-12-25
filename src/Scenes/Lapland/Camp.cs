using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Lapland;

/// <summary>
/// A shelter, a fire, and coffee on it. Whoever made it has gone to look at the sky, and the jays are waiting for the
/// sausages.
/// </summary>
static class Camp
{
    /// <param name="fireSpot">As (x, z).</param>
    public static void Add(Stage stage, Vector2 fireSpot)
    {
        var fire = stage.OnGround(fireSpot.X, fireSpot.Y);
        var shelter = stage.OnGround(-11.6f, 0.2f);
        LeanTo.Add(stage, shelter, yaw: 28, stage.SideA);
        Campfire.Add(stage, fire);
        HangKettle(stage, fire);
        LayLogSeat(stage, new(-11.6f, 0, 6.2f), yaw: 62);
        LayLogSeat(stage, new(-6.0f, 0, 2.4f), yaw: -58);
        PlantSkis(stage, stage.OnGround(-7.9f, -1.2f));

        // A kelo: a pine that died centuries ago and was too dry and cold to fall over.
        var branches = new List<Perch>();
        BareTree.Add(stage, stage.OnGround(-16.6f, -1.8f), height: 9.5f, Hex(0x8C8680), branches, snow: 0.7f);
        // A fifth of them will do, or the whole flock would sit here and leave the fire alone.
        stage.SideA.AddRange(branches.Where((_, i) => i % 5 == 0));
        GroundPerches.Add(stage, stage.SideA, minX: -12.5f, maxX: -3, minZ: 7.3f, maxZ: 10.2f, count: 14, gap: 1.0f);
    }

    /// <summary>
    /// A coffee pot on a slanted pole, which rests in the fork of a branch. Coffee is the reason why people go outdoors
    /// here.
    /// </summary>
    static void HangKettle(Stage stage, Vector3 fire)
    {
        var mesh = stage.Solid;
        var foot = fire + new Vector3(2.0f, -0.1f, 0.5f);
        var tip = fire + new Vector3(0.05f, 2.15f, 0.05f);
        var soot = Hex(0x2B2A2E);
        var wood = Hex(0x6E5038);
        mesh.Tube(foot, tip, 0.05f, 0.03f, 6, wood);
        var fork = Vector3.Lerp(foot, tip, 0.40f) - new Vector3(0, 0.07f, 0);
        mesh.Tube(fork with { Y = fire.Y - 0.2f }, fork, 0.045f, 0.04f, 6, wood * 0.8f);
        foreach (int side in new[] { -1, 1 })
            mesh.Tube(fork, fork + new Vector3(0, 0.24f, side * 0.13f), 0.035f, 0.022f, 5, wood * 0.8f);
        // A stone on the lower end, or the pot would tip it over.
        mesh.Blob(foot + new Vector3(0, 0.12f, 0), new(0.24f, 0.17f, 0.20f), detail: 1, lumpiness: 0.25f, seed: 5,
            _ => Hex(0x75727A));

        var handle = Vector3.Lerp(foot, tip, 0.93f);
        var pot = handle - new Vector3(0, 0.72f, 0);
        mesh.Tube(handle, pot + new Vector3(0, 0.36f, 0), 0.012f, 0.012f, 3, soot);
        AddBail(mesh, pot + new Vector3(0, 0.14f, 0), radius: 0.17f, height: 0.23f, soot);
        mesh.Tube(pot - new Vector3(0, 0.18f, 0), pot + new Vector3(0, 0.16f, 0), 0.21f, 0.15f, 10, soot);
        mesh.Tube(pot + new Vector3(0, 0.16f, 0), pot + new Vector3(0, 0.24f, 0), 0.15f, 0.03f, 10, soot * 1.4f);
        mesh.Tube(pot + new Vector3(0.14f, -0.06f, 0), pot + new Vector3(0.36f, 0.13f, 0), 0.05f, 0.025f, 6, soot);
    }

    /// <summary>The wire handle that stands in an arch over a pot.</summary>
    static void AddBail(MeshBuilder mesh, Vector3 middle, float radius, float height, Vector3 color)
    {
        const int pieces = 8;
        Vector3 Point(int piece)
        {
            float angle = piece * MathF.PI / pieces;
            return middle + new Vector3(MathF.Cos(angle) * radius, MathF.Sin(angle) * height, 0);
        }
        for (int i = 0; i < pieces; i++)
            mesh.Tube(Point(i), Point(i + 1), 0.012f, 0.012f, 4, color);
    }

    static void LayLogSeat(Stage stage, Vector3 at, float yaw)
    {
        const float halfLength = 1.05f;
        const float radius = 0.24f;
        var mesh = stage.Solid;
        mesh.At(stage.OnGround(at.X, at.Z), yaw, scale: 1, () =>
        {
            mesh.Tube(new(-halfLength, radius * 0.8f, 0), new(halfLength, radius * 0.8f, 0), radius, radius, 9,
                Hex(0x76553C));
            var snow = new SnowBlanket(
                (u, v) => new Vector3((u * 2 - 1) * halfLength * 0.96f, radius * 1.55f, (v - 0.5f) * 0.44f), 0.17f);
            snow.AddTo(mesh, columns: 10, rows: 6);
            foreach (float u in new[] { 0.18f, 0.5f, 0.82f })
                stage.SideA.Add(new Perch(mesh.ToWorld(snow.Top(u, 0.5f)), Vector3.UnitY));
        });
    }

    static void PlantSkis(Stage stage, Vector3 at)
    {
        var mesh = stage.Solid;
        foreach (int side in new[] { -1, 1 })
        {
            var foot = at + new Vector3(side * 0.16f, -0.3f, 0);
            var shoulder = at + new Vector3(side * 0.24f, 2.05f, -0.10f);
            var tip = shoulder + new Vector3(side * 0.02f, 0.24f, 0.16f);
            var halfWidth = new Vector3(0.075f, 0, 0);
            mesh.Quad(foot - halfWidth, foot + halfWidth, shoulder + halfWidth, shoulder - halfWidth, Hex(0xC23A2C));
            mesh.Tri(shoulder - halfWidth, shoulder + halfWidth, tip, Hex(0xC23A2C));
            stage.SideA.Add(new Perch(tip, Vector3.UnitY));

            var pole = at + new Vector3(side * 0.62f, -0.2f, 0.25f);
            mesh.Tube(pole, pole + new Vector3(side * 0.10f, 1.65f, -0.1f), 0.02f, 0.02f, 4, Hex(0xC8A878));
        }
    }
}
