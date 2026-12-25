using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Bay;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>Coastal scene with perches on the pier and rocks and a cycling route along the promenade.</summary>
public sealed class PelicanCoast : Scene
{
    const float PromenadeZ = 14.5f;

    public override string Id => "pelican-coast";
    public override string Name => "Pelican bay";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new PelicanCyclist()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        PlaceCamera(stage);
        ShapeGround(stage);
        PavePromenade(stage);
        StringRopeRail(stage);
        RaiseHeadlands(stage);
        Pier.Add(stage);
        PlaceRocks(stage);
        DressBeach(stage);
        LeaveTracksOnTheBeach(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.Look = new Look
        {
            SunDirection = new(-0.45f, 0.62f, 0.50f),
            SunColor = Hex(0xFFF0D2),
            SunPower = 3.0f,
            Zenith = Hex(0x3F86CC),
            Horizon = Hex(0xD9EAF0),
            Glow = Hex(0xFFE2B4),
            GlowPower = 0.25f,
            AmbientSky = Hex(0xA6C6E4),
            AmbientGround = Hex(0xA39A80),
            AmbientPower = 0.72f,
            Fog = 0.0022f,
            Clouds = 0.4f,
        };
    }

    static void PlaceCamera(Stage stage) =>
        stage.View = new Viewpoint { Eye = new(0, 5.6f, 36), Target = new(0, 4.7f, 0) };

    static void ShapeGround(Stage stage)
    {
        stage.Water = new Water(Level: 0, Hex(0x1E6A78));
        stage.Ground = (x, z) =>
        {
            float shoreline = 5.2f + MathF.Sin(x * 0.13f) * 1.2f + Noise(x * 0.3f, 4) * 0.8f;
            float beach = (z - shoreline) * 0.13f;
            float height = z > shoreline
                ? MathF.Min(beach, 0.55f) + Noise(x * 0.5f, z * 0.5f) * 0.06f
                : MathF.Max(beach * 1.6f, -3);
            float dunes = z > 17 ? SmoothStep(17, 27, z) * (0.6f + Noise(x * 0.2f, z * 0.2f)) * 0.9f : 0;
            return height + dunes;
        };
        Terrain.Add(stage, (x, z, _) => GroundColor(stage, x, z));
        stage.Footprints = new Footprints(stage, Hex(0xD6BF90), lasts: 120, Sandiness);
    }

    /// <summary>How well a footprint shows: not on the slabs, and hardly among the grass of the dunes.</summary>
    static float Sandiness(float x, float z)
    {
        const float halfPromenade = 1.5f;       // meters
        return MathF.Abs(z - PromenadeZ) < halfPromenade ? 0 : SmoothStep(20, 17, z);
    }

    /// <summary>Wet sand by the water, dry sand higher up, grass on the dunes, and the bed of the promenade.</summary>
    static Vector3 GroundColor(Stage stage, float x, float z)
    {
        if (MathF.Abs(z - PromenadeZ) < 1.5f)
        {
            bool isJoint = MathF.Abs(MathF.IEEERemainder(x, 2.4f)) < 0.10f;
            return Hex(0xC9BFB0) * (isJoint ? 0.86f : 1);
        }
        var sand = Mix(Hex(0xA68E66), Hex(0xDCC799), SmoothStep(0.0f, 0.35f, stage.Ground(x, z)));
        if (z <= 17) return sand;
        return Mix(sand, Hex(0xA9AE6A), Noise(x * 0.8f, z * 0.8f) * SmoothStep(17, 20, z));
    }

    /// <summary>Slabs, laid slightly proud of the sand so their edges are crisp. The track for a cameo.</summary>
    static void PavePromenade(Stage stage)
    {
        for (float x = -60; x < 60; x += 1.2f)
        {
            stage.Solid.Box(new(x + 0.6f, 0.50f, PromenadeZ), new(1.16f, 0.30f, 2.7f),
                Hex(0xB9ADA0).Jitter(stage.Rng, 0.07f));
        }
        stage.Track = (new(-34, 0.65f, PromenadeZ), new(34, 0.65f, PromenadeZ));
    }

    /// <summary>White posts on the sea side, with a rope that sags between them.</summary>
    static void StringRopeRail(Stage stage)
    {
        const float postGap = 3.2f;
        const int ropePieces = 6;
        for (float x = -48; x < 48; x += postGap)
        {
            var post = new Vector3(x, 0.3f, PromenadeZ - 1.75f);
            var nextPost = new Vector3(x + postGap, 0.3f, PromenadeZ - 1.75f);
            stage.Solid.Tube(post, post + new Vector3(0, 0.95f, 0), 0.07f, 0.06f, 6, Hex(0xE9E4DA));

            Vector3 Rope(float t) =>
                Vector3.Lerp(post, nextPost, t) + new Vector3(0, 0.88f - 1.0f * t * (1 - t), 0);

            for (int i = 0; i < ropePieces; i++)
            {
                stage.Solid.Tube(Rope(i / (float)ropePieces), Rope((i + 1) / (float)ropePieces), 0.025f, 0.025f, 4,
                    Hex(0xC9B48A), caps: false);
            }
        }
    }

