using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Castle;

/// <summary>What lies below: woods on the slopes, a river, and a village where somebody is still awake.</summary>
static class Valley
{
    static readonly Vector3 Fir = Hex(0x33493F);
    static readonly Vector3 LampLight = Hex(0xFFB45A);

    public static void Add(Stage stage)
    {
        stage.Water = new Water(Crag.River, Hex(0x1C2C40), Chop: 0.55f, Sheen: 0.55f,
            Area: (new(-170, -170), new(170, -80)));
        PlantFirsBelowTheRim(stage);
        BuildVillage(stage);
        BuildOtherCastle(stage);
        stage.WithoutShadows(() => CoverSlopes(stage));
        LayMist(stage);
    }

    /// <summary>
    /// They stand on the steep side of the rock, and only the tops look over the edge. That is the cheapest way
    /// there is to show a drop: something tall that comes up from below.
    /// </summary>
    static void PlantFirsBelowTheRim(Stage stage)
    {
        for (int i = 0; i < 34; i++)
        {
            bool isLeft = i % 2 == 0;
            float x = isLeft ? stage.Between(-38, -7.5f) : stage.Between(9.5f, 40);
            float z = stage.Between(-26, -13);
            var foot = stage.OnGround(x, z);
            float overTheEdge = stage.Between(1.5f, 6.5f) * SmoothStep(5, 16, MathF.Abs(x));
            Conifer.Add(stage, foot, MathF.Max(overTheEdge - foot.Y, 6), snow: 0, green: Fir);
        }
    }

    static void CoverSlopes(Stage stage)
    {
        Canopy.Add(stage, new(-92, 0, -112), new(62, 9, 50), crown: 5, Hex(0x1E3034), Hex(0x55706C), 84, 14);
        Canopy.Add(stage, new(88, 0, -112), new(62, 8, 50), crown: 5, Hex(0x1E3034), Hex(0x55706C), 84, 14);
        Ridge.Add(stage, z: -200, height: 9, vary: 6, scale: 0.10f, Hex(0x3C5466), top: Hex(0x4C6478));
        Ridge.Add(stage, z: -300, height: 20, vary: 11, scale: 0.07f, Hex(0x50687E), top: Hex(0x5C748A));
    }

    // ---- The village --------------------------------------------------------------------------------------

    static void BuildVillage(Stage stage)
    {
        AddChurch(stage, stage.OnGround(13, -139));
        for (int i = 0; i < 30; i++)
        {
            float x = stage.Between(-6, 40);
            float behindRiver = stage.Between(14, 34);
            var spot = stage.OnGround(x, Crag.RiverAt(x) - behindRiver);
            if (Vector2.Distance(new(spot.X, spot.Z), new(13, -139)) < 7) continue;
            bool isAwake = i % 3 == 0;
            var chimney = AddCottage(stage, spot, stage.Between(-35, 35), isAwake);
            // One fire is still burning, in a house that shows between the dead tree and the chapel.
            if (isAwake && x is > 0 and < 22 && stage.Smoke.Count == 0)
                stage.Smoke.Add(new SmokeSource(chimney, 1.0f, new Vector3(0.7f, 0.1f, 0)));
        }
        // Three houses by themselves on this side, near the ferry.
        foreach (float x in new[] { -24f, -20f, -29f })
            AddCottage(stage, stage.OnGround(x, Crag.RiverAt(x) + 17 + (x + 24) * 0.6f), x * 7, isAwake: x > -21);
    }

