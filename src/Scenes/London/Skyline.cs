using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.London;

/// <summary>What one sees over the garden walls: the railway, more roofs, a church, a gasholder, and trees.</summary>
static class Skyline
{
    static readonly Vector3 Stone = Hex(0xC4B9A4);
    static readonly Vector3 Lead = Hex(0x8492A0);
    static readonly Vector3 Slate = Hex(0x747D8A);

    public static void Add(Stage stage)
    {
        // Nobody sees the shadow of a church two streets away, so the sun does not have to look at any of this.
        stage.WithoutShadows(() =>
        {
            AddChurch(stage, new(-14, 0, -112));
            AddGasholder(stage, new(24, 0, -128), radius: 15, height: 37);
            AddRow(stage, new(-70, 0, -88), new(70, 0, -96), houses: 26);
            AddRow(stage, new(-66, 0, -46), new(-27, 0, -41), houses: 8);
            RailwayViaduct.Add(stage, z: -66, height: 11.5f, halfLength: 86, secondsBetweenTrains: 34);
            PlantTrees(stage);
        });
    }

    static void PlantTrees(Stage stage)
    {
        Vector3[] greens = [Hex(0x6D9446), Hex(0x7FA350), Hex(0x5B8440), Hex(0x8DAA58)];
        stage.WithoutHiddenSides(() =>
        {
            (float X, float Z, float Height)[] trees =
            [
                (-24, -29, 7), (-19.5f, -35, 6), (-14, -27, 5.2f), (-9.5f, -36, 6.5f), (-4.5f, -40, 7), (-31, -34, 8),
                (-2, -50, 8), (-13, -52, 7), (-22, -54, 8), (-37, -27, 8), (-18, -80, 13), (-7, -82, 12),
                (-30, -84, 14),
                (4, -80, 14), (-43, -78, 13), (-52, -58, 10),
            ];
            foreach (var (x, z, height) in trees)
                LeafTree.Add(stage, stage.OnGround(x, z), height, greens, perches: null, spread: 0.32f, heaps: 6);
        });
        // Nobody flies that far back, and every obstacle costs time for every bird.
        stage.Obstacles.Clear();
    }

    /// <summary>A tower with a spire of stone, and a clock that is right twice a day.</summary>
    static void AddChurch(Stage stage, Vector3 foot)
    {
        const float half = 3.2f;
        const float tower = 19;
        const float spire = 21;
        var mesh = stage.Solid;
        Vector3 At(float x, float y, float z) => foot + new Vector3(x, y, z);
        mesh.Box(At(0, tower / 2, 0), new(half * 2, tower, half * 2), Stone);
        foreach (float height in new[] { tower * 0.55f, tower * 0.80f, tower })
            mesh.Box(At(0, height, 0), new(half * 2 + 0.6f, 0.5f, half * 2 + 0.6f), Stone * 1.08f);
        mesh.Tube(At(0, tower, 0), At(0, tower + spire, 0), half * 1.02f, 0.08f, 8, Stone * 0.97f);
        mesh.Tube(At(0, tower + spire, 0), At(0, tower + spire + 2, 0), 0.10f, 0.10f, 4, Hex(0xC9A348));
        foreach (int side in new[] { -1, 1 })
        {
            mesh.Tube(At(side * half, tower, half), At(side * half, tower + 3.6f, half), 0.6f, 0, 6, Stone);
            // Openings for the bells, so tall and dark that one can almost hear them.
            mesh.Box(At(side * 1.1f, tower * 0.90f, half), new(1.1f, 2.6f, 0.2f), Hex(0x4A4A50));
        }
        mesh.Tube(At(0, tower * 0.67f, half), At(0, tower * 0.67f, half + 0.15f), 1.35f, 1.35f, 18, Hex(0xF2EEE0));
        // The nave, with its long roof.
        mesh.Box(At(10, 4.5f, 0), new(17, 9, 8), Stone * 0.95f);
        mesh.Quad(At(1.5f, 9, 4.4f), At(18.5f, 9, 4.4f), At(18.5f, 14, 0), At(1.5f, 14, 0), Lead);
    }

