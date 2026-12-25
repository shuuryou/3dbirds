using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// Sunrise over a soda lake in the Rift Valley. The water is as bitter as washing-up liquid and as warm as a bath, and
/// for a flamingo there is no better address. Everything here stands against the light: it lives by outlines and by the
/// mirror below them.
/// </summary>
public sealed class SodaLake : Scene
{
    const float WadingDepth = 0.32f;        // meters

    static readonly Vector2 AcaciaSpot = new(-18.5f, -3);       // on the map: x and z

    static readonly Vector3 Grass = Hex(0x8A6A40);
    static readonly Vector3 DryGrass = Hex(0xE0B060);
    static readonly Vector3 Mud = Hex(0x5A3E38);
    static readonly Vector3 SodaCrust = Hex(0xEBD6CC);

    public override string Id => "soda-lake";
    public override string Name => "The soda lake, sunrise";

    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new LastInLine()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        ShapeGround(stage);
        RaiseVolcano(stage);
        PlantAcacias(stage);
        BuildMounds(stage);
        LitterBeach(stage);
        LeaveTracksInTheMud(stage);
        GrowGrass(stage);
        LetTheGiraffesPass(stage);
        CrowdTheFarSide(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 3.9f, 33), Target = new(0, 5.0f, 0), Drift = 1.1f };
        stage.Look = new Look
        {
            SunDirection = new(-0.15f, 0.088f, -1),         // five degrees up, straight across the lake
            SunColor = Hex(0xFF9A4A),
            SunPower = 2.6f,
            Disc = new SunDisc(Radius: 3.9f, Hex(0xFF6A1C), Power: 3.0f),
            Zenith = Hex(0x5A68A4),
            Horizon = Hex(0xEE9A62),
            Glow = Hex(0xFF7A2A),
            GlowPower = 0.50f,
            // What we see of everything is its shadow side, and that gets its light from the violet sky behind us.
            AmbientSky = Hex(0xC4B2CC),
            AmbientGround = Hex(0xB48A84),
            AmbientPower = 0.56f,
            Exposure = 0.66f,
            Fog = 0.0021f,
            Mist = 0.68f,
            MistHeight = 13,
            Clouds = 0.30f,
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    /// <summary>
    /// How surely a place is dry land: 0 is lake, 1 is land. The far shore, a bank on the left with a tongue of land
    /// for the big acacia, a sandbank that comes in from the right, and the beach on which we stand.
    /// </summary>
    static float OnLand(float x, float z)
    {
        float ragged = (Noise(x * 0.17f + 3, z * 0.17f) - 0.5f) * 5 + (Noise(x * 0.6f, z * 0.6f + 8) - 0.5f) * 1.4f;
        float farShore = SmoothStep(-46, -52, z + ragged);
        float leftBank = SmoothStep(0, -4, x + 19 + ragged * 0.5f - 0.10f * (z + 6) * (z + 6) * 0.12f);
        float fromAcacia = new Vector2((x - AcaciaSpot.X + 2.5f) / 5.6f, (z - AcaciaSpot.Y + 0.6f) / 2.7f).Length();
        float tongue = SmoothStep(1.05f, 0.55f, fromAcacia + ragged * 0.05f);
        float fromSpit = new Vector2((x - 25) / 15.5f, (z + 9) / 3.6f).Length();
        float spit = SmoothStep(1.12f, 0.80f, fromSpit + ragged * 0.03f);
        float beach = 0.55f * SmoothStep(15.6f, 19.5f, z + ragged * 0.55f);
        return MathF.Max(MathF.Max(farShore, tongue), MathF.Max(leftBank, MathF.Max(spit, beach)));
    }

    static void ShapeGround(Stage stage)
    {
        stage.Water = new Water(Level: 0, Hex(0x8A5A50), Chop: 0.10f, ReflectsWorld: true, Sheen: 0.62f);
        stage.Ground = (x, z) =>
        {
            // A bar just below the surface runs along the front, where they parade: there one can see their feet.
            float bar = SmoothStep(10.8f, 12.0f, z) * SmoothStep(15.6f, 14.3f, z);
            float bed = -0.24f + 0.13f * bar + 0.05f * (Noise(x * 0.3f, z * 0.3f) - 0.5f);
            float land = 0.34f + 0.30f * Noise(x * 0.2f + 5, z * 0.2f);
            float plain = SmoothStep(-60, -190, z) * 5 * Noise(x * 0.011f + 4, z * 0.011f);
            return float.Lerp(bed, land + plain, OnLand(x, z));
        };
        Terrain.Add(stage, (x, z, _) => GroundColor(stage, x, z));
        // Mud keeps what it is given, but only where it is wet: higher up there is grass.
        stage.Footprints = new Footprints(stage, Mix(Mud, SodaCrust, 0.15f), lasts: 240,
            softness: (x, z) => SmoothStep(0.42f, 0.26f, stage.Ground(x, z)));
    }

    /// <summary>Where the lake dries up it leaves its salt: a white seam all along the water.</summary>
    static Vector3 GroundColor(Stage stage, float x, float z)
    {
        float height = stage.Ground(x, z);
        var mud = Mix(Mud, SodaCrust, SmoothStep(0.20f, 0.05f, height) * (0.6f + 0.4f * Noise(x * 1.5f, z * 1.5f)));
        var grass = Mix(Grass, DryGrass, Noise(x * 0.5f, z * 0.5f));
        return Mix(mud, grass, SmoothStep(0.22f, 0.42f, height));
    }

    /// <summary>
    /// The mountain itself stands firmly on the ground. It is the haze (MistHeight) that takes its feet away.
    /// </summary>
    static void RaiseVolcano(Stage stage)
    {
        Ridge.Add(stage, z: -300, height: 13, vary: 8, scale: 0.06f, Hex(0x7A6E92));
        Mountain.Add(stage, new(104, -4, -350), radius: 190, height: 76, Hex(0x30346A), Hex(0xFFF6F4),
            snowLine: 0.62f, rough: 0.26f, volcano: true, snowEdge: 0.12f);
    }

    static void PlantAcacias(Stage stage)
    {
        Acacia.Add(stage, stage.OnGround(AcaciaSpot.X, AcaciaSpot.Y), height: 9.0f, lean: 0.16f, limbs: 13);
        (float X, float Z, float Height, float Lean)[] distant =
        [
            (-33, -34, 8.5f, 0.10f), (-27, -58, 7.5f, -0.08f), (34, -56, 8.5f, -0.12f), (22, -64, 7, 0.1f),
            (-52, -70, 9, 0.1f), (56, -74, 9, 0.05f), (3, -78, 7, -0.1f), (41, -72, 6.5f, 0.12f), (-9, -92, 7.5f, 0),
        ];
        foreach (var (x, z, height, lean) in distant)
            Acacia.Add(stage, stage.OnGround(x, z), height, lean, limbs: 7);
    }

    static void BuildMounds(Stage stage)
    {
        TermiteMound.Add(stage, stage.OnGround(18.6f, -9.4f), height: 3.4f, towers: 4);
        TermiteMound.Add(stage, stage.OnGround(23.5f, -11), height: 2.1f, towers: 2);
        TermiteMound.Add(stage, stage.OnGround(-24, -9), height: 2.6f, towers: 3);
    }

    /// <summary>Stones with a rim of salt, and what a million flamingos leave behind: feathers.</summary>
    static void LitterBeach(Stage stage)
    {
        for (int i = 0; i < 70; i++)
        {
            var spot = stage.OnGround(stage.Between(-13, 13), stage.Between(15.2f, 20.5f));
            float size = 0.05f + 0.16f * MathF.Pow(stage.Rng.NextSingle(), 3);
            var stone = Mix(Hex(0x4A3634), SodaCrust, 0.7f * stage.Rng.NextSingle());
            stage.Solid.Blob(spot, new Vector3(1.3f, 0.6f, 1) * size, detail: 1, lumpiness: 0.2f, i,
                direction => (stone * (0.8f + 0.3f * direction.Y)).Jitter(stage.Rng, 0.08f));
        }
        for (int i = 0; i < 900; i++)       // the crust itself, in thin plates right along the water
        {
            float x = stage.Between(-13.5f, 13.5f);
            float z = stage.Between(14.8f, 19);
            float height = stage.Ground(x, z);
            if (height is < -0.01f or > 0.06f) continue;
            stage.Solid.Tube(new(x, height - 0.02f, z), new(x, height + 0.012f, z), stage.Between(0.05f, 0.17f),
                stage.Between(0.03f, 0.12f), 6, SodaCrust.Jitter(stage.Rng, 0.06f));
        }
        for (int i = 0; i < 26; i++)
        {
            var spot = stage.OnGround(stage.Between(-12, 12), stage.Between(16.5f, 20));
            AddFeather(stage.Solid, spot, angle: stage.Between(0, MathF.Tau));
        }
    }

    /// <summary>
    /// A pale quill with a vane on either side, bent like a little boat: it touches the ground in the middle only.
    /// </summary>
    static void AddFeather(MeshBuilder mesh, Vector3 spot, float angle)
    {
        const float length = 0.24f;         // meters
        const int pieces = 5;
        float[] halfWidths = [0, 0.016f, 0.024f, 0.022f, 0.013f, 0];
        var pink = Hex(0xF4B4B4);
        var side = OnCircle(angle + MathF.PI / 2, 1);

        Vector3 Quill(int point)
        {
            float along = point / (float)pieces - 0.4f;
            return spot + OnCircle(angle, along * length, 0.02f + 0.28f * length * along * along)
                + side * (0.25f * length * along * along);
        }

        for (int i = 0; i < pieces; i++)
        {
            var from = Quill(i);
            var to = Quill(i + 1);
            foreach (int hand in new[] { -1, 1 })
            {
                // The vanes point upward a little, so that one of them always catches more light than the other.
                var edge = side * hand + new Vector3(0, 0.35f, 0);
                mesh.Quad(from, to, to + edge * halfWidths[i + 1], from + edge * halfWidths[i],
                    pink * (hand < 0 ? 0.85f : 1));
            }
        }
        mesh.Tube(Quill(0) - OnCircle(angle, 0.04f), Quill(pieces - 1), 0.004f, 0.002f, 3, Hex(0xFFF0E8), caps: false);
    }

    /// <summary>Who came to drink last night. The warthog is still about.</summary>
    static void LeaveTracksInTheMud(Stage stage)
    {
        OldTrail.Add(stage, new(2.6f, 23), new(0.4f, 15.5f), bend: 0.5f, PrintShape.Hoof, size: 0.14f, stride: 0.25f);
        OldTrail.Add(stage, new(-8, 19.4f), new(9, 18.8f), bend: 0.5f, PrintShape.Webbed, size: 0.17f, stride: 0.26f);
    }

    /// <summary>Thin blades let the low sun shine right through them, hence a little glow of their own.</summary>
    static void GrowGrass(Stage stage)
    {
        stage.Solid.Glow = 0.30f;
        for (int i = 0; i < 640; i++)
        {
            bool isBeach = i % 3 == 0;
            float x = isBeach ? stage.Between(-14, 14) : stage.Between(-34, 34);
            float z = isBeach ? stage.Between(16.5f, 21) : stage.Between(-22, 5);
            // More of it toward the corners, so the middle of the picture stays open.
            if (isBeach && stage.Rng.NextSingle() > 0.12f + SmoothStep(2, 10, MathF.Abs(x))) continue;
            if (stage.Ground(x, z) < 0.03f) continue;
            float height = isBeach ? 0.42f + 0.75f * SmoothStep(5, 12, MathF.Abs(x)) : 1.0f;
            Reeds.Add(stage, new(x, 0, z), count: isBeach ? 30 : 16, height,
                Mix(Grass, DryGrass, stage.Rng.NextSingle()), spread: 0.6f, width: isBeach ? 0.022f : 0.06f);
        }
        stage.Solid.Glow = 0;
    }

    static void LetTheGiraffesPass(Stage stage)
    {
        var from = new Vector3(66, 0, -57);
        var to = new Vector3(-72, 0, -55);
        Giraffe.Add(stage, from, to, ahead: 47, speed: 0.55f);
        Giraffe.Add(stage, from, to, ahead: 40, speed: 0.55f, size: 0.92f);
        Giraffe.Add(stage, from, to, ahead: 36.5f, speed: 0.55f, size: 0.55f);      // hurrying after its mother
    }

    /// <summary>A soda lake can hold a million flamingos. These are the others.</summary>
    static void CrowdTheFarSide(Stage stage)
    {
        for (int i = 0; i < 620; i++)
        {
            float along = stage.Between(-1, 1);
            float x = along * 62 + stage.Between(-3, 3);
            float z = -39 + 5 * MathF.Sin(along * 5) + stage.Between(-1.6f, 1.6f);
            if (OnLand(x, z) > 0.02f) continue;
            DistantFlamingo.Add(stage, new(x, -0.05f, z), facing: stage.Rng.Next(2) * 2 - 1);
        }
    }

    static void InviteBirds(Stage stage)
    {
        // The strips along the front stay free: that is where they parade.
        stage.ParadeGrounds =
        [
            (new(-10.5f, 0, 13.2f), new(-1.5f, 0, 13.2f)),
            (new(10.5f, 0, 13.2f), new(1.5f, 0, 13.2f)),
        ];
        GroundPerches.Add(stage, stage.SideA, minX: -15.5f, maxX: -3.5f, minZ: -7, maxZ: 8.6f, count: 46, gap: 1.35f,
            wading: WadingDepth);
        GroundPerches.Add(stage, stage.SideB, minX: 3.5f, maxX: 15.5f, minZ: -4.5f, maxZ: 8.6f, count: 46, gap: 1.35f,
            wading: WadingDepth);
        stage.Residents = [(Flamingos.LesserFlamingo, 1)];
        stage.BirdCount = 24;
        stage.BirdSize = 0.64f;             // well below the hips of a giraffe
        stage.Flight = new FlightPlan
        {
            MinHeight = 7.6f,
            MaxHeight = 9.6f,
            Depth = -7,
            Sway = 2.5f,
            MinLoops = 0,
            MaxLoops = 1,
            LoopWidth = 14,
            MinRest = 26,
            MaxRest = 36,
            CloseVisitors = 4,
        };
    }
}
