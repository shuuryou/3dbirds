using System.Numerics;
using Birds3D.Cameos.Tea;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.London;

/// <summary>
/// The lawn in front, where tea is taken: a small house with its kettle always on, a table for one, and between them
/// nothing worse than a garden hose.
/// </summary>
static class TeaLawn
{
    const float ForTortoises = 0.57f;       // the house and the table are drawn for people, and built this much smaller
    const float HouseYaw = 54;              // degrees; the door looks to the right, and a little toward us
    const float HouseWidth = 2.7f;
    const float HouseLength = 2.7f;
    const float TableHeight = 1.0f;

    static readonly Vector2 House = new(-6.4f, 11.7f);
    static readonly Vector2 Table = new(2.75f, 13.4f);
    static readonly Vector3 White = Hex(0xEFEDE4);

    /// <summary>For the cameo, which is about somebody who has to get from one end to the other.</summary>
    public static readonly TeaWalk Walk = new(
        [House, new(-5.2f, 12.55f), new(-3.9f, 13.2f), new(-2.4f, 13.6f), new(-0.6f, 13.7f), new(0.9f, 13.6f)],
        HoseX: -2.2f);

    /// <summary>Where the guest sits.</summary>
    public static Vector3 TableTop(Stage stage) =>
        stage.OnGround(Table.X, Table.Y) + new Vector3(0, TableHeight + 0.045f, 0) * ForTortoises;

    public static void Add(Stage stage)
    {
        BuildHouse(stage);
        LayTable(stage);
        LayHose(stage);
        SetUpCroquet(stage);
        AddDeckchair(stage, stage.OnGround(5.9f, 11.4f), yaw: -28);
    }

    /// <summary>
    /// A garden house with a chimney, for somebody who is wider than tall. The doorway is only a black shape on the
    /// wall. Whoever comes out of it was inside the walls before, where nobody could see him.
    /// </summary>
    static void BuildHouse(Stage stage)
    {
        var mesh = stage.Solid;
        const float eaves = 2.15f;
        const float ridge = 3.25f;
        const float half = HouseWidth / 2;
        const float front = HouseLength / 2;
        var boards = Hex(0xD9E3DC);
        mesh.At(stage.OnGround(House.X, House.Y), HouseYaw, ForTortoises, () =>
        {
            mesh.Box(new(0, eaves / 2 - 0.1f, 0), new(HouseWidth, eaves + 0.2f, HouseLength), boards * 0.85f);
            const int rows = 12;
            for (int row = 0; row < rows; row++)
            {
                float low = eaves * row / rows;
                float high = eaves * (row + 1) / rows;
                var paint = boards.Jitter(stage.Rng, 0.04f);
                foreach (int end in new[] { -1, 1 })
                {
                    float z = end * front;
                    mesh.Quad(new(-half, low, z + end * 0.04f), new(half, low, z + end * 0.04f),
                        new(half, high, z + end * 0.01f),
                        new(-half, high, z + end * 0.01f), paint);
                    float x = end * half;
                    mesh.Quad(new(x + end * 0.04f, low, -front), new(x + end * 0.04f, low, front),
                        new(x + end * 0.01f, high, front),
                        new(x + end * 0.01f, high, -front), paint);
                }
            }
            foreach (int end in new[] { -1, 1 })
                mesh.Tri(new(-half, eaves, end * front), new(half, eaves, end * front), new(0, ridge, end * front),
                    boards);
            AddSlates(stage, half, front, eaves, ridge);
            AddDoorway(mesh, new(0, 0, front + 0.05f));
            ChimneyStack.Add(stage, new(-0.55f, 2.2f, -0.55f), pots: 1, height: 1.35f, Hex(0xA05A42), Hex(0x9A8E78),
                perches: null,
                smoking: 0);
        });
        stage.Obstacles.Add(new Obstacle(stage.OnGround(House.X, House.Y) + new Vector3(0, 0.8f, 0),
            new(1.1f, 1.1f, 1.1f)));
    }

