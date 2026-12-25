using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Faroes;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The edge of a Faroe island between two showers. We stand on top of the cliff and look along it, down to the surf.
/// The puffins live in the turf on the left and stand about on the sea stack on the right.
/// </summary>
public sealed class PuffinCliffs : Scene
{
    static readonly Vector3 Grass = Hex(0x638432);
    static readonly Vector3 LushGrass = Hex(0x4C7A2E);
    static readonly Vector3 DryGrass = Hex(0xA39A4E);
    static readonly Vector3 DarkRock = Hex(0x26262B);

    static readonly SeaStack Stack = new(Center: new(14.2f, -8.5f), Radii: new(6.8f, 5.6f), Shoulder: 1.0f, Peak: 5.6f,
        PeakAt: new(2.9f, -1.8f), Column: 1.0f);

    // In the bank, with the doorstep on the grass: X, Z, and which way the hole looks.
    static readonly (float X, float Z, float Yaw)[] Burrows =
    [
        (Coast.KnollDoor.X, Coast.KnollDoor.Y, 16), (-10.4f, 6.3f, 14), (-14.6f, 6.1f, 4), (-7.2f, 6.0f, 24),
    ];

    public override string Id => "puffin-cliffs";
    public override string Name => "Puffin cliffs, between two showers";
    public override IReadOnlyList<Func<Cameo>> Cameos =>
        [() => new SheepInJumper(doorstep: new(Burrows[0].X, Burrows[0].Z), Burrows[0].Yaw)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        ShapeGround(stage);
        Coast.RaiseCliffs(stage);
        Coast.LayEdge(stage, MeadowColor);
        RaiseStacks(stage);
        RaiseDistance(stage);
        Settle(stage);
        DigBurrows(stage);
        GrowTurf(stage);
        GrowThrift(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 8, 36), Target = new(0, 2, 0) };
        stage.Look = new Look
        {
            SunDirection = new(0.62f, 0.44f, 0.60f),        // low, from the right, and just out of the clouds
            SunColor = Hex(0xFFE6B8),
            SunPower = 3.2f,
            Zenith = Hex(0x3E5F84),
            Horizon = Hex(0xB4C6D0),
            Glow = Hex(0xFFE2B0),
            GlowPower = 0.2f,
            AmbientSky = Hex(0x94B2D0),
            AmbientGround = Hex(0x6E7466),
            AmbientPower = 0.62f,
            Fog = 0.0024f,
            Clouds = 0.62f,
            CloudShadows = 0.62f,
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    static void ShapeGround(Stage stage)
    {
        stage.Water = new Water(Coast.SeaLevel, Hex(0x1B4A5C), Chop: 1.7f);
        stage.Ground = Coast.Ground;
        Terrain.Add(stage, (x, z, normal) => GroundColor(x, z, normal), skipBelow: Coast.SeaLevel - 1);
    }

    static Vector3 MeadowColor(float x, float z)
    {
        float patches = 0.65f * Noise(x * 0.35f, z * 0.35f) + 0.35f * Noise(x * 1.5f, z * 1.5f);
        var grass = Mix(LushGrass, Grass, SmoothStep(0.25f, 0.6f, patches));
        return Mix(grass, DryGrass, 0.7f * SmoothStep(0.60f, 0.85f, Noise(x * 0.6f + 30, z * 0.6f)));
    }

    static Vector3 GroundColor(float x, float z, Vector3 normal)
    {
        // What is too steep for grass lies behind the columns, and shows as darkness in the cracks between them.
        float steep = SmoothStep(0.75f, 0.55f, normal.Y);
        // A tile blends the colors of its corners. So the dark begins on land, under the turf along the edge, or the
        // green of the last corner would run down the cliff.
        float nearEdge = SmoothStep(1.1f, 0.7f, Coast.Inland(x, z));
        return Mix(MeadowColor(x, z), DarkRock, MathF.Max(steep, nearEdge));
    }

    static void RaiseStacks(Stage stage)
    {
        Stack.Add(stage, Grass, stage.SideB);
        SeaStack[] others =
        [
            new(new(1.5f, -19), new(2.0f, 1.7f), Shoulder: -7.2f, Peak: 1.0f, PeakAt: new(0.3f, 0), Column: 0.95f),
            new(new(24.5f, -30), new(4.4f, 4), Shoulder: -1.5f, Peak: 9, PeakAt: new(-0.8f, 0), Column: 1.3f),
            new(new(17, -92), new(8, 7), Shoulder: 2, Peak: 15, PeakAt: new(1.2f, 0), Column: 2.4f),
        ];
        foreach (var stack in others)
            stack.Add(stage, Grass);
    }

    static void RaiseDistance(Stage stage)
    {
        FarIsland.Add(stage, new(-150, Coast.SeaLevel, -190), size: new(150, 44, 60), summit: 0.88f);
        FarIsland.Add(stage, new(40, Coast.SeaLevel, -300), size: new(170, 62, 70), summit: 0.22f);
        FarIsland.Add(stage, new(-40, Coast.SeaLevel, -420), size: new(150, 40, 70), summit: 0.7f);
    }

    static void Settle(Stage stage)
    {
        TurfCottage.Add(stage, stage.OnGround(-20.5f, -11), yaw: 32, Grass);
        (float X, float Z, float Yaw)[] flock =
            [(-13.0f, -12.5f, -100), (-13.4f, -7.2f, 80), (-16.5f, -20, -70), (-14.2f, -24, 110)];
        foreach (var (x, z, yaw) in flock)
            GrazingSheep.Add(stage, stage.OnGround(x, z), yaw);
        Lighthouse.Add(stage, stage.OnGround(0.5f, -40), height: 9);
    }

    static void DigBurrows(Stage stage)
    {
        foreach (var (x, z, yaw) in Burrows)
            Burrow.Add(stage, stage.OnGround(x, z), yaw, size: 0.62f, MeadowColor);
    }

    // ---- What grows ---------------------------------------------------------------------------------------

    static void GrowTurf(Stage stage)
    {
        for (int i = 0; i < 4000; i++)
        {
            // From just in front of our feet back to the cottage, thinner and thinner.
            float z = 23 - 44 * MathF.Pow(stage.Rng.NextSingle(), 1.5f);
            float x = Coast.EdgeAt(z) - stage.Between(0, 1) * (22 - z * 0.3f);
            float inland = Coast.Inland(x, z);
            if (inland < 0.1f) continue;
            var color = Mix(Grass, DryGrass, 0.6f * Noise(x * 0.6f + 30, z * 0.6f) * stage.Rng.NextSingle());
            // Longest where it hangs over the edge, and nobody can graze it.
            float height = inland < 1 ? stage.Between(0.35f, 0.55f) : stage.Between(0.16f, 0.38f);
            height *= float.Lerp(0.35f, 1, SmoothStep(0.5f, 1.5f, MathF.Abs(z - Coast.PathZ)));     // trodden
            height *= MathF.Min(1, Burrows.Min(burrow => GrassLeftAt(burrow.X, burrow.Z, x, z)));
            Turf.AddTuft(stage, OnMeadow(x, z), blades: 6, height, color);
        }
        for (float z = 21; z > -46; z -= 0.16f)
        {
            var spot = OnMeadow(Coast.EdgeAt(z) - stage.Between(0.1f, 0.6f), z);
            Turf.AddTuft(stage, spot, blades: 8, stage.Between(0.35f, 0.6f), Grass);
        }
    }

    /// <summary>On the turf, which reaches the very edge; the terrain begins to fall a little earlier.</summary>
    static Vector3 OnMeadow(float x, float z) => new(x, Coast.Meadow(x, z), z);

    /// <summary>0 on a doorstep, where feet have worn away the grass, 1 from a meter away.</summary>
    static float GrassLeftAt(float doorX, float doorZ, float x, float z) =>
        SmoothStep(0.5f, 1, Vector2.Distance(new(doorX, doorZ), new(x, z)));

    /// <summary>Sea pinks: cushions of flowers that only grow where the salt spray keeps everybody else away.</summary>
    static void GrowThrift(Stage stage)
    {
        for (int i = 0; i < 40; i++)
        {
            float z = stage.Between(-2, 20);
            float x = Coast.EdgeAt(z) - stage.Between(0.5f, 3.2f);
            Flowers.Add(stage, new(x, 0, z), count: 9, height: 0.32f, size: 0.085f, petals: Hex(0xD97BA6),
                heart: Hex(0xB0507E), spread: 0.45f, cup: 0.9f);
        }
        for (int i = 0; i < 26; i++)
        {
            var spot = new Vector3(stage.Between(-16, 0), 0, stage.Between(8, 20));
            Flowers.Add(stage, spot, count: 5, height: 0.24f, size: 0.06f, petals: Hex(0xF0CC3A), heart: Hex(0xC08A20),
                spread: 0.7f, cup: 0.6f);
        }
    }

    static void InviteBirds(Stage stage)
    {
        GroundPerches.Add(stage, stage.SideA, minX: -18, maxX: -5.5f, minZ: -4, maxZ: 3.2f, count: 44, gap: 1.0f);
        GroundPerches.Add(stage, stage.SideA, minX: -13, maxX: -0.5f, minZ: 9.4f, maxZ: 13.2f, count: 16, gap: 1.2f);
        GroundPerches.Add(stage, stage.SideA, minX: -6, maxX: -2, minZ: 2, maxZ: 8, count: 14, gap: 1.0f);
        // Steering only looks a moment ahead, too late for a wall. So for the birds, and only for them, the land begins
        // with a ramp of air: whoever comes in below the edge is lifted over it in time.
        stage.Ground = Coast.GroundWithRamp;
        stage.SideA.RemoveAll(perch => Coast.Inland(perch.Position.X, perch.Position.Z) < 0.5f);
        stage.Track = (new(-14.5f, 0, Coast.PathZ), new(-3.9f, 0, Coast.PathZ));
        stage.Residents = [(Auks.Puffin, 4), (Auks.PuffinWithFish, 1)];
        stage.BirdCount = 34;
        stage.BirdSize = 0.45f;             // knee-high to the sheep
        stage.Flight = new FlightPlan
        {
            MinHeight = 6,
            MaxHeight = 9.5f,
            Depth = -3,
            Sway = 3,
            MaxLoops = 1,
            LoopWidth = 10,
            CloseVisitors = 4,
        };
    }
}
