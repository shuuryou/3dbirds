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

/// <summary>A stone cottage and an old wood in October, late in the afternoon.</summary>
public sealed class CottageInAutumn : Scene
{
    static readonly Vector2 CottageSpot = new(-13, -2);     // (x, z)
    static readonly Vector3 PathSand = Hex(0xC2AA80);

    static readonly Vector3[] AutumnLeaves =
        [Hex(0xD9822B), Hex(0xC9542B), Hex(0xE2AC3B), Hex(0xB7903A), Hex(0x9C8F3E)];

    public override string Id => "cottage-autumn";
    public override string Name => "The old cottage, October";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new HuntingCat(size: 1.35f)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        ShapeGround(stage);
        RaiseHills(stage);
        BuildCottage(stage);
        StackStoneWall(stage);
        PlantGarden(stage);
        PlantOldWood(stage);
        stage.WithoutHiddenSides(() => PlantFarWoods(stage));
        GrowLongGrass(stage);
        DropLeaves(stage);
        LureBirdsToTheGrass(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.Look = new Look
        {
            SunDirection = new(-0.70f, 0.42f, 0.42f),
            SunColor = Hex(0xFFD49A),
            SunPower = 3.1f,
            Zenith = Hex(0x5C8FC4),
            Horizon = Hex(0xF1DFC2),
            Glow = Hex(0xFFC27A),
            GlowPower = 0.4f,
            AmbientSky = Hex(0x9DB4D0),
            AmbientGround = Hex(0x7F7350),
            AmbientPower = 0.72f,
            Fog = 0.0030f,
            Clouds = 0.42f,
        };
    }