    static void AddSlates(Stage stage, float half, float front, float eaves, float ridge)
    {
        const int rows = 8;
        const int slates = 8;
        const float overhang = 0.18f;
        Vector3 On(int side, float along, float up, float lift) => new(
            side * (half + overhang) * (1 - up), float.Lerp(eaves - 0.14f, ridge + 0.03f, up) + lift,
            along * (front + overhang));
        foreach (int side in new[] { -1, 1 })
        {
            stage.Solid.Quad(On(side, -1, 0, -0.03f), On(side, 1, 0, -0.03f), On(side, 1, 1, -0.03f),
                On(side, -1, 1, -0.03f), Hex(0x33373E));
            for (int row = 0; row < rows; row++)
            {
                for (int i = 0; i < slates; i++)
                {
                    float from = i * 2f / slates - 1;
                    float to = (i + 1) * 2f / slates - 1;
                    stage.Solid.Quad(On(side, from, row / (float)rows, 0.035f), On(side, to, row / (float)rows, 0.035f),
                        On(side, to, (row + 1f) / rows, 0), On(side, from, (row + 1f) / rows, 0),
                        Hex(0x6C7480).Jitter(stage.Rng, 0.13f));
                }
            }
            foreach (int end in new[] { -1, 1 })
                stage.Solid.Tube(On(side, end, 0, 0), On(side, end, 1, 0), 0.055f, 0.055f, 4, White, caps: false);
        }
    }

    /// <summary>An arch as wide as a tortoise and as high as a teapot on top of one.</summary>
    static void AddDoorway(MeshBuilder mesh, Vector3 sill)
    {
        const float radius = 0.92f;
        const float straight = 1.15f;
        const int pieces = 14;
        Vector3 Rim(int i, float size, float forward)
        {
            float angle = i * MathF.PI / pieces;
            return sill + new Vector3(MathF.Cos(angle) * size, straight + MathF.Sin(angle) * size, forward);
        }
        void Fill(float size, float forward, Vector3 color)
        {
            var middle = sill + new Vector3(0, straight, forward);
            for (int i = 0; i < pieces; i++)
                mesh.Tri(middle, Rim(i, size, forward), Rim(i + 1, size, forward), color);
            mesh.Quad(sill + new Vector3(-size, 0, forward), sill + new Vector3(size, 0, forward),
                sill + new Vector3(size, straight, forward), sill + new Vector3(-size, straight, forward), color);
        }
        Fill(radius + 0.13f, 0.01f, White);
        Fill(radius, 0.03f, Hex(0x1A1512));
        mesh.Box(sill + new Vector3(0, 0.02f, 0.30f), new(2.1f, 0.06f, 0.6f), Hex(0xB9AD98));
    }

