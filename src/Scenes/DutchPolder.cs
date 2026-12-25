using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>Dusk over the polder. The starlings dance for a while before they settle.</summary>
public sealed class DutchPolder : Scene
{
    static readonly Vector3 FenceWood = Hex(0x5E4E40);

    public override string Id => "dutch-polder";
    public override string Name => "Polder at dusk";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new MillOfStarlings()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        ShapeGround(stage);
        BuildHorizon(stage);
        BuildMills(stage);
        PlantWillows(stage);
        PlantFarTrees(stage);
        GrowReeds(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.Look = new Look
        {
            SunDirection = new(0.30f, 0.115f, -1f),         // just above the horizon, straight ahead
            SunColor = Hex(0xFFA65C),
            SunPower = 2.3f,
            Zenith = Hex(0x47588F),
            Horizon = Hex(0xF2B384),
            Glow = Hex(0xFF9A4C),
            GlowPower = 0.75f,
            AmbientSky = Hex(0xA08FB0),
            AmbientGround = Hex(0x6B6048),
            AmbientPower = 0.80f,
            Exposure = 0.85f,
            Fog = 0.0040f,
            Mist = 0.22f,
            Clouds = 0.6f,
            Stars = 0.12f,
        };
    }

    /// <summary>The canal runs across the middle distance in a slow bend; this is its Z at a given X.</summary>
    static float CanalCenter(float x) => -7 + MathF.Sin(x * 0.05f) * 3.5f;

    /// <summary>Meters to the edge of the canal; negative is in the water.</summary>
    static float ToBank(float x, float z) => MathF.Abs(z - CanalCenter(x)) - 3.1f;

    static void ShapeGround(Stage stage)
    {
        stage.Water = new Water(Level: -0.55f, Hex(0x23323C), Chop: 0.22f);
        stage.Ground = (x, z) =>
        {
            float bumps = Noise(x * 0.12f, z * 0.12f) * 0.35f - 0.15f;
            float canalBed = 1.7f * SmoothStep(0.9f, -0.9f, ToBank(x, z));
            return bumps - canalBed;
        };
        Terrain.Add(stage, (x, z, _) =>
        {
            // Rounding z down in steps of 11 meters gives long strips, each field with its own green.
            float field = Noise(x * 0.05f, MathF.Floor(z / 11) * 5.3f);
            var grass = Mix(Hex(0x5E7A3A), Hex(0x8A9448), field * 0.7f + Noise(x * 0.7f, z * 0.7f) * 0.4f);
            return Mix(Hex(0x4A4632), grass, SmoothStep(-0.3f, 0.7f, ToBank(x, z)));
        });
    }

    /// <summary>A line of trees, and a village with a steeple.</summary>
    static void BuildHorizon(Stage stage)
    {
        Ridge.Add(stage, z: -150, height: 2.6f, vary: 1.6f, scale: 0.5f, Hex(0x4F5A44));

        var mesh = stage.Solid;
        for (int i = 0; i < 14; i++)
        {
            float x = 26 + i * 3.1f + stage.Between(-0.8f, 0.8f);
            float yaw = 90 * (i % 2);
            float size = 0.7f + 0.6f * Noise(i * 1.7f, 3);      // no two roofs at the same height
            mesh.At(new Vector3(x, -0.4f, -118), yaw, size, () => AddFarHouse(mesh));
        }
        mesh.Box(new(46, 4.5f, -119), new(3, 10, 3), Hex(0x80604F));
        mesh.Tube(new(46, 9.5f, -119), new(46, 19, -119), 2.2f, 0, 4, Hex(0x50545C));
    }

    /// <summary>At this distance a box with a plain roof is all anyone can see: two slopes and two gables.</summary>
    static void AddFarHouse(MeshBuilder mesh)
    {
        var roof = Hex(0x6A3F34);
        var wall = Hex(0x8A5F4C);
        mesh.Box(new(0, 1.4f, 0), new(4, 2.8f, 3), wall);
        foreach (float z in new[] { -1.7f, 1.7f })
            mesh.Quad(new(-2.2f, 2.6f, z), new(2.2f, 2.6f, z), new(2.2f, 5, 0), new(-2.2f, 5, 0), roof);
        foreach (float x in new[] { -2f, 2 })
            mesh.Tri(new(x, 2.8f, -1.5f), new(x, 2.8f, 1.5f), new(x, 4.9f, 0), wall);
    }

    /// <summary>Left: the mill, a fence, and the wires that starlings love.</summary>
    static void BuildMills(Stage stage)
    {
        Windmill.Add(stage, new(-14, 0, 0.2f), yaw: 24, stage.SideA);
        Windmill.Add(stage, new(-52, 0, -62), yaw: 10, perches: null);
        Fence.Add(stage, new(-10, 6), new(3, 6.6f), FenceWood, snow: 0, stage.SideA);
        Wires.Add(stage, new(-29, 0, 2.5f), new(-1.5f, 0, -14.5f), spans: 2, height: 6.2f, stage.SideA, gap: 0.5f);
        GroundPerches.Add(stage, stage.SideA, minX: -21, maxX: -3, minZ: 5, maxZ: 10, count: 34, gap: 0.75f);
    }

    /// <summary>Right: pollard willows on both sides of the canal.</summary>
    static void PlantWillows(Stage stage)
    {
        (float X, float Z)[] willows =
        [
            (7.5f, 0.5f), (11.2f, 0.9f), (15f, 0.4f), (18.8f, 1f), (22.5f, 0.6f),
            (9f, -13.5f), (13.5f, -14f), (18f, -13.2f), (22.5f, -13.6f), (27f, -14f),
        ];
        foreach (var (x, z) in willows)
        {
            PollardWillow.Add(stage, stage.OnGround(x, z), trunk: stage.Between(2.5f, 3.1f), stage.SideB,
                Hex(0x8A6E42));
        }
        Fence.Add(stage, new(8, 7), new(23, 6), FenceWood, snow: 0, stage.SideB);
        GroundPerches.Add(stage, stage.SideB, minX: 6, maxX: 21, minZ: 2.8f, maxZ: 9.5f, count: 40, gap: 0.75f);
    }

    static void PlantFarTrees(Stage stage)
    {
        for (int i = 0; i < 20; i++)
        {
            float x = -60 + i * 7.5f + stage.Between(-1, 1);
            float z = stage.Between(-80, -72);
            LeafTree.Add(stage, stage.OnGround(x, z), stage.Between(8, 10), [Hex(0x4E5A38), Hex(0x5B6240)],
                perches: null, spread: 0.16f, heaps: 6);
        }
        // Nobody flies that far back, and every obstacle costs time for every bird.
        stage.Obstacles.RemoveAll(obstacle => obstacle.Center.Z < -30);
    }

    static void GrowReeds(Stage stage)
    {
        for (int i = 0; i < 60; i++)
        {
            float x = stage.Between(-34, 34);
            float bank = i % 2 == 0 ? 3.3f : -3.4f;
            float z = CanalCenter(x) + bank;
            Reeds.Add(stage, new(x, 0, z), count: 34, height: 1.35f, Hex(0x9C8650), spread: 0.8f);
        }
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Starlings.Starling, 1)];
        stage.BirdCount = 130;
        stage.Flight = new FlightPlan
        {
            MinHeight = 9,
            MaxHeight = 11.5f,
            Depth = -8,
            Sway = 3,
            MinLoops = 1,
            MaxLoops = 3,
            LoopWidth = 14,
            CloseVisitors = 5,
        };
    }
}
