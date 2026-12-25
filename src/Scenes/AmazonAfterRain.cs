using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Amazon;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The upper Amazon, five minutes after the rain. Everything drips and steams, the sun is back, and the macaws return
/// to their breakfast of clay.
/// </summary>
public sealed class AmazonAfterRain : Scene
{
    static readonly Vector3 LeafLitter = Hex(0x4C3A22);
    static readonly Vector3 ForestFloor = Hex(0x33561F);
    static readonly Vector3 FarForest = Hex(0x2F5E2C);
    static readonly Vector3 Mud = Hex(0x5C4029);

    /// <summary>Hangs across the whole picture, close to us and high up.</summary>
    static readonly Liana Bridge = new(From: new(-16, 14.8f, 19.6f), To: new(16, 14.4f, 19.0f), Sag: 7.0f,
        Radius: 0.062f);

    public override string Id => "amazon-after-rain";
    public override string Name => "The Amazon, after the rain";

    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new SlothOnLiana(Bridge, start: 0.535f)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        ShapeGround(stage);

        // From near to far, because triangles are drawn in the order in which they are added. A pixel that already
        // shows a leaf lets the graphics card skip whatever lies behind it, before it works out any light. In a forest,
        // where everything stands behind something else, that makes a great difference.
        DressForeground(stage);
        HangBridge(stage);
        GrowGiant(stage);
        ClayLick.Add(stage, stage.SideA);
        PlantForest(stage);
        Terrain.Add(stage, (x, z, _) => GroundColor(stage, x, z), columns: 100, rows: 80,
            skipBelow: River.Level - 0.2f);
        RaiseDistance(stage);

