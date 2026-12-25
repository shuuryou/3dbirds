using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Saucer;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Motel;
using Birds3D.Species.Families;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The American Southwest, twenty minutes after sunset. One road, one motel, one light on in room two. Nothing has
/// happened here since 1956, and if it had, nobody would believe it.
/// </summary>
public sealed class DesertMotel : Scene
{
    static readonly Vector3 RoadsidePole = new(9.9f, 0, -3);
    static readonly Vector3 MachineSpot = new(-3.0f, 0, 1.5f);

    public override string Id => "desert-motel";
    public override string Name => "Desert motel, after sunset";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new ThirstyVisitor()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        Road.ShapeGround(stage);
        stage.WithoutShadows(() => RaiseMesas(stage));
        EveningSky.Add(stage, moon: new(-0.115f, 0.235f), star: new(0.03f, 0.30f));
        BuildMotel(stage);
        StretchWires(stage);
        stage.WithoutShadows(() => ScatterCreosote(stage));
        PlantCacti(stage);
        DressForeground(stage);
        VisitorLight.Add(stage, Hex(0xFFD8C0), power: 45);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 4.7f, 33), Target = new(0, 6.3f, 0), Fov = 38 };
        stage.Look = new Look
        {
            // The sun is just below the horizon, where the road ends. It reaches nothing any more except the edges of
            // things; all other light comes from the sky.
            SunDirection = new(0.10f, -0.045f, -1),
            SunColor = Hex(0xFF9A50),
            SunPower = 1.5f,
            Horizon = Hex(0xE2662A),
            Middle = Hex(0x5C9690),
            MiddleHeight = 0.13f,
            Zenith = Hex(0x15296E),
            Glow = Hex(0xFF9430),
            GlowPower = 0.22f,
            AmbientSky = Hex(0x8C98D0),
            AmbientGround = Hex(0xB07A66),
            AmbientPower = 0.46f,
            Fog = 0.0012f,
            Clouds = 0.20f,
            Stars = 1.0f,
            RimLight = 0.7f,
            Exposure = 0.80f,
        };
    }

    static void RaiseMesas(Stage stage)
    {
        Butte.Add(stage, new(-215, -4, -420), radii: new(88, 40), height: 62, ragged: 0.10f);
        Butte.Add(stage, new(-96, -4, -300), radii: new(17, 15), height: 54);
        Butte.Add(stage, new(-63, -4, -305), radii: new(5, 7), height: 40);
        Butte.Add(stage, new(98, -4, -330), radii: new(24, 18), height: 58);
        Butte.Add(stage, new(150, -4, -420), radii: new(14, 14), height: 66);
        Butte.Add(stage, new(222, -4, -400), radii: new(62, 30), height: 50, ragged: 0.12f);
        Ridge.Add(stage, z: -480, height: 20, vary: 7, scale: 0.10f, Hex(0x8A4B45), top: Hex(0x9A5A50));
    }

    // ---- Left: the motel ----------------------------------------------------------------------------------

    static void BuildMotel(Stage stage)
    {
        Lodge.Add(stage, stage.SideA);
        NeonSign.Add(stage, new(-13.0f, 2.9f, -1.6f), yaw: 7, stage.SideA);
        PickupTruck.Add(stage, new(-14.1f, 0.02f, 6.9f), yaw: 9, Hex(0x5E9C9A), stage.SideA);
        VendingMachine.Add(stage, MachineSpot, yaw: -10);
        PetrolPump.Add(stage, new(-0.2f, 0.03f, 5.6f), yaw: 8, Hex(0xC2452F), stage.SideA);
        WindPump.Add(stage, stage.OnGround(-4.6f, -27), height: 9.8f, yaw: 24);
        Fence.Add(stage, new(-21.5f, 12.4f), new(-13.5f, 13.4f), Hex(0x7A6152), snow: 0, stage.SideA);
        GroundPerches.Add(stage, stage.SideA, minX: -16, maxX: -3, minZ: 11.4f, maxZ: 15.0f, count: 38, gap: 0.8f);
    }

    // ---- Right: the wires ---------------------------------------------------------------------------------

    static void StretchWires(Stage stage)
    {
        Stave.Add(stage, RoadsidePole, RoadsidePole + new Vector3(16, 0, 0), stage.SideB, side: 1,
            gap: 0.66f);
        TelegraphLine.Add(stage, RoadsidePole, step: new(0.32f, 0, -23), poles: 8, height: 8.2f, lean: 0.09f,
            stage.SideB);
        Fence.Add(stage, new(11.0f, 4.8f), new(21.5f, 3.2f), Hex(0x7A6152), snow: 0, stage.SideB);
        GroundPerches.Add(stage, stage.SideB, minX: 10.5f, maxX: 16, minZ: 6.5f, maxZ: 12.5f, count: 16, gap: 0.9f);
        Tumbleweed.Add(stage, start: 24);
    }

    // ---- What grows ---------------------------------------------------------------------------------------

    static void PlantCacti(Stage stage)
    {
        Saguaro.Add(stage, stage.OnGround(17.6f, 7.2f), height: 5.4f, yaw: 10,
            [new(0.42f, 0.17f, 0.34f), new(0.55f, -0.16f, 0.26f, 0.04f)], stage.SideB);
        Saguaro.Add(stage, stage.OnGround(15.2f, -9), height: 4.7f, yaw: -20,
            [new(0.38f, -0.16f, 0.40f), new(0.46f, 0.15f, 0.22f), new(0.6f, 0.05f, 0.24f, 0.14f)], stage.SideB);
        Saguaro.Add(stage, stage.OnGround(-19.3f, -14), height: 7.0f, yaw: 5, [new(0.45f, 0.16f, 0.34f)],
            perches: null);
        (float X, float Z, float Height)[] farAway =
            [(-9, -44, 5.5f), (-24, -60, 6), (17, -38, 5.8f), (28, -55, 6.4f), (24, -30, 4.6f), (-40, -75, 7),
                (-13, -80, 6), (40, -90, 7)];
        foreach (var (x, z, height) in farAway)
        {
            float side = stage.Rng.Next(2) * 2 - 1;
            Saguaro.Add(stage, stage.OnGround(x, z), height, yaw: stage.Between(-30, 30),
                [new(stage.Between(0.35f, 0.5f), side * 0.16f, 0.3f),
                    new(0.55f, -side * 0.15f, stage.Between(0.12f, 0.3f))],
                perches: null);
        }
    }

    static void DressForeground(Stage stage)
    {
        PricklyPear.Add(stage, stage.OnGround(12.2f, 14.0f), size: 0.62f, stems: 5);
        PricklyPear.Add(stage, stage.OnGround(-10.6f, 16.2f), size: 0.50f, stems: 4);
        PricklyPear.Add(stage, stage.OnGround(21, -2), size: 0.7f, stems: 4, generations: 2);
        Agave.Add(stage, stage.OnGround(-6.3f, 15.4f), radius: 0.85f);
        Agave.Add(stage, stage.OnGround(-4.9f, 16.3f), radius: 0.55f);
        Agave.Add(stage, stage.OnGround(10.3f, 10.8f), radius: 0.75f);
        Agave.Add(stage, stage.OnGround(-21.0f, 9.0f), radius: 0.9f);
        LaySkull(stage, new(-1.6f, 0, 15.6f));
        // It may well have been the same journey.
        WagonWheel.Add(stage, stage.OnGround(-3.1f, 15.1f), radius: 0.62f, yaw: 22, lean: 16, sunk: 0.24f);
        for (int i = 0; i < 70; i++)            // sage and dry grass, everywhere but on the road
        {
            float z = stage.Between(-24, 17);
            float x = stage.Between(-24, 25);
            bool isOnRoad = MathF.Abs(x - Road.CenterAt(z)) < Road.HalfWidth + 0.8f;
            bool isInYard = x is > -23 and < 2 && z is > -9 and < 11.5f;
            if (isOnRoad || isInYard) continue;
            var color = i % 3 == 0 ? Hex(0xB08A58) : Hex(0x7F8A72);
            Reeds.Add(stage, new(x, 0, z), count: 22, height: stage.Between(0.35f, 0.6f), color, spread: 0.42f,
                width: 0.05f);
        }
        for (int i = 0; i < 26; i++)
        {
            float z = stage.Between(-10, 17);
            float x = stage.Rng.Next(2) == 0 ? stage.Between(-22, -1) : stage.Between(9.5f, 22);
            if (x < 0 && z < 12) z = stage.Between(12, 17);
            float size = stage.Between(0.10f, 0.34f);
            Rock.Add(stage, stage.OnGround(x, z), new(size * 1.3f, size * 0.8f, size), Hex(0x9A5E48));
        }
    }

    /// <summary>The desert floor as far as the eye can see: bushes that keep their distance, because each needs all the
    /// water around it for itself.</summary>
    static void ScatterCreosote(Stage stage)
    {
        for (int i = 0; i < 420; i++)
        {
            float z = -19 - 145 * MathF.Pow(stage.Rng.NextSingle(), 1.5f);
            float x = stage.Between(-1, 1) * (24 - z * 0.72f);
            float size = stage.Between(0.30f, 0.62f);
            if (MathF.Abs(x - Road.CenterAt(z)) < Road.HalfWidth + 1.2f) continue;
            var green = Mix(Hex(0x7E8A62), Hex(0xAE9464), stage.Rng.NextSingle());
            stage.Solid.Blob(stage.OnGround(x, z) + new Vector3(0, size * 0.45f, 0),
                new(size * 1.25f, size * 0.8f, size), detail: z > -45 ? 1 : 0,
                lumpiness: 0.35f, seed: i, direction => green * (0.80f + 0.35f * direction.Y));
        }
    }

    /// <summary>A cow that did not read the map. Bleached by the sun for years, and quite at peace with it.</summary>
    static void LaySkull(Stage stage, Vector3 at)
    {
        var bone = Hex(0xE2D6C0);
        var dark = Hex(0x4A3634);
        var mesh = stage.Solid;
        mesh.At(stage.OnGround(at.X, at.Z) + new Vector3(0, 0.16f, 0), yawDegrees: 24, scale: 1.1f, () =>
        {
            mesh.AddLoft([new(0, 0.12f, -0.22f), new(0, 0.14f, -0.05f), new(0, 0.05f, 0.18f), new(0, -0.04f, 0.42f),
                new(0, -0.07f, 0.50f)],
                [new(0.10f, 0.09f), new(0.17f, 0.12f), new(0.10f, 0.10f), new(0.075f, 0.06f), new(0.03f, 0.03f)],
                sides: 12, Vector3.UnitX, (_, _) => bone);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Ball(new(side * 0.125f, 0.15f, 0.06f), new(0.045f, 0.050f, 0.055f), detail: 1, dark);
                mesh.AddLoft([new(side * 0.12f, 0.17f, -0.14f), new(side * 0.32f, 0.20f, -0.16f),
                    new(side * 0.46f, 0.32f, -0.12f),
                    new(side * 0.44f, 0.48f, -0.06f)], [new(0.050f), new(0.042f), new(0.028f), new(0.006f)], sides: 7,
                        Vector3.UnitZ,
                    (along, _) => Mix(Hex(0xA08C74), dark, along));
            }
        });
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents =
        [
            (Icterids.YellowHeadedBlackbird, 5), (Icterids.YellowHeadedBlackbirdHen, 3),
                (Icterids.RedWingedBlackbird, 2),
        ];
        stage.BirdCount = 58;
        // From the one free parking place to the vending machine.
        float middleOfBay = (Road.BayLines[1] + Road.BayLines[2]) / 2;
        stage.Track = (new(middleOfBay, 0, 7.1f), MachineSpot);
        // They have business on the other side of the road. They come from where we are, and go back there.
        Vector3[] acrossRoad =
        [
            new(0.6f, 0, 21.5f), new(-0.3f, 0, 17.0f), new(-0.5f, 0, 14.6f), new(0.2f, 0, 13.4f), new(1.25f, 0, 13.1f),
            new(4.7f, 0, 12.9f),
            new(8.15f, 0, 13.1f), new(9.0f, 0, 13.8f), new(9.1f, 0, 15.2f), new(8.8f, 0, 17.5f), new(8.4f, 0, 21.5f),
        ];
        RunningFamily.Add(stage, Quails.GambelsQuail, Quails.GambelsQuailChick, chicks: 7, acrossRoad,
            nearEdge: 4, farEdge: 6, start: 6);
        stage.Flight = new FlightPlan { MinHeight = 9, MaxHeight = 12.5f, Depth = 1, Sway = 3, MaxLoops = 1,
            LoopWidth = 9, CloseVisitors = 4 };
    }
}