    /// <summary>A handful of triangles. At this distance a house is a pale wall, a dark roof, and perhaps a
    /// light.</summary>
    /// <returns>The top of its chimney.</returns>
    static Vector3 AddCottage(Stage stage, Vector3 at, float yaw, bool isAwake)
    {
        var mesh = stage.Solid;
        var walls = Hex(0x9AA2AE).Jitter(stage.Rng, 0.15f);
        var roof = Hex(0x4A5160).Jitter(stage.Rng, 0.2f);
        float length = stage.Between(4.5f, 7);
        float width = stage.Between(3.6f, 4.6f);
        float eaves = stage.Between(2.4f, 3.6f);
        float ridge = eaves + width * 0.72f;
        var chimney = new Vector3(length * 0.25f, ridge, 0);
        var chimneyTop = Vector3.Zero;
        mesh.At(at, yaw, scale: 1, () =>
        {
            mesh.Box(new(0, eaves / 2 - 0.5f, 0), new(length, eaves + 1, width), walls);
            foreach (int side in new[] { -1, 1 })
            {
                float end = side * length / 2;
                mesh.Tri(new(end, eaves, -width / 2), new(end, eaves, width / 2), new(end, ridge, 0), walls);
                float edge = side * (width / 2 + 0.35f);
                mesh.Quad(new(-length / 2 - 0.3f, eaves - 0.4f, edge), new(length / 2 + 0.3f, eaves - 0.4f, edge),
                    new(length / 2 + 0.3f, ridge, 0), new(-length / 2 - 0.3f, ridge, 0), roof);
            }
            mesh.Box(chimney, new(0.7f, 1.3f, 0.7f), roof * 1.2f);
            chimneyTop = mesh.ToWorld(chimney + new Vector3(0, 0.7f, 0));
            if (isAwake) AddLitWindow(mesh, new(stage.Between(-1.4f, 1.4f), eaves * 0.55f, width / 2 + 0.03f));
        });
        return chimneyTop;
    }

    static void AddLitWindow(MeshBuilder mesh, Vector3 at)
    {
        mesh.Glow = 3.2f;
        mesh.Box(at, new(1.1f, 1.3f, 0.04f), LampLight);
        mesh.Glow = 0;
    }

    static void AddChurch(Stage stage, Vector3 at)
    {
        var mesh = stage.Solid;
        var walls = Hex(0xA6AEBA);
        var roof = Hex(0x465064);
        mesh.At(at, yawDegrees: 20, scale: 1, () =>
        {
            mesh.Box(new(4, 2.5f, 0), new(10, 6, 5), walls);
            foreach (float eaves in new[] { -2.9f, 2.9f })
                mesh.Quad(new(-1, 5.2f, eaves), new(9.4f, 5.2f, eaves), new(9.4f, 9, 0), new(-1, 9, 0), roof);
            mesh.Box(new(-2.4f, 5, 0), new(3.6f, 12, 3.6f), walls);
            mesh.Tube(new(-2.4f, 11, 0), new(-2.4f, 20, 0), 2.7f, 0, 4, roof);
            AddLitWindow(mesh, new(-2.4f, 8.6f, 1.85f));
        });
    }

    /// <summary>
    /// On the Rhine there is always another castle on the other side, and the two families have not spoken since 1350.
    /// </summary>
    static void BuildOtherCastle(Stage stage)
    {
        // Its round tower looks over our gate, between the keep and the dead tree.
        var at = stage.OnGround(-52, -150) + new Vector3(0, 3, 0);
        var mesh = stage.Solid;
        var stone = Hex(0x707A8A);
        mesh.At(at, yawDegrees: 15, scale: 1, () =>
        {
            mesh.Box(new(0, 2, 0), new(16, 9, 5), stone);
            mesh.Tube(new(6, -3, 1), new(6, 13, 1), 2.4f, 2.4f, 10, stone * 1.06f);
            mesh.Tube(new(6, 13, 1), new(6, 18, 1), 2.9f, 0, 10, stone * 0.6f);
            mesh.Box(new(-5.5f, 5, 0), new(4.5f, 14, 5), stone * 1.03f);
            for (int i = 0; i < 6; i++)
                mesh.Box(new(-3 + i * 1.3f, 7, 2.3f), new(0.7f, 1.1f, 0.5f), stone);
            AddLitWindow(mesh, new(6, 10, 3.4f));
        });
    }

    static void LayMist(Stage stage)
    {
        var silver = Hex(0xB9CBE2);
        (float X, float Y, float Z, float Width, float Height, float Opacity)[] banks =
        [
            (-30, -11, -186, 70, 5, 0.55f), (45, -12, -176, 60, 5, 0.50f), (6, -14.5f, -128, 40, 2.6f, 0.45f),
            (-44, -14, -118, 36, 3.2f, 0.50f), (52, -13, -122, 40, 3.4f, 0.45f), (-14, -13.5f, -84, 34, 3.0f, 0.40f),
            (24, -12, -70, 30, 3.4f, 0.35f), (-20, -7, -34, 17, 2.8f, 0.30f), (21, -7, -32, 18, 2.8f, 0.30f),
        ];
        foreach (var (x, y, z, width, height, opacity) in banks)
            stage.MistBanks.Add(new MistBank(new(x, y, z), new(width, height, 7), silver, opacity));
    }
}
