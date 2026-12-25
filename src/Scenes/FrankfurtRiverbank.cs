using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.BreadTime;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.Frankfurt;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// The blue hour on the south bank of the Main, in March: the offices are still busy, the lanterns have just come on,
/// and the pigeons of Frankfurt are going through what the day has left on the ground.
/// </summary>
public sealed class FrankfurtRiverbank : Scene
{
    const float QuayEdge = 0.6f;            // Z where the promenade ends
    const float WaterLevel = -2.2f;

    static readonly Vector3 Sandstone = Hex(0x8A6458);
    static readonly Vector3[] Paving = [Hex(0x77706A), Hex(0x6B6664), Hex(0x827970), Hex(0x625E60)];

    public override string Id => "frankfurt-riverbank";
    public override string Name => "The river Main at Frankfurt, blue hour";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new PigeonLady()];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        FillTheRiver(stage);
        PavePromenade(stage);
        Skyline.Add(stage);
        OldTown.Add(stage);
        Traffic.Add(stage, WaterLevel);
        Litter.Add(stage);
        BuildLeftSide(stage);
        BuildRightSide(stage);
        FillPlanters(stage);
        LightTheForeground(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 7.2f, 33), Target = new(0, 5.1f, 0) };
        stage.Look = new Look
        {
            // The sun has set down river. What is left of it comes from the left, from behind the towers.
            SunDirection = new(-0.80f, 0.20f, -0.56f),
            SunColor = Hex(0xFFA68A),
            SunPower = 0.55f,
            Zenith = Hex(0x14306E),
            Horizon = Hex(0x6F86B8),
            Glow = Hex(0xFF9458),
            GlowPower = 0.75f,
            AmbientSky = Hex(0x6E8CCB),
            AmbientGround = Hex(0x54506A),
            AmbientPower = 0.42f,
            Fog = 0.0017f,
            Clouds = 0.36f,
            Stars = 0.6f,
            Exposure = 0.85f,
        };
    }

    // ---- The river ----------------------------------------------------------------------------------------

    static void FillTheRiver(Stage stage)
    {
        // The same height over the river: nothing stands there, and it keeps birds from flying into the quay wall.
        stage.Ground = (_, _) => 0;
        stage.Water = new Water(WaterLevel, Hex(0x16263E), Chop: 0.35f, ReflectsWorld: true);
    }

    // ---- The promenade ------------------------------------------------------------------------------------

    static void PavePromenade(Stage stage)
    {
        var mesh = stage.Solid;
        mesh.Quad(new(-60, -0.03f, QuayEdge), new(60, -0.03f, QuayEdge), new(60, -0.03f, 34), new(-60, -0.03f, 34),
            Hex(0x3E3B3E));
        LayStones(stage);
        // The edge of the quay: long blocks of sandstone, worn round by ropes.
        for (float x = -34; x < 34; x += 1.9f)
        {
            mesh.Box(new(x, -0.12f, QuayEdge + 0.35f), new(1.86f, 0.40f, 0.72f), Sandstone.Jitter(stage.Rng, 0.10f));
            mesh.Box(new(x, -2.2f, QuayEdge + 0.3f), new(1.9f, 3.8f, 0.6f), Sandstone.Jitter(stage.Rng, 0.10f) * 0.7f);
        }
    }

    /// <summary>
    /// Rows of cut stone, each row shifted by half a stone. Every stone is one flat rectangle; the dark ground that
    /// shows in between makes the joints.
    /// </summary>
    static void LayStones(Stage stage)
    {
        const float length = 0.62f;
        const float width = 0.40f;
        const float joint = 0.022f;
        int row = 0;
        for (float z = QuayEdge + 0.95f; z < 18; z += width)
        {
            row++;
            float reach = 31 - z * 0.7f;            // the view gets narrower toward us
            float firstStone = -MathF.Ceiling(reach / length) * length + row % 2 * length / 2;
            for (float x = firstStone; x < reach; x += length)
            {
                var color = Paving[stage.Rng.Next(Paving.Length)].Jitter(stage.Rng, 0.09f);
                float left = x + joint;
                float right = x + length - joint;
                float far = z - width / 2 + joint;
                float near = z + width / 2 - joint;
                stage.Solid.Quad(new(left, 0, far), new(right, 0, far), new(right, 0, near), new(left, 0, near),
                    color);
            }
        }

    }

    static void BuildLeftSide(Stage stage)
    {
        IronFootbridge.Add(stage, start: new(-15.5f, 0, 1.0f), end: new(-23.7f, 0, -80), stage.SideA);
        Railing.Add(stage, new(-6.0f, 0.08f, QuayEdge + 0.4f), new(0, 0.08f, QuayEdge + 0.4f), stage.SideA);
        StreetLamp.Add(stage, new(-4.6f, 0, 3.4f), height: 3.7f, stage.SideA);
        ParkBench.Add(stage, new(-9.6f, 0, 5.2f), yaw: 14, Hex(0x8A5232), stage.SideA);
        GroundPerches.Add(stage, stage.SideA, minX: -11.5f, maxX: -1.5f, minZ: 5, maxZ: 10.2f, count: 30, gap: 0.8f);
        GroundPerches.Add(stage, stage.SideA, minX: -6, maxX: -3.6f, minZ: 13.5f, maxZ: 14.4f, count: 4, gap: 0.8f);
    }

    static void BuildRightSide(Stage stage)
    {
        Kiosk.Add(stage, new(11.6f, 0, 3.6f), yaw: -16, stage.SideB);
        StoneKing.Add(stage, new(6.2f, 0, 2.6f), yaw: -10, stage.SideB);
        PlaneTree.Add(stage, new(16.6f, 0, 6.6f), height: 6.6f, arms: 6, stage.SideB);
        Railing.Add(stage, new(0, 0.08f, QuayEdge + 0.4f), new(19, 0.08f, QuayEdge + 0.4f), stage.SideB);
        Railing.Add(stage, new(19, 0.08f, QuayEdge + 0.4f), new(30, 0.08f, QuayEdge + 0.4f), perches: null);
        StreetLamp.Add(stage, new(2.6f, 0, 3.4f), height: 3.7f, stage.SideB);
        GroundPerches.Add(stage, stage.SideB, minX: 1.5f, maxX: 12, minZ: 5.4f, maxZ: 10.2f, count: 32, gap: 0.8f);
        GroundPerches.Add(stage, stage.SideB, minX: 3.6f, maxX: 6, minZ: 13.5f, maxZ: 14.4f, count: 4, gap: 0.8f);
    }

    /// <summary>
    /// Two more lanterns stand behind the viewer. Nobody will ever see them, but a photographer would have asked for
    /// them too: without their light everything on our side of the lamps in the picture is a dark shape.
    /// </summary>
    static void LightTheForeground(Stage stage)
    {
        foreach (float x in new[] { -8, 8 })
            stage.Lamps.Add(new Lamp(new(x, 5.5f, 20), Hex(0xFFC890), Power: 80, Reach: 26));
        VisitorLight.Add(stage, Hex(0xFFE2C4));
    }

    /// <summary>The city gardeners' idea of spring: two stone troughs of tulips, close enough to smell.</summary>
    static void FillPlanters(Stage stage)
    {
        foreach (float x in new[] { -8.6f, 8.6f })
        {
            var mesh = stage.Solid;
            mesh.Box(new(x, 0.25f, 15.2f), new(3.6f, 0.60f, 1.2f), Sandstone);
            mesh.Box(new(x, 0.56f, 15.2f), new(3.8f, 0.12f, 1.4f), Sandstone * 1.15f);
            mesh.Box(new(x, 0.62f, 15.2f), new(3.4f, 0.04f, 1.0f), Hex(0x3A2C24));
            for (int i = 0; i < 62; i++)
                AddTulip(stage, new(x + stage.Between(-1.6f, 1.6f), 0.64f, 15.2f + stage.Between(-0.45f, 0.45f)));
        }
    }

    /// <summary>Tulips close at dusk: an egg on a stalk, with two long leaves.</summary>
    static void AddTulip(Stage stage, Vector3 root)
    {
        Vector3[] colors = [Hex(0xD8342E), Hex(0xE8A32C), Hex(0xE8E0D0), Hex(0xB03468)];
        var mesh = stage.Solid;
        var leaf = Hex(0x4C7A4C).Jitter(stage.Rng, 0.15f);
        float height = stage.Between(0.34f, 0.52f);
        var head = root + new Vector3(stage.Between(-0.07f, 0.07f), height, stage.Between(-0.05f, 0.05f));
        mesh.Tube(root, head, 0.012f, 0.010f, 3, leaf, caps: false);
        foreach (int side in new[] { -1, 1 })
        {
            float bend = side * stage.Between(0.10f, 0.18f);
            var tip = root + new Vector3(bend, height * 0.72f, stage.Between(-0.08f, 0.08f));
            var halfWidth = new Vector3(0.03f, 0, 0);
            mesh.Tri(root - halfWidth, root + halfWidth, tip, leaf * 0.7f, leaf * 0.7f, leaf);
        }
        // Tulips are planted by color, in drifts.
        int drift = (int)(Noise(root.X * 1.1f + 7, root.Z * 1.3f) * 7.99f) % colors.Length;
        mesh.Ball(head + new Vector3(0, 0.05f, 0), new(0.048f, 0.075f, 0.048f), detail: 1,
            colors[drift].Jitter(stage.Rng, 0.15f));
    }

    static void InviteBirds(Stage stage)
    {
        stage.Track = (new(-16.5f, 0, 12), new(16.5f, 0, 12));
        stage.Residents =
        [
            (Pigeons.FeralPigeon, 6),
            (Pigeons.CheckeredPigeon, 6),
            (Pigeons.DarkPigeon, 3),
            (Pigeons.RustyPigeon, 2),
            (Pigeons.WhitePigeon, 2),
        ];
        stage.BirdCount = 42;
        stage.BirdSize = 0.49f;             // a pigeon of 54 cm: still generous, but she can stand next to it
        stage.Flight = new FlightPlan
        {
            MinHeight = 8.5f,
            MaxHeight = 11.5f,
            Depth = -2,
            Sway = 3,
            MaxLoops = 1,                   // pigeons like to go once around the square before they come down
            LoopWidth = 10,
            CloseVisitors = 4,
        };
    }
}
