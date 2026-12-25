using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Kyoto;

/// <summary>A small hall beside the pond: vermilion posts, white plaster, and rather a lot of roof.</summary>
static class TempleHall
{
    const float Platform = 0.95f;           // meters, height of the stone base
    const float WallHeight = 2.75f;
    const float HalfWall = 2.35f;
    const float HalfVeranda = 3.35f;

    static readonly Vector3 Vermilion = Hex(0xC9442C);
    static readonly Vector3 Plaster = Hex(0xF3EEE2);
    static readonly Vector3 Stone = Hex(0xA9A59A);
    static readonly Vector3 Lattice = Hex(0x4A342A);
    static readonly Vector3 Green = Hex(0x3F6B52);
    static readonly Vector3 Gold = Hex(0xD9A73C);

    static readonly CurvedRoof Roof = new(Eave: 4.75f, Top: 0.12f, Height: 2.9f, Lift: 0.75f, Wall: HalfWall);

    public static void Add(Stage stage, Vector3 at, float yaw, List<Perch> perches)
    {
        var mesh = stage.Solid;
        mesh.At(at, yaw, scale: 1, () =>
        {
            AddBase(mesh);
            for (int side = 0; side < 4; side++)
                mesh.At(Matrix4x4.CreateRotationY(side * MathF.Tau / 4), () => AddFront(mesh, hasStairs: side == 0));
            mesh.At(Matrix4x4.CreateTranslation(0, Platform + WallHeight, 0), () => Roof.Add(mesh));
            AddJewel(mesh);
        });

        var place = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        var onRoof = Matrix4x4.CreateTranslation(0, Platform + WallHeight, 0) * place;
        Roof.RowAlongEdge(onRoof).AddPerches(perches, gap: 0.52f);
        AddRoofPerches(perches, onRoof);
        AddRailPerches(perches, place);
        stage.Obstacles.Add(new Obstacle(at + new Vector3(0, 3.4f, 0), new(4.4f, 3.4f, 4.4f)));
    }

    static void AddBase(MeshBuilder mesh)
    {
        mesh.Box(new(0, Platform / 2 - 0.3f, 0), new(7.4f, Platform + 0.4f, 7.4f), Stone);
        mesh.Box(new(0, Platform - 0.05f, 0), new(7.7f, 0.14f, 7.7f), Stone * 1.12f);
        mesh.Box(new(0, Platform + WallHeight / 2, 0), new(HalfWall * 1.9f, WallHeight, HalfWall * 1.9f), Plaster);
    }

    /// <summary>One of the four sides, seen from the outside: three bays between four posts.</summary>
    static void AddFront(MeshBuilder mesh, bool hasStairs)
    {
        const float bay = HalfWall * 2 / 3;
        const float top = Platform + WallHeight;
        for (int post = 0; post < 4; post++)
        {
            float x = -HalfWall + post * bay;
            mesh.Tube(new(x, Platform, HalfWall), new(x, top, HalfWall), 0.15f, 0.14f, 10, Vermilion);
            // The bracket that carries the eaves.
            mesh.Box(new(x, top - 0.12f, HalfWall + 0.10f), new(0.62f, 0.18f, 0.36f), Vermilion);
            mesh.Box(new(x, top - 0.30f, HalfWall + 0.06f), new(0.34f, 0.18f, 0.30f), Green);
        }
        foreach (float y in new[] { Platform + 0.10f, Platform + 2.05f, top - 0.02f })
            mesh.Box(new(0, y, HalfWall + 0.02f), new(HalfWall * 2 + 0.3f, 0.18f, 0.16f), Vermilion);

        AddDoors(mesh, bay);
        foreach (int side in new[] { -1, 1 })
            AddWindow(mesh, new(side * bay, Platform + 1.15f, HalfWall));
        AddRailing(mesh, hasStairs);
        if (hasStairs) AddStairs(mesh);
    }

    static void AddDoors(MeshBuilder mesh, float bay)
    {
        mesh.Box(new(0, Platform + 1.05f, HalfWall - 0.02f), new(bay - 0.2f, 1.85f, 0.08f), Lattice);
        for (int i = 0; i < 9; i++)
        {
            float x = (i - 4) * (bay - 0.3f) / 9;
            mesh.Box(new(x, Platform + 1.30f, HalfWall + 0.04f), new(0.045f, 1.25f, 0.04f), Hex(0x9A6E48));
        }
        for (int i = 0; i < 4; i++)
        {
            float up = Platform + 0.78f + i * 0.37f;
            mesh.Box(new(0, up, HalfWall + 0.05f), new(bay - 0.24f, 0.05f, 0.04f), Gold * 0.8f);
        }
    }