    /// <summary>
    /// The gas for a whole district used to be kept in one enormous upside-down bucket that rose and sank inside this
    /// cage. The bucket is gone; the cage was too beautiful to take down.
    /// </summary>
    static void AddGasholder(Stage stage, Vector3 foot, float radius, float height)
    {
        const int posts = 18;
        var mesh = stage.Solid;
        var iron = Hex(0x5F7280);
        for (int i = 0; i < posts; i++)
        {
            float angle = i * MathF.Tau / posts;
            float next = (i + 1) * MathF.Tau / posts;
            mesh.Tube(foot + OnCircle(angle, radius), foot + OnCircle(angle, radius, height), 0.42f, 0.30f, 5, iron);
            foreach (float share in new[] { 0.34f, 0.67f, 1 })
                mesh.Tube(foot + OnCircle(angle, radius, height * share), foot + OnCircle(next, radius, height * share),
                    0.30f, 0.30f, 4, iron, caps: false);
            foreach (float share in new[] { 0.34f, 0.67f })
            {
                float above = share + 0.33f;
                mesh.Tube(foot + OnCircle(angle, radius, height * share), foot + OnCircle(next, radius, height * above),
                    0.10f, 0.10f, 3, iron, caps: false);
                mesh.Tube(foot + OnCircle(next, radius, height * share), foot + OnCircle(angle, radius, height * above),
                    0.10f, 0.10f, 3, iron, caps: false);
            }
        }
    }

    /// <summary>More of the same houses, but from here one cannot count the bricks.</summary>
    static void AddRow(Stage stage, Vector3 from, Vector3 to, int houses)
    {
        var mesh = stage.Solid;
        float yaw = MathF.Atan2(from.Z - to.Z, to.X - from.X) * 180 / MathF.PI;
        float width = Vector3.Distance(from, to) / houses;
        Vector3[] bricks = [Hex(0xA98C64), Hex(0xA5684E), Hex(0xB59A74), Hex(0x9A7F5C)];
        for (int i = 0; i < houses; i++)
        {
            var foot = Vector3.Lerp(from, to, (i + 0.5f) / houses);
            foot.Y = stage.Ground(foot.X, foot.Z);
            var brick = bricks[stage.Rng.Next(bricks.Length)].Jitter(stage.Rng, 0.08f);
            bool isLast = i == houses - 1;
            mesh.At(foot, yaw, scale: 1, () =>
            {
                AddFarHouse(stage, width, brick);
                if (isLast) AddEndWall(mesh, width / 2, brick);
            });
        }
    }

    const float FarEaves = 6.2f;
    const float FarRidge = 9;

    static void AddFarHouse(Stage stage, float width, Vector3 brick)
    {
        var mesh = stage.Solid;
        const float ridge = FarRidge;
        float half = width / 2;
        mesh.Box(new(0, FarEaves / 2 - 1, -4), new(width, FarEaves + 2, 8), brick);
        var slate = Slate.Jitter(stage.Rng, 0.10f);
        foreach (float gutter in new[] { 0.3f, -8.3f })
            mesh.Quad(new(-half, FarEaves, gutter), new(half, FarEaves, gutter), new(half, ridge, -4),
                new(-half, ridge, -4), slate);
        foreach (float x in new[] { -half * 0.45f, half * 0.45f })
        {
            mesh.Box(new(x, 4.6f, 0.03f), new(1.35f, 1.8f, 0.08f), Hex(0xE8E8E2));
            mesh.Box(new(x, 4.6f, 0.06f), new(1.05f, 1.5f, 0.08f), Hex(0x6E8290));
        }
        mesh.Box(new(-half, ridge + 0.5f, -4), new(2.2f, 2.8f, 0.9f), brick * 0.9f);
        for (int pot = 0; pot < 4; pot++)
            mesh.Tube(new(-half + (pot - 1.5f) * 0.5f, ridge + 1.9f, -4),
                new(-half + (pot - 1.5f) * 0.5f, ridge + 2.7f, -4),
                0.18f, 0.15f, 5, Hex(0xBF7550).Jitter(stage.Rng, 0.15f));
    }

    /// <summary>
    /// The right-hand end of a row, where one sees the side of a house: the triangle under the roof, a chimney that
    /// climbs up the wall, and two small windows.
    /// </summary>
    static void AddEndWall(MeshBuilder mesh, float x, Vector3 brick)
    {
        mesh.Tri(new(x, FarEaves, 0), new(x, FarEaves, -8), new(x, FarRidge - 0.05f, -4), brick);
        foreach (float gutter in new[] { 0.3f, -8.3f })     // the white boards along the edge of the roof
            mesh.Tube(new(x, FarEaves, gutter), new(x, FarRidge, -4), 0.13f, 0.13f, 4, Hex(0xE8E8E2));
        mesh.Box(new(x, FarRidge / 2, -4), new(0.8f, FarRidge + 4.2f, 1.7f), brick * 0.93f);
        foreach (float z in new[] { -1.7f, -6.3f })
        {
            mesh.Box(new(x + 0.03f, 4.6f, z), new(0.08f, 1.6f, 1.05f), Hex(0xE8E8E2));
            mesh.Box(new(x + 0.06f, 4.6f, z), new(0.08f, 1.3f, 0.75f), Hex(0x6E8290));
        }
    }
}
