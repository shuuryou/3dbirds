using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Shapeshifter;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Kyoto;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// Kyoto in the first week of April, before the gates open. The old weeping cherry is in full flower, and for once
/// there is nobody in front of it.
/// </summary>
public sealed class TempleGarden : Scene
{
    static readonly Vector3 DarkMoss = Hex(0x3D5726);
    static readonly Vector3 LightMoss = Hex(0x6B8038);
    static readonly Vector3 Petals = Hex(0xE79AB4);

    static readonly Vector2 CherrySpot = new(-12.6f, -0.8f);        // (x, z)
    static readonly Vector2 HallSpot = new(13.6f, -8.2f);
    static readonly Vector2 BenchSpot = new(8.0f, 13.6f);

    public override string Id => "temple-garden";
    public override string Name => "Kyoto, cherry blossom";
    public override IReadOnlyList<Func<Cameo>> Cameos => [MeetTheLantern];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        ShapeGround(stage);
        // From near to far, and the ground below it all last: what is hidden costs almost nothing.
        SetOutTea(stage);
        DressForeground(stage);
        StandLanterns(stage);
        PlantCherry(stage);
        BuildTemple(stage);
        GravelCourt.Add(stage);
        // One does not walk on raked gravel. That is exactly why it shows.
        stage.Footprints = new Footprints(stage, GravelCourt.Gravel, lasts: 150,
            softness: (x, z) => GravelCourt.Share(x, z) > 0.95f ? 0.9f : 0);
        FillPond(stage);
        PlantBambooGrove(stage);
        PlantBehindTheWall(stage);
        stage.WithoutShadows(() =>
        {
            LayMoss(stage);
            RaiseHills(stage);
        });
        LetPetalsFall(stage);
        InviteBirds(stage);
    }

    /// <summary>One of the lanterns is not like the others. The gravel is level, so all its heights are 0.</summary>
    static LanternThief MeetTheLantern()
    {
        var bench = new Vector3(BenchSpot.X, 0, BenchSpot.Y);
        return new LanternThief(home: new(-2.4f, 0, 14.6f), table: new(5.85f, 0, 14.6f), bench + TeaBench.ThirdStick,
            bench + TeaBench.Kettle + new Vector3(0, 0.8f, 0));
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 6.0f, 34), Target = new(0, 5.3f, 0), Fov = 38 };
        stage.Look = new Look
        {
            SunDirection = new(-0.62f, 0.56f, 0.55f),       // half past eight, over our left shoulder
            SunColor = Hex(0xFFF0D8),
            SunPower = 2.75f,
            Zenith = Hex(0x3A84D8),
            Horizon = Hex(0xDCEBF4),
            Glow = Hex(0xFFE6C8),
            GlowPower = 0.25f,
            AmbientSky = Hex(0xB4CCEC),
            AmbientGround = Hex(0x9C9884),
            AmbientPower = 0.78f,
            Fog = 0.0032f,
            Mist = 0.16f,
            Clouds = 0.26f,
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float fromCherry = Vector2.Distance(new(x, z), CherrySpot);
            float mound = 0.9f * SmoothStep(7.5f, 1, fromCherry);
            float outsideCourt = 1 - GravelCourt.Share(x, z);
            float awayFromHall = SmoothStep(6, 8, MathF.Abs(x - 13) + 6);
            float bumps = 0.30f * Noise(x * 0.32f + 3, z * 0.32f) * outsideCourt * awayFromHall;
            float moss = 0.10f * outsideCourt * SmoothStep(5, 8, z);
            float hill = SmoothStep(-30, -130, z) * (13 + 9 * Noise(x * 0.018f + 5, z * 0.016f));
            float land = mound + bumps + moss + hill;
            float bank = SmoothStep(0.55f, -0.6f, Pond.ToShore(x, z));
            return float.Lerp(land, Pond.Level - 0.7f, bank);
        };
    }

    static void LayMoss(Stage stage) =>
        Terrain.Add(stage, (x, z, _) => GroundColor(x, z), columns: 110, rows: 84, skipBelow: Pond.Level - 0.1f);

    static Vector3 GroundColor(float x, float z)
    {
        float patches = 0.7f * Noise(x * 0.42f, z * 0.42f) + 0.3f * Noise(x * 1.7f, z * 1.7f);
        var moss = Mix(DarkMoss, LightMoss, patches);
        // So many petals have come down under the tree that the moss itself is pink.
        float fallen = SmoothStep(8, 3.5f, Vector2.Distance(new(x, z), CherrySpot + new Vector2(1, 1.5f)));
        moss = Mix(moss, Petals, 0.95f * fallen * (0.55f + 0.45f * Noise(x * 1.3f + 9, z * 1.3f)));
        // Darker between the ridges, or the raking would not show.
        return Mix(moss, GravelCourt.Gravel * 0.78f, GravelCourt.Share(x, z));
    }

    static void FillPond(Stage stage)
    {
        Pond.Fill(stage);
        Pond.LineWithStones(stage);
        Pond.FloatPetals(stage);
        Pond.KeepKoi(stage);
        for (int i = 0; i < 9; i++)             // iris leaves in the shallows; the flowers come in May
        {
            float x = i < 5 ? stage.Between(6.2f, 8.2f) : stage.Between(-8.4f, -6.8f);
            var spot = new Vector3(x, 0, stage.Between(0.2f, 2.6f));
            Reeds.Add(stage, spot, count: 20, height: 1.15f, Hex(0x6E9A48), spread: 0.45f);
        }
    }

    // ---- Left: the cherry ---------------------------------------------------------------------------------

    static void PlantCherry(Stage stage)
    {
        Vector3[] boughs = [new(8.2f, 2.9f, 3.0f), new(-5.6f, 2.5f, 4.6f), new(5.2f, 4.5f, 4.2f)];
        WeepingCherry.Add(stage, stage.OnGround(CherrySpot.X, CherrySpot.Y), height: 11.2f, reach: 6.8f, twigs: 500,
            boughs, stage.SideA);
        for (int i = 0; i < 5; i++)
        {
            var spot = stage.OnGround(-17 + i * 2.1f + stage.Between(-0.4f, 0.4f), stage.Between(4.6f, 6));
            ClippedAzalea.Add(stage, spot, stage.Between(0.6f, 0.95f));
        }
    }

    // ---- Right: the temple --------------------------------------------------------------------------------

    static void BuildTemple(Stage stage)
    {
        TempleHall.Add(stage, stage.OnGround(HallSpot.X, HallSpot.Y) with { Y = 0.1f }, yaw: -14, stage.SideB);
        var rail = ArchedBridge.Add(stage, new(-5.2f, 0.35f, -8.6f), new(7.4f, 0.35f, -6.2f), rise: 1.75f);
        // The flock flies from left to right. Only the far end of the bridge counts as right.
        float from = rail.Length * 0.62f;
        new PerchRow([rail.PointAt(from), rail.PointAt(rail.Length * 0.8f), rail.PointAt(rail.Length * 0.97f)],
            rail.Facing).AddPerches(stage.SideB, gap: 0.52f);
        GardenWall.Add(stage, new(-41, -16.5f), new(8.5f, -16.5f));
        GardenWall.Add(stage, new(18.6f, -13), new(40, -13));
        Pagoda.Add(stage, stage.OnGround(5.5f, -66), yaw: 24, scale: 0.86f);
    }

    static void SetOutTea(Stage stage)
    {
        TeaBench.Add(stage, stage.OnGround(BenchSpot.X, BenchSpot.Y), stage.SideB);
        // A younger cherry leans in from the right, out of the picture for the most part.
        CherryTree.Add(stage, stage.OnGround(20.5f, 0.5f), height: 8.5f, tufts: 4200, depth: 0.45f, stage.SideB);
    }

    // ---- Everywhere ---------------------------------------------------------------------------------------

    static void StandLanterns(Stage stage)
    {
        StoneLantern.Add(stage, stage.OnGround(-8.2f, 4.9f), post: 0.95f, Trickster.Size, yaw: 12);
        StoneLantern.Add(stage, stage.OnGround(8.8f, 2.4f), post: 0.95f, Trickster.Size, yaw: 25);
        StoneLantern.Add(stage, stage.OnGround(-1.2f, -13.6f), post: 0.9f, Trickster.Size, yaw: 5);
        var topOfFirst = new Vector3(0, 0.95f + Trickster.Size * 1.09f, 0);
        stage.SideA.Add(new Perch(stage.OnGround(-8.2f, 4.9f) + topOfFirst, Vector3.UnitY));
    }

    static void DressForeground(Stage stage)
    {
        (float X, float Z, float Size)[] cushions =
        [
            (-13.9f, 15.9f, 1.0f), (-12.3f, 18.2f, 0.7f), (13.4f, 17.6f, 0.95f), (11.8f, 18.8f, 0.6f),
            (-15.2f, 12, 0.9f),
        ];
        foreach (var (x, z, size) in cushions)
            ClippedAzalea.Add(stage, stage.OnGround(x, z), size);
        for (int i = 0; i < 70; i++)
        {
            var spot = new Vector3(stage.Between(-14, 14), 0, stage.Between(17.1f, 20.5f));
            Reeds.Add(stage, spot, count: 12, height: 0.34f, Hex(0x7C9C3E), spread: 0.45f, width: 0.035f);
        }
        for (int i = 0; i < 110; i++)           // and a little of it wherever the gardener has not been this week
        {
            float x = stage.Between(-21, 21);
            float z = stage.Between(-13, 8);
            if (Pond.ToShore(x, z) < 1 || Vector2.Distance(new(x, z), HallSpot) < 6) continue;
            Reeds.Add(stage, new(x, 0, z), count: 7, height: 0.24f, Hex(0x6E8C38), spread: 0.4f, width: 0.045f);
        }
        DeerScarer.Add(stage, stage.OnGround(-11.4f, 13.2f), yaw: -24);
        BambooFence.Add(stage, new(-19, 9.4f), new(-9.4f, 8.6f), stage.SideA);
        // Under the tree they lie thick, and everywhere else the wind has left a few.
        Blossom.Strew(stage, 1200, () => CherrySpot + new Vector2(1.5f, 3) + InDisc(stage, 7.5f), height: 0.03f);
        Blossom.Strew(stage, 900, () => new(stage.Between(-9, 16), stage.Between(7, 20)), height: 0.05f);
    }

    static Vector2 InDisc(Stage stage, float radius)
    {
        var spot = OnCircle(stage.Between(0, MathF.Tau), radius * MathF.Sqrt(stage.Rng.NextSingle()));
        return new Vector2(spot.X, spot.Z);
    }

    static void PlantBambooGrove(Stage stage)
    {
        for (int i = 0; i < 96; i++)
        {
            bool isLeft = i % 3 != 0;
            float z = stage.Between(-31, -18.5f);
            float x = isLeft ? stage.Between(-33, -8 + (z + 18) * 0.35f) : stage.Between(18, 36);
            Bamboo.Add(stage, stage.OnGround(x, z), stage.Between(9.5f, 15), leaves: 30);
        }
    }

    static void PlantBehindTheWall(Stage stage)
    {
        (float X, float Z, float Height, float Depth)[] cherries =
        [
            (-3.5f, -21, 6.2f, 0.30f), (3.2f, -24, 6.8f, 0.7f), (11.5f, -27, 8, 0.35f), (-9, -34, 9, 0.6f),
            (0.5f, -43, 8.5f, 0.2f), (14, -48, 10, 0.7f), (-16, -52, 11, 0.3f), (-27, -46, 10, 0.6f),
        ];
        foreach (var (x, z, height, depth) in cherries)
            CherryTree.Add(stage, stage.OnGround(x, z), height, tufts: 700, depth);
        for (int i = 0; i < 24; i++)            // cedars around the foot of the pagoda
        {
            float x = stage.Between(-42, 52);
            float z = stage.Between(-88, -62);
            if (MathF.Abs(x - 5.5f) < 8) z = -86;
            Conifer.Add(stage, stage.OnGround(x, z), stage.Between(10, 16), snow: 0, green: Hex(0x3C5E40));
        }
    }

    static void RaiseHills(Stage stage)
    {
        Canopy.Add(stage, new(-62, 0, -100), new(85, 22, 60), crown: 5.5f, Hex(0x2B4E46), Hex(0x7FA566),
            columns: 105, rows: 24);
        Canopy.Add(stage, new(70, 0, -104), new(80, 17, 60), crown: 5.5f, Hex(0x2C4D48), Hex(0x77A06A),
            columns: 105, rows: 24);
        Ridge.Add(stage, z: -215, height: 38, vary: 13, scale: 0.075f, Hex(0x5F88A4), top: Hex(0x6F98B4));
        Ridge.Add(stage, z: -330, height: 66, vary: 20, scale: 0.05f, Hex(0x84A8C8), top: Hex(0x90B2D0));
    }

    static void LetPetalsFall(Stage stage)
    {
        var drift = new Vector3(0.65f, -0.62f, 0.12f);
        stage.Flakes = new Flakes(Count: 620, Size: 0.075f, Fall: drift, Hex(0xF6BFD0), Leaf: true);
        stage.LooseLeaves = new LooseLeaves(Blossom.PetalColors, Size: 0.115f, drift, PerTakeOff: 36, Glow: 0.12f);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(WhiteEyes.JapaneseWhiteEye, 1)];
        stage.BirdCount = 40;
        stage.Flight = new FlightPlan
        {
            MinHeight = 7.5f, MaxHeight = 10.5f, Depth = 1, Sway = 3, MinRest = 14, MaxRest = 22,
            CloseVisitors = 4,
        };
    }
}
