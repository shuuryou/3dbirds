using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Rain;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Rooftops;
using Birds3D.Species.Families;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The roofs of an old industrial town at the end of a wet November day. The rain has nearly stopped, there is one
/// strip of copper left under the clouds, and the crows are going over the day once more before bed.
/// </summary>
public sealed class RainyRooftops : Scene
{
    public override string Id => "rainy-rooftops";
    public override string Name => "The rooftops, rain at dusk";

    public override IReadOnlyList<Func<Cameo>> Cameos =>
        [() => new LostUmbrella(RoofGarden.Bucket, RoofGarden.WaterInBucket)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        WetRoof.Add(stage);
        BuildLeftSide(stage);
        BuildRightSide(stage);
        FurnishTheMiddle(stage);
        RoofGarden.Add(stage);
        OldCity.Add(stage);
        LightTheForeground(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 7.4f, 33), Target = new(0, 5.0f, 0) };
        stage.Look = new Look
        {
            // Low on the left and a little behind the houses: it only finds the edges of things.
            SunDirection = new(-0.86f, 0.30f, -0.22f),
            SunColor = Hex(0xFF9A38),
            SunPower = 1.5f,
            Zenith = Hex(0x1F303E),
            Horizon = Hex(0x78848A),
            Glow = Hex(0xFF7430),
            GlowPower = 1.5f,
            AmbientSky = Hex(0x86A3BC),
            AmbientGround = Hex(0x4C5056),
            AmbientPower = 0.55f,
            Fog = 0.0056f,
            Mist = 0.15f,
            Clouds = 0.74f,
            Wetness = 0.75f,
            Exposure = 0.85f,
        };
        stage.Flakes = new Flakes(Count: 3600, Size: 0.009f, Fall: new(1.1f, -10, 0.2f), Hex(0xC9D3DC),
            Streak: 0.55f);
    }

    static void BuildLeftSide(Stage stage)
    {
        WaterTower.Add(stage, new(-11.8f, 0, -2.6f), legs: 3.7f, radius: 2.25f, tank: 3.7f, stage.SideA);
        PigeonLoft.Add(stage, new(-6.6f, 0, -4.6f), yaw: 8, stage.SideA);
        BrickChimney.Add(stage, new(-18.4f, 0, 1.5f), pots: 3, height: 3.4f, stage.SideA, smoking: 1);
        BrickChimney.Add(stage, new(-12.9f, 0, 9.6f), pots: 2, height: 1.7f, stage.SideA);
        GroundPerches.Add(stage, stage.SideA, minX: -10.5f, maxX: -2, minZ: 3.5f, maxZ: 11, count: 18, gap: 1.2f);
    }

    static void BuildRightSide(Stage stage)
    {
        StairHouse.Add(stage, new(12.2f, 0, -2.6f), stage.SideB);
        BrickChimney.Add(stage, new(18.2f, 0, 1.2f), pots: 4, height: 3.0f, stage.SideB, smoking: 2);
        Aerial.Add(stage, new(7.3f, 0, -3.2f), boomHeight: 5.0f, yaw: 16, length: 3.0f, stage.SideB);
        GroundPerches.Add(stage, stage.SideB, minX: 2, maxX: 10.5f, minZ: 3.5f, maxZ: 11, count: 18, gap: 1.2f);
    }

    static void FurnishTheMiddle(Stage stage)
    {
        Skylight.Add(stage, new(1.4f, 0, -4.4f), length: 4.6f, width: 2.2f, perches: null);
        Ventilator.Add(stage, new(-2.6f, 0, -6.2f), height: 0.8f, radius: 0.50f, turnsPerSecond: 0.45f);
        Ventilator.Add(stage, new(13.1f, 0, 9.4f), height: 0.75f, radius: 0.62f, turnsPerSecond: 0.38f);
        Ventilator.Add(stage, new(15.2f, 0, 8.0f), height: 1.15f, radius: 0.45f, turnsPerSecond: 0.6f);
    }

    /// <summary>
    /// Lamps behind the viewer, as on any film set. Without them everything on this side of the evening light would
    /// be a dark shape. One stands low, so that it also shines in under the edge of an umbrella. The third is only for
    /// the open space in the middle, where something may turn up.
    /// </summary>
    static void LightTheForeground(Stage stage)
    {
        stage.Lamps.Add(new Lamp(new(-9, 9, 21), Hex(0xD6E0EA), Power: 62, Reach: 34));
        stage.Lamps.Add(new Lamp(new(6, 1.6f, 20), Hex(0xFFDDB8), Power: 40, Reach: 34));
        stage.Lamps.Add(new Lamp(RoofGarden.Bucket + new Vector3(-1.5f, 4, 5), Hex(0xF4E8DA), Power: 40, Reach: 11));
        VisitorLight.Add(stage, Hex(0xE6E4E0));
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Crows.HoodedCrow, 5), (Crows.CarrionCrow, 3)];
        stage.BirdCount = 22;
        stage.BirdSize = 0.5f;              // a crow fits on a chimney pot
        stage.Flight = new FlightPlan
        {
            MinHeight = 9,
            MaxHeight = 12,
            Depth = -1,
            Sway = 3,
            MaxLoops = 1,
            LoopWidth = 9,
            CloseVisitors = 4,
        };
    }
}