    static void RaiseHeadlands(Stage stage)
    {
        Ridge.Add(stage, z: -260, height: 17, vary: 12, scale: 0.07f, Hex(0x7E95A3), top: Hex(0x93A8AE));
        Mountain.Add(stage, new(95, -4, -150), radius: 70, height: 26, rock: Hex(0x7C8468), snow: Hex(0xA8A888),
            snowLine: 0.8f, rough: 0.4f);
        Mountain.Add(stage, new(-120, -4, -210), radius: 80, height: 22, rock: Hex(0x7E8B82), snow: Hex(0xA8A888),
            snowLine: 0.9f, rough: 0.4f);
    }

    // ---- Right, and in front ------------------------------------------------------------------------------

    /// <summary>Guano-topped rocks and a crooked pine.</summary>
    static void PlaceRocks(Stage stage)
    {
        (Vector3 Position, Vector3 Size)[] rocks =
        [
            (new(14f, 0f, -7f), new(4.6f, 3.6f, 3.4f)),
            (new(19.5f, 0f, -10f), new(5f, 5.4f, 4f)),
            (new(9f, -0.3f, -4f), new(2.4f, 1.6f, 2f)),
            (new(21f, -0.2f, -3f), new(3.2f, 2.2f, 2.6f)),
            (new(16f, -0.4f, -1.2f), new(1.9f, 1.3f, 1.6f)),
            (new(26f, 0f, -9f), new(5f, 4.4f, 5f)),
        ];
        foreach (var (position, size) in rocks)
            Rock.Add(stage, position, size, Hex(0x7F766A), stage.SideB, perchTries: 7, guano: true);
        AddCrookedPine(stage, new(23.5f, 3.2f, -10.5f), height: 6.5f);
    }

    static void AddCrookedPine(Stage stage, Vector3 foot, float height)
    {
        var mesh = stage.Solid;
        var bark = Hex(0x6B5140);
        var bend = foot + new Vector3(-0.8f, height * 0.45f, 0.2f);
        var top = bend + new Vector3(-0.2f, height * 0.45f, 0.1f);
        // One skin over the whole trunk. Two tubes that meet at an angle would leave a notch at the bend.
        Vector2[] thickness = [new(0.24f), new(0.18f), new(0.10f)];
        mesh.AddLoft([foot, bend, top], thickness, sides: 9, Vector3.UnitX, (_, _) => bark);

        // Flat cushions of needles, combed by the sea wind.
        (Vector3 Offset, float Radius)[] cushions =
        [
            (new(0, 0.2f, 0), 1.9f),
            (new(-1.5f, -0.6f, 0.4f), 1.35f),
            (new(1.3f, -0.4f, -0.3f), 1.5f),
            (new(0.3f, 0.7f, 0.3f), 1.1f),
        ];
        mesh.Sway = 0.25f;
        foreach (var (offset, radius) in cushions)
        {
            mesh.Blob(top + offset, new(radius, radius * 0.42f, radius), detail: 2, lumpiness: 0.18f,
                stage.Rng.Next(),
                direction => (Hex(0x4C6B3C) * (0.85f + 0.25f * direction.Y)).Jitter(stage.Rng, 0.1f));
        }
        mesh.Sway = 0;
    }

    static void DressBeach(Stage stage)
    {
        Parasol.Add(stage, stage.OnGround(-3.5f, 8.8f), Hex(0xD9553F));
        Parasol.Add(stage, stage.OnGround(4.6f, 8.2f), Hex(0x3F83B5));
        for (int i = 0; i < 90; i++)
        {
            var spot = new Vector3(stage.Between(-30, 30), 0, stage.Between(18.5f, 25));
            Reeds.Add(stage, spot, count: 14, height: 0.65f, Hex(0xA3A65C), spread: 0.7f);
        }
    }

    /// <summary>
    /// A pelican came out of the sea here, and it was not swimming. Where a tire track begins in the water, nobody
    /// needs to ask what it was doing on the way.
    /// </summary>
    static void LeaveTracksOnTheBeach(Stage stage)
    {
        const float tireWidth = 0.09f;          // meters
        OldTrail.Add(stage, new(-0.4f, 4.5f), new(1.6f, 12.8f), bend: 0.3f, PrintShape.Pelican, size: 0.38f,
            stride: 0.5f);
        Vector2[] route = [new(0.2f, 4.5f), new(0.7f, 6), new(1.1f, 7.5f), new(1.3f, 9), new(1.7f, 10.5f),
            new(2.3f, 11.8f), new(3.0f, 12.8f)];
        OldTrail.AddLine(stage, route, PrintShape.Tire, tireWidth);
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Pelicans.Pelican, 1)];
        stage.BirdCount = 13;
        stage.Flight = new FlightPlan
        {
            MinHeight = 7.5f,
            MaxHeight = 10.5f,
            Depth = -3,
            Sway = 3,
            MaxLoops = 1,
            LoopWidth = 13,
            CloseVisitors = 3,
        };
    }
}