    /// <summary>Upright green bars, close together: they let in air but hardly any rain.</summary>
    static void AddWindow(MeshBuilder mesh, Vector3 at)
    {
        mesh.Box(at, new(1.02f, 1.05f, 0.08f), Lattice * 0.8f);
        for (int i = 0; i < 7; i++)
            mesh.Box(at + new Vector3((i - 3) * 0.14f, 0, 0.06f), new(0.075f, 1.0f, 0.06f), Green);
    }

    static void AddRailing(MeshBuilder mesh, bool hasGate)
    {
        const float gate = 0.95f;
        foreach (int side in new[] { -1, 1 })
        {
            float inner = hasGate ? gate : 0;
            float length = HalfVeranda - inner;
            float middle = side * (inner + length / 2);
            foreach (float y in new[] { 0.22f, 0.45f, 0.72f })
                mesh.Box(new(middle, Platform + y, HalfVeranda), new(length + 0.12f, 0.07f, 0.09f), Vermilion);
            for (int post = 0; post <= 3; post++)
            {
                float x = side * (inner + length * post / 3);
                bool isTall = post is 0 or 3;
                mesh.Box(new(x, Platform + 0.42f, HalfVeranda), new(0.11f, isTall ? 0.95f : 0.62f, 0.11f), Vermilion);
                if (isTall) mesh.Ball(new(x, Platform + 0.97f, HalfVeranda), new(0.08f), detail: 1, Gold);
            }
        }
    }

    static void AddStairs(MeshBuilder mesh)
    {
        const int steps = 5;
        for (int i = 0; i < steps; i++)
        {
            float height = Platform * (steps - i) / (steps + 0.5f);
            mesh.Box(new(0, height / 2 - 0.2f, 3.9f + i * 0.34f), new(1.9f, height + 0.4f, 0.36f),
                Stone * (1.08f - 0.03f * i));
        }
    }

    /// <summary>The top of the roof, where it would leak: a bronze bowl, and on it a jewel in the shape of a flame.
    /// </summary>
    static void AddJewel(MeshBuilder mesh)
    {
        float top = Platform + WallHeight + Roof.Height;
        mesh.Box(new(0, top + 0.05f, 0), new(0.75f, 0.32f, 0.75f), Hex(0x5C6B62));
        mesh.Ball(new(0, top + 0.28f, 0), new(0.34f, 0.17f, 0.34f), detail: 2, Hex(0x6B7C70));
        mesh.Ball(new(0, top + 0.62f, 0), new(0.25f, 0.24f, 0.25f), detail: 2, Gold);
        mesh.Tube(new(0, top + 0.78f, 0), new(0, top + 1.12f, 0), 0.13f, 0.01f, 8, Gold, caps: false);
    }

    /// <summary>On the tiles of the side that faces us.</summary>
    static void AddRoofPerches(List<Perch> perches, Matrix4x4 onRoof)
    {
        (float Across, float Down)[] spots =
        [
            (-0.6f, 0.70f), (-0.25f, 0.74f), (0.1f, 0.68f), (0.45f, 0.72f), (0.72f, 0.66f), (-0.4f, 0.50f),
            (0, 0.46f), (0.4f, 0.52f), (-0.7f, 0.42f), (0.65f, 0.36f), (0.1f, 0.28f),
        ];
        var outward = Vector3.Normalize(Vector3.TransformNormal(new(0, 0.6f, 1), onRoof));
        foreach (var (across, down) in spots)
        {
            var spot = Roof.PointOn(across, down) + new Vector3(0, 0.05f, 0);
            perches.Add(new Perch(Vector3.Transform(spot, onRoof), outward));
        }
    }

    static void AddRailPerches(List<Perch> perches, Matrix4x4 place)
    {
        var facing = Vector3.TransformNormal(Vector3.UnitZ, place);
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 Point(float x) => Vector3.Transform(new Vector3(side * x, Platform + 0.755f, HalfVeranda), place);
            new PerchRow([Point(1.15f), Point(3.1f)], facing).AddPerches(perches, gap: 0.5f);
        }
    }
}