    static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float rolling = Noise(x * 0.06f + 11, z * 0.07f) * 1.4f - 0.7f;
            float hillsBehind = SmoothStep(-10, -110, z) * 12 * Noise(x * 0.018f + 5, z * 0.02f + 3);
            float nearCottage = SmoothStep(9, 5, Vector2.Distance(new(x, z), CottageSpot));
            return rolling + hillsBehind - 0.6f * nearCottage * rolling;
        };
        Terrain.Add(stage, (x, z, _) => GroundColor(x, z));
        stage.Footprints = new Footprints(stage, PathSand, lasts: 120, softness: (x, z) => 0.8f * OnPath(x, z));
    }

    /// <summary>A winding path of sand to the door: 1 is in the middle of it, 0 beside it.</summary>
    static float OnPath(float x, float z)
    {
        float pathCenter = -14.5f + (z - 2) * 0.35f + MathF.Sin(z * 0.25f) * 1.2f;
        return z > 1.5f ? SmoothStep(1.1f, 0.6f, MathF.Abs(x - pathCenter)) : 0;
    }

    /// <summary>Grass, fallen leaves under the trees on the right, and the path.</summary>
    static Vector3 GroundColor(float x, float z)
    {
        var grass = Mix(Hex(0x6F8A3E), Hex(0x9A9A4C), Noise(x * 0.4f, z * 0.4f));
        float underTrees = SmoothStep(3, 10, x) * SmoothStep(12, 4, z);
        grass = Mix(grass, Hex(0xB9772F), underTrees * (0.35f + 0.6f * Noise(x * 1.7f, z * 1.7f)));

        return Mix(grass, PathSand, OnPath(x, z));
    }

    static void RaiseHills(Stage stage)
    {
        Ridge.Add(stage, z: -185, height: 19, vary: 8, scale: 0.08f, Hex(0x6E7F62), top: Hex(0x8C9A74));
        Ridge.Add(stage, z: -120, height: 7, vary: 3.5f, scale: 0.2f, Hex(0x76693C), top: Hex(0xA8803E));
    }

    static void BuildCottage(Stage stage)
    {
        House.Add(stage, stage.OnGround(CottageSpot.X, CottageSpot.Y), yaw: 16, new HouseStyle
        {
            Width = 9.4f,
            Depth = 6,
            Wall = 2.7f,
            Roof = 3.3f,
            WallColor = Hex(0xC9BDA2),
            RoofColor = Hex(0x6E5646),
            TrimColor = Hex(0xF3EEE2),
            DoorColor = Hex(0x2F6A62),
            ChimneyColor = Hex(0xA9A08A),
            WindowGlow = 0.7f,
        }, stage.SideA);
    }

    /// <summary>A dry-stone wall: three rows of individual stones, with a gap where the path goes through.</summary>
    static void StackStoneWall(Stage stage)
    {
        for (float x = -24; x < 5; x += 0.52f)
        {
            if (x is > -14.8f and < -12.2f) continue;
            float z = 6.6f + MathF.Sin(x * 0.2f) * 0.8f;
            for (int row = 0; row < 3; row++)
            {
                float halfStone = row % 2 * 0.26f;      // every other row is shifted, as a mason would
                var center = stage.OnGround(x + halfStone, z) + new Vector3(0, 0.14f + row * 0.29f, 0);
                var radii = new Vector3(0.33f, 0.19f, 0.30f) * stage.Between(0.9f, 1.1f);
                stage.Solid.Blob(center, radii, detail: 1, lumpiness: 0.12f, stage.Rng.Next(),
                    _ => Hex(0xA8A294).Jitter(stage.Rng, 0.14f));
            }
            bool hasPerch = (int)(x * 2) % 2 == 0;
            if (hasPerch)
                stage.SideA.Add(new Perch(stage.OnGround(x, z) + new Vector3(0, 0.90f, 0), Vector3.UnitY));
        }
    }

    static void PlantGarden(Stage stage)
    {
        LeafTree.Add(stage, stage.OnGround(-23, 0), height: 7, [Hex(0xB5452C), Hex(0xC9622E)], stage.SideA,
            spread: 0.34f, heaps: 12);
        GroundPerches.Add(stage, stage.SideA, minX: -18, maxX: -3, minZ: 2.5f, maxZ: 5.5f, count: 14, gap: 1.2f);
    }

    /// <summary>Where the birds live on the right-hand side.</summary>
    static void PlantOldWood(Stage stage)
    {
        (float X, float Z, float Height)[] trees = [(11f, -1f, 9f), (16.5f, 1.5f, 10f), (22f, -1.5f, 11f)];
        foreach (var (x, z, height) in trees)
        {
            LeafTree.Add(stage, stage.OnGround(x, z), height, AutumnLeaves[..4], stage.SideB, spread: 0.33f,
                heaps: 15);
        }
        BareTree.Add(stage, stage.OnGround(7, 2), height: 6.5f, Hex(0x5B4A3E), stage.SideB);
        GroundPerches.Add(stage, stage.SideB, minX: 5, maxX: 19, minZ: 5, maxZ: 9, count: 12, gap: 1.2f);
    }

    static void PlantFarWoods(Stage stage)
    {
        for (int i = 0; i < 48; i++)
        {
            float z = stage.Between(-62, -9);
            float x = stage.Between(8, 38 - z * 0.7f);
            LeafTree.Add(stage, stage.OnGround(x, z), stage.Between(8, 12.5f), AutumnLeaves, perches: null,
                spread: 0.32f, heaps: 9);
        }
        for (int i = 0; i < 22; i++)
        {
            float z = stage.Between(-95, -48);
            float x = stage.Between(-80, 0);
            LeafTree.Add(stage, stage.OnGround(x, z), stage.Between(7, 10), AutumnLeaves, perches: null,
                spread: 0.34f, heaps: 7);
        }
        // Nobody flies that far back, and every obstacle costs time for every bird.
        stage.Obstacles.RemoveAll(obstacle => obstacle.Center.Z < -9);
    }

    static void GrowLongGrass(Stage stage)
    {
        for (int i = 0; i < 60; i++)
        {
            var spot = new Vector3(stage.Between(-26, 26), 0, stage.Between(8, 22));
            Reeds.Add(stage, spot, count: 12, height: 0.38f, Hex(0x8C9A48), spread: 0.6f);
        }
    }

    static void DropLeaves(Stage stage) =>
        stage.Flakes = new Flakes(Count: 130, Size: 0.11f, Fall: new(0.9f, -0.75f, 0.2f), Hex(0xD98A32), Leaf: true);

    /// <summary>
    /// Worms, in front of the wall on both sides. The cat knows about them too: its path is in front of them.
    /// </summary>
    static void LureBirdsToTheGrass(Stage stage)
    {
        stage.Track = (new(-14, 0, 17), new(14, 0, 17));
        // With all five hundred places in the trees to choose from, nobody would ever come down on the right.
        ThinOut(stage.SideB, keepOneIn: 10, onlyAbove: 2);
        GroundPerches.Add(stage, stage.SideA, minX: -12, maxX: -3, minZ: 10.8f, maxZ: 14, count: 22, gap: 1);
        GroundPerches.Add(stage, stage.SideB, minX: 3.5f, maxX: 12.5f, minZ: 10.8f, maxZ: 14, count: 30, gap: 0.9f);
    }

    /// <param name="onlyAbove">In meters; the places below this height all stay.</param>
    static void ThinOut(List<Perch> perches, int keepOneIn, float onlyAbove)
    {
        int count = 0;
        perches.RemoveAll(perch => perch.Position.Y > onlyAbove && count++ % keepOneIn != 0);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents =
        [
            (Thrushes.Blackbird, 6),
            (Thrushes.BlackbirdHen, 4),
            (Thrushes.Robin, 6),
            (Tits.BlueTit, 7),
            (Tits.GreatTit, 4),
            (Tits.LongTailedTit, 5),
        ];
        stage.BirdCount = 32;
        stage.Flight = new FlightPlan { MinHeight = 7, MaxHeight = 10.5f, Depth = 4, Sway = 3.5f,
            CloseVisitors = 4 };
    }
}
