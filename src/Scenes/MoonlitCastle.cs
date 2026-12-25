using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Ghost;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Castle;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// A ruined castle on a rock above a river, under a moon that is much too large. The jackdaws cannot sleep, and they
/// are not the only ones.
/// </summary>
public sealed class MoonlitCastle : Scene
{
    public override string Id => "moonlit-castle";
    public override string Name => "The castle, full moon";

    public override IReadOnlyList<Func<Cameo>> Cameos =>
        [() => new BedsheetGhost(Graveyard.OpenGrave, Graveyard.EdgeOfLid, Keep.BlindSpot, Keep.WallFacing,
            Graveyard.Stones)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        AddFillLight(stage);
        stage.Ground = Crag.GroundAt;
        // From near to far, and the ground last: what is hidden costs almost nothing.
        GrowForeground(stage);
        Graveyard.Add(stage);
        Keep.Add(stage);
        Chapel.Add(stage);
        Crag.ScatterStones(stage);
        PlantDeadTree(stage);
        Valley.Add(stage);
        stage.WithoutShadows(() => Crag.LayGround(stage));
        InviteBirds(stage);
        InviteOwls(stage);
    }

    /// <summary>
    /// The moon is in the picture, so all the light comes from behind. We see the shadow side of everything: outlines,
    /// silver edges, and long shadows that point at us.
    /// </summary>
    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 6.5f, 33), Target = new(0, 7.7f, 0), Fov = 41, Drift = 1.2f };
        stage.Look = new Look
        {
            SunDirection = new(-0.045f, 0.245f, -1),
            SunColor = Hex(0xD6E4FF),
            SunPower = 4.8f,
            Disc = new SunDisc(Radius: 4.6f, Hex(0xF2F5FF), Power: 1.25f, Seas: 0.50f),
            Zenith = Hex(0x070D1E),
            Horizon = Hex(0x34485F),
            Glow = Hex(0x9AB2D4),
            GlowPower = 0.36f,
            AmbientSky = Hex(0x7088B0),
            AmbientGround = Hex(0x505E78),
            AmbientPower = 0.62f,
            NightVision = 0.78f,
            RimLight = 0.09f,
            Exposure = 0.78f,
            Fog = 0.0026f,
            Mist = 0.30f,
            MistHeight = 5,
            Clouds = 0.29f,
            Stars = 0.8f,
        };
    }

    /// <summary>
    /// The cameraman's secret. With nothing but the moon behind them, walls and stones would be as flat as cut
    /// paper. Two weak blue lamps, high up and out of sight, give everything a left and a right side.
    /// </summary>
    static void AddFillLight(Stage stage)
    {
        stage.Lamps.Add(new Lamp(new(-24, 10, 16), Hex(0x9CB0D4), Power: 190, Reach: 48));
        stage.Lamps.Add(new Lamp(new(4, 12, 15), Hex(0x94A8CC), Power: 100, Reach: 40));
        VisitorLight.Add(stage, Hex(0xB4C6E8), power: 40);
    }

    static void PlantDeadTree(Stage stage)
    {
        var branches = new List<Perch>();
        BareTree.Add(stage, stage.OnGround(-5.2f, -6.2f), height: 10.5f, Hex(0x4C5260), branches);
        stage.SideA.AddRange(branches.Where((_, i) => i % 7 == 0));
    }

    static void GrowForeground(Stage stage)
    {
        for (int i = 0; i < 100; i++)
        {
            var spot = new Vector3(stage.Between(-13, 13), 0, stage.Between(12.6f, 15.8f));
            Reeds.Add(stage, spot, count: 14, height: 0.42f, Hex(0x7E9A84), spread: 0.55f, width: 0.04f);
        }
        for (int i = 0; i < 300; i++)
        {
            var spot = new Vector3(stage.Between(-19, 21), 0, stage.Between(-5, 11));
            if (MathF.Abs(spot.X - Crag.PathAt(spot.Z)) < 1.3f) continue;
            Reeds.Add(stage, Graveyard.BesideOpenGrave(spot), count: 9, height: 0.27f, Hex(0x7E9A84), spread: 0.60f,
                width: 0.045f);
        }
    }

    static void InviteBirds(Stage stage)
    {
        GroundPerches.Add(stage, stage.SideA, minX: -12, maxX: -2.5f, minZ: 3.5f, maxZ: 12, count: 26, gap: 1.0f);
        GroundPerches.Add(stage, stage.SideB, minX: 4, maxX: 14, minZ: 3.5f, maxZ: 12, count: 26, gap: 1.0f);
        stage.Residents = [(Crows.Jackdaw, 1)];
        stage.BirdCount = 34;
        stage.BirdSize = 0.5f;
        // High enough to pass in front of the moon.
        stage.Flight = new FlightPlan { MinHeight = 11, MaxHeight = 14.5f, Depth = -2, Sway = 3,
            CloseVisitors = 4 };
    }

    static void InviteOwls(Stage stage)
    {
        stage.Loners.Add(new OwlOnWatch(stage, Graveyard.OwlPost(stage), yaw: 0.35f, stage.Rng));
        stage.Loners.Add(new OwlOnTheWing(stage, OverTheValley, roundSeconds: 58, start: 0.1f, stage.Rng));
    }

    /// <summary>Low over the woods from left to right, and back behind the castle where nobody sees it.</summary>
    static Vector3 OverTheValley(float share)
    {
        float angle = share * MathF.Tau;
        return new Vector3(
            -46 * MathF.Cos(angle),
            12 + 5.5f * MathF.Sin(angle) + 0.8f * MathF.Sin(angle * 7),
            -22 + 9 * MathF.Sin(angle));
    }
}