    static void LayTable(Stage stage)
    {
        var mesh = stage.Solid;
        var iron = Hex(0x40665A);
        var foot = Vector3.Zero;
        var top = new Vector3(0, TableHeight, 0);
        mesh.At(stage.OnGround(Table.X, Table.Y), yawDegrees: 0, ForTortoises, () =>
        {
            for (int i = 0; i < 3; i++)
            {
                var toe = foot + OnCircle(0.5f + i * MathF.Tau / 3, 0.52f);
                mesh.Hose([toe, foot + OnCircle(0.5f + i * MathF.Tau / 3, 0.16f, 0.45f),
                    top + OnCircle(0.5f + i * MathF.Tau / 3, 0.42f, -0.03f)],
                    [0.035f, 0.030f, 0.030f], sides: 6, iron);
            }
            mesh.Tube(top - new Vector3(0, 0.03f, 0), top + new Vector3(0, 0.02f, 0), 0.78f, 0.78f, 24, iron * 1.1f);
            // A white cloth, laid corner forward, as one does for guests.
            const float cloth = 0.80f;
            const float drop = 0.42f;
            var linen = Hex(0xF6F3EA);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * MathF.Tau / 4 + 0.3f;
                var corner = top + OnCircle(angle, cloth, 0.04f);
                var next = top + OnCircle(angle + MathF.Tau / 4, cloth, 0.04f);
                mesh.Tri(top + new Vector3(0, 0.04f, 0), corner, next, linen);
                var tip = (corner + next) / 2 + OnCircle(angle + MathF.Tau / 8, 0.16f, -drop);
                mesh.Tri(corner, next, tip, linen * 0.96f);
            }
        });
        stage.Obstacles.Add(new Obstacle(TableTop(stage), new(0.6f, 0.6f, 0.6f)));
    }

    /// <summary>
    /// From the tap on the garden wall all the way across the lawn. Somebody meant to roll it up. The last part has to
    /// lie where <see cref="Walk"/> says that it lies.
    /// </summary>
    static void LayHose(Stage stage)
    {
        const float radius = 0.032f;
        const int pointsPerCorner = 2;      // more points make rounder bends
        var brass = Hex(0xC79B3E);
        var tap = Terrace.TapOnWall(stage);
        AddTap(stage, tap, brass);

        Vector2[] line =
            [new(2.62f, -2.60f), new(1.7f, -0.8f), new(1.6f, 1.6f), new(0.1f, 3.3f), new(-2.3f, 4.5f),
                new(-2.9f, 6.3f), new(-1.9f, 7.9f), new(-2.8f, 9.8f), new(-2.5f, 11.9f), new(-2.2f, 13.6f),
                new(-2.5f, 14.8f), new(-1.6f, 15.4f), new(-0.9f, 15.0f)];
        var up = new Vector3(0, radius, 0);
        Vector3[] corners = [tap.Mouth, .. line.Select(place => stage.OnGround(place.X, place.Y) + up)];
        var path = new Vector3[(corners.Length - 1) * pointsPerCorner + 1];
        for (int i = 0; i < path.Length; i++)
            path[i] = PointOnCurve(corners, i / (float)pointsPerCorner);
        stage.Solid.Hose(path, [.. path.Select(_ => radius)], sides: 7, Hex(0x3B7A4E));
        stage.Solid.Tube(path[^1], path[^1] + new Vector3(0.22f, 0.01f, -0.07f), 0.04f, 0.02f, 8, brass);
    }

    /// <summary>A pipe out of the ground, and at its end a tap with a handle.</summary>
    static void AddTap(Stage stage, WallTap tap, Vector3 brass)
    {
        var mesh = stage.Solid;
        var bend = tap.Mouth - tap.Outward * 0.14f + new Vector3(0, 0.12f, 0);
        var valve = tap.Mouth + new Vector3(0, 0.12f, 0);
        var sideways = Vector3.Cross(tap.Outward, Vector3.UnitY) * 0.09f;
        mesh.Tube(bend - new Vector3(0, tap.Height + 0.3f, 0), bend, 0.028f, 0.028f, 6, Hex(0x7E8488));
        mesh.Tube(bend, valve, 0.030f, 0.036f, 6, brass);
        mesh.Tube(valve, tap.Mouth, 0.036f, 0.042f, 6, brass);
        mesh.Tube(valve, valve + new Vector3(0, 0.09f, 0), 0.016f, 0.016f, 5, brass);
        mesh.Tube(valve + new Vector3(0, 0.09f, 0) - sideways, valve + new Vector3(0, 0.09f, 0) + sideways, 0.020f,
            0.020f, 5, Hex(0xB8412F));
    }

    static void SetUpCroquet(Stage stage)
    {
        var mesh = stage.Solid;
        foreach (var (x, z) in new[] { (-0.4f, 8.8f), (6.2f, 14.0f) })
        {
            var foot = stage.OnGround(x, z);
            mesh.Hose([foot + new Vector3(-0.15f, -0.1f, 0), foot + new Vector3(-0.15f, 0.28f, 0),
                foot + new Vector3(0, 0.38f, 0),
                foot + new Vector3(0.15f, 0.28f, 0), foot + new Vector3(0.15f, -0.1f, 0)],
                [0.018f, 0.018f, 0.018f, 0.018f, 0.018f], sides: 6, White);
        }
        foreach (var (x, z, color) in new[] { (0.7f, 7.4f, 0xC8372Eu), (-1.5f, 8.9f, 0x2F62B0u),
            (5.1f, 14.4f, 0xE6BE3Au) })
            mesh.Ball(stage.OnGround(x, z) + new Vector3(0, 0.07f, 0), new(0.08f), detail: 2, Hex(color));
    }

    static void AddDeckchair(Stage stage, Vector3 foot, float yaw)
    {
        var mesh = stage.Solid;
        var wood = Hex(0xB98A56);
        mesh.At(foot, yaw, scale: 1, () =>
        {
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 0.42f;
                mesh.Tube(new(x, 0, 0.62f), new(x, 1.15f, -0.52f), 0.03f, 0.03f, 5, wood);
                mesh.Tube(new(x * 0.9f, 0, -0.55f), new(x * 0.9f, 0.52f, 0.60f), 0.03f, 0.03f, 5, wood);
            }
            const int stripes = 7;
            const int rows = 6;
            Vector3 Canvas(float across, float down) => new(
                (across - 0.5f) * 0.78f, float.Lerp(1.12f, 0.50f, down) - 0.34f * MathF.Sin(down * MathF.PI),
                float.Lerp(-0.50f, 0.58f, down));
            for (int stripe = 0; stripe < stripes; stripe++)
            {
                for (int row = 0; row < rows; row++)
                {
                    float left = stripe / (float)stripes;
                    float right = (stripe + 1f) / stripes;
                    mesh.Quad(Canvas(left, row / (float)rows), Canvas(right, row / (float)rows),
                        Canvas(right, (row + 1f) / rows),
                        Canvas(left, (row + 1f) / rows), stripe % 2 == 0 ? Hex(0x3C7FA6) : Hex(0xF3EFE2));
                }
            }
        });
    }
}