        ReleaseButterflies(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 5.6f, 34), Target = new(0, 6.4f, 0), Fov = 39 };
        stage.Look = new Look
        {
            // Low and behind our left shoulder, because that is where the sun has to be for a rainbow.
            SunDirection = new(-0.24f, 0.42f, 0.86f),
            SunColor = Hex(0xFFE0AC),
            SunPower = 3.0f,
            Zenith = Hex(0x35587E),
            Horizon = Hex(0x9FBCBE),
            Glow = Hex(0xFFE2B0),
            GlowPower = 0.2f,
            AmbientSky = Hex(0x9CC4CE),
            AmbientGround = Hex(0x5F7548),
            AmbientPower = 0.62f,
            Fog = 0.0042f,
            Mist = 0.35f,
            Clouds = 0.45f,
            Rainbow = 1.5f,
            Wetness = 0.75f,
            Exposure = 0.80f,
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    static void ShapeGround(Stage stage)
    {
        const float riverBed = -2.4f;
        stage.Ground = (x, z) =>
        {
            float bumps = 0.5f * Noise(x * 0.3f, z * 0.3f) + 0.15f * Noise(x * 1.1f, z * 1.1f);
            float ourShore = 8.2f + 1.6f * Noise(x * 0.18f + 5, 1);
            float ourSide = SmoothStep(ourShore - 1, ourShore + 1.6f, z);
            float left = SmoothStep(0.8f, 1.9f, River.BehindLeftBank(x, z));
            float right = SmoothStep(-0.4f, 2.4f, River.BehindRightBank(x, z));
            float hills = SmoothStep(-60, -170, z) * 14;

            float ground = float.Lerp(riverBed, bumps, ourSide);
            ground = float.Lerp(ground, ClayLick.RimHeight(x, z) + hills, left);
            return float.Lerp(ground, 0.1f + 1.6f * bumps + hills, right);
        };
        stage.Water = new Water(River.Level, Hex(0x7A5230), Chop: 0.35f, ReflectsWorld: true);
    }

    static Vector3 GroundColor(Stage stage, float x, float z)
    {
        float growth = 0.6f * Noise(x * 0.5f, z * 0.5f) + 0.4f * Noise(x * 1.7f, z * 1.7f);
        var floor = Mix(LeafLitter, ForestFloor, SmoothStep(0.25f, 0.6f, growth));
        floor *= 0.85f + 0.3f * Noise(x * 2.3f, z * 2.3f);
        float dry = SmoothStep(River.Level + 0.1f, River.Level + 1.0f, stage.Ground(x, z));
        // Where nobody can tell a tree from a bush any more, the ground itself is painted as forest.
        floor = Mix(floor, FarForest * (0.7f + 0.6f * Noise(x * 0.4f, z * 0.4f)), SmoothStep(-30, -55, z));
        return Mix(Mud, floor, dry);
    }

    static void RaiseDistance(Stage stage)
    {
        TableMountain.Add(stage, new(-26, 0, -270), size: new(74, 66, 40), fallAt: 0.14f);
        TableMountain.Add(stage, new(120, 0, -400), size: new(90, 58, 40));
        var dark = Hex(0x1F4526);
        var light = Hex(0x5E8E3C);
        Canopy.Add(stage, new(-5, 0, -62), new(80, 3.5f, 34), crown: 5, dark, light, columns: 90, rows: 12);
        Canopy.Add(stage, new(75, 0, -125), new(100, 8, 40), crown: 8, dark, light, columns: 80, rows: 9);
        Canopy.Add(stage, new(-85, 0, -120), new(75, 12, 40), crown: 8, dark, light, columns: 76, rows: 9);

        // Where the river bends out of sight, the forest comes down to the water.
        for (float x = -13; x < 10; x += 1.7f)
        {
            float z = -59 - 1.5f * MathF.Sin(x * 2.1f);
            var foot = stage.OnGround(x, z);
            foot.Y = MathF.Max(foot.Y, River.Level);
            JungleTree.AddThicket(stage, foot, size: 2.3f + 0.5f * MathF.Sin(x * 1.3f), leaves: 14, leafSize: 1.0f);
        }

        // The forest gives the rain straight back.
        (float X, float Y, float Z, float Size)[] steam =
            [(-17, 11.5f, -23, 2.6f), (12, 6, -32, 2.6f), (-3, 4, -84, 4)];
        foreach (var (x, y, z, size) in steam)
            stage.Smoke.Add(new SmokeSource(new(x, y, z), size, Drift: new(0.7f, 0.1f, 0)));
    }

    /// <summary>How far inland a place is, in meters. The clay is a cliff, so it counts from further back.</summary>
    static float DistanceFromWater(float x, float z) =>
        MathF.Max(River.BehindLeftBank(x, z) - 1.8f, River.BehindRightBank(x, z));

    static void PlantForest(Stage stage)
    {
        for (int i = 0; i < 86; i++)
        {
            float z = -8.5f - 50 * MathF.Pow(i / 86f, 1.25f);
            float x = (i % 2 * 2 - 1) * stage.Between(2, 27 - z * 0.62f);
            if (DistanceFromWater(x, z) < 2.4f) continue;

            // Low in the middle and high at the sides, so that the valley stays open for the view and the birds.
            float distance = SmoothStep(-8, -50, z);
            float height = stage.Between(4.2f, 6.2f) + 5 * SmoothStep(6, 26, MathF.Abs(x)) + 2.5f * distance;
            JungleTree.Add(stage, stage.OnGround(x, z), height, height * stage.Between(0.30f, 0.38f),
                heaps: distance < 0.4f ? 7 : 6, leavesPerHeap: (int)float.Lerp(36, 16, distance),
                leafSize: float.Lerp(0.65f, 1.15f, distance), ballDetail: distance < 0.7f ? 1 : 0);
        }
        for (int i = 0; i < 90; i++)           // the forest is closed right down to the water
        {
            float z = -3 - 60 * MathF.Pow(i / 90f, 1.4f);
            float x = stage.Between(3, 27 - z * 0.3f) * (i % 4 == 0 ? -1 : 1);
            if (DistanceFromWater(x, z) is < 1.2f or > 9) continue;
            JungleTree.AddThicket(stage, stage.OnGround(x, z), stage.Between(0.8f, 1.5f) - z * 0.014f,
                leaves: z > -20 ? 36 : 20, leafSize: z > -20 ? 0.55f : 1.0f);
        }
        for (int i = 0; i < 34; i++)            // a hedge behind the giant, and some along its bank
        {
            bool isBehind = i % 3 > 0;
            float x = 7.5f + i * 0.58f;
            float z = isBehind ? stage.Between(-9.5f, -7.5f) : 1.2f + (x - 8) * 0.06f + stage.Between(-0.8f, 0.4f);
            if (River.BehindRightBank(x, z) < 0.2f) continue;
            while (!isBehind && stage.Ground(x, z) < River.Level + 0.25f)       // no bush grows in the river
                z -= 0.2f;
            float size = isBehind ? stage.Between(1.2f, 1.9f) : stage.Between(0.4f, 0.75f);
            JungleTree.AddThicket(stage, stage.OnGround(x, z), size, leaves: 44,
                leafSize: isBehind ? 0.55f : 0.36f);
        }
        (float X, float Z, float Height, float Lean)[] palms =
        [
            (-22, -7.5f, 6.5f, -0.8f), (-15.6f, -9, 7.8f, 0.7f), (-9.2f, -12, 6.6f, 1.5f), (8.4f, -14, 8.5f, -1.4f),
            (5.6f, -30, 9, -1.8f), (-12.5f, -31, 9.5f, 1.6f), (21.5f, -3.5f, 7.5f, 0.6f), (2.5f, -46, 11, -1),
        ];
        foreach (var (x, z, height, lean) in palms)
            Palm.Add(stage, stage.OnGround(x, z), height, frondLength: 3.1f, Hex(0x5C9438), lean);
    }

    // ---- Right: the giant ---------------------------------------------------------------------------------

    static void GrowGiant(Stage stage)
    {
        Kapok.Add(stage, stage.OnGround(14.2f, -4), height: 9.6f, spread: 9, stage.SideB);
        for (int i = 0; i < 17; i++)            // its children wait in the shade for their chance
        {
            float x = 8.5f + i * 1.0f + stage.Between(-0.4f, 0.4f);
            // From the middle of the river back to the first firm ground.
            float z = 3.5f;
            while (stage.Ground(x, z) < River.Level + 0.25f + i % 3 * 0.3f)
                z -= 0.2f;
            var spot = stage.OnGround(x, z);
            var kind = i % 3 == 0 ? LeafKind.Banana : i % 3 == 1 ? LeafKind.Heart : LeafKind.Lance;
            BroadLeaf.AddPlant(stage, spot, kind, leaves: 9, length: 1.15f, stalk: 0.8f, Hex(0x4E8C34), detail: 4);
        }
    }

    static void HangBridge(Stage stage)
    {
        Bridge.Add(stage, leafSize: 0.20f);
        foreach (float t in new[] { 0.12f, 0.17f, 0.29f, 0.71f, 0.80f, 0.86f })
            HangingVine.Add(stage, Bridge.PointAt(t), stage.Between(0.5f, 1.5f), leafSize: 0.17f);
    }

    // ---- Right in front of us -----------------------------------------------------------------------------

    static void DressForeground(Stage stage)
    {
        (float X, float Z, LeafKind Kind, int Leaves, float Length, float Stalk, uint Color)[] plants =
        [
            (-10.6f, 14.6f, LeafKind.Banana, 9, 2.9f, 1.6f, 0x5E9C38),
            (-8.4f, 16.6f, LeafKind.CheesePlant, 9, 1.35f, 1.1f, 0x2F7440),
            (-6.2f, 17.4f, LeafKind.Lance, 14, 1.2f, 0.2f, 0x6FA43C),
            (-3.9f, 18.2f, LeafKind.Heart, 8, 0.75f, 0.55f, 0x3E8238),
            (-0.6f, 18.6f, LeafKind.Lance, 12, 0.8f, 0.1f, 0x4F8F3A),
            (3.0f, 18.4f, LeafKind.Heart, 8, 0.70f, 0.5f, 0x5C9A3A),
            (5.6f, 17.2f, LeafKind.CheesePlant, 8, 1.15f, 0.9f, 0x37803C),
            (8.2f, 16.2f, LeafKind.Heart, 9, 1.35f, 1.2f, 0x2E6E3E),
            (10.4f, 14.4f, LeafKind.Banana, 8, 2.5f, 1.3f, 0x6AA03A),
        ];
        foreach (var (x, z, kind, leaves, length, stalk, color) in plants)
            BroadLeaf.AddPlant(stage, stage.OnGround(x, z), kind, leaves, length, stalk, Hex(color));

        // Two that are so close that they only frame the picture.
        BroadLeaf.AddPlant(stage, stage.OnGround(-9.4f, 20.6f), LeafKind.Banana, leaves: 7, length: 2.3f, stalk: 1.3f,
            Hex(0x2F6A34));
        BroadLeaf.AddPlant(stage, stage.OnGround(9.0f, 20.8f), LeafKind.CheesePlant, leaves: 8, length: 1.5f,
            stalk: 1.2f, Hex(0x2A6038));
        (float X, float Z, float Height)[] heliconias =
        [
            (-7.4f, 14.6f, 2.0f), (-6.7f, 14.9f, 1.6f), (6.9f, 15.4f, 1.7f), (7.5f, 15.2f, 2.1f), (1.4f, 17, 0.95f),
        ];
        foreach (var (x, z, height) in heliconias)
            Heliconia.Add(stage, stage.OnGround(x, z), height, bracts: 7);
        ScatterFallenLeaves(stage);
        for (int i = 0; i < 40; i++)            // young palms and ferns along the shore
        {
            float x = stage.Between(-14, 14);
            var spot = stage.OnGround(x, stage.Between(10.5f, 16));
            Palm.Add(stage, spot, height: 0, frondLength: stage.Between(0.7f, 1.3f), Hex(0x4F8E36), fronds: 7,
                leaflets: 8);
        }
    }

    static void ScatterFallenLeaves(Stage stage)
    {
        Vector3[] colors = [Hex(0x8A5A2C), Hex(0xB07A34), Hex(0x6E4426), Hex(0xC2A23E), Hex(0x4F7430)];
        for (int i = 0; i < 500; i++)
        {
            var spot = stage.OnGround(stage.Between(-14, 14), stage.Between(9.2f, 20)) + new Vector3(0, 0.03f, 0);
            float direction = stage.Between(0, MathF.Tau);
            var along = OnCircle(direction, stage.Between(0.10f, 0.22f), stage.Between(-0.02f, 0.07f));
            var across = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)) * 0.05f;
            var color = colors[stage.Rng.Next(colors.Length)].Jitter(stage.Rng, 0.2f);
            stage.Solid.Quad(spot - along, spot + across, spot + along, spot - across, color);
        }
    }

    static void ReleaseButterflies(Stage stage)
    {
        Butterfly.Add(stage, new(-3.5f, 2.6f, 12), new(3.5f, 1.2f, 2), size: 0.18f);
        Butterfly.Add(stage, new(5, 3.4f, 9), new(4, 1.3f, 2.5f), size: 0.18f);
        Butterfly.Add(stage, new(-9, 5.2f, 6), new(3, 1.5f, 2), size: 0.18f);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Parrots.ScarletMacaw, 3), (Parrots.BlueAndYellowMacaw, 2)];
        stage.BirdCount = 22;
        stage.BirdSize = 0.55f;             // macaws of a meter and a bit
        stage.Flight = new FlightPlan { MinHeight = 7.5f, MaxHeight = 9.5f, Depth = 2, Sway = 3, MinRest = 11,
            CloseVisitors = 4 };
    }
}
