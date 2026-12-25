using System.Numerics;
using Birds3D.Cameos;
using Birds3D.Cameos.Plane;
using Birds3D.Cameos.Tea;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenery;
using Birds3D.Scenes.London;
using Birds3D.Species.Families;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes;

/// <summary>
/// Four o'clock on a Sunday in May, somewhere in South London. The chestnut is in flower, the washing is nearly dry,
/// the train is on time, and the sky is full of parrots. Nobody has said anything about the parrots. It would be rude.
/// </summary>
public sealed class LondonGardens : Scene
{
    static readonly Vector3 Grass = Hex(0x6E983F);
    static readonly Vector3 LightStripe = Hex(0x7FA548);
    static readonly Vector3 DarkStripe = Hex(0x588A38);

    public override string Id => "london-gardens";
    public override string Name => "Back gardens in London, teatime";
    public override IReadOnlyList<Func<Cameo>> Cameos => [() => new TeaAtFour(TeaLawn.Walk)];

    protected override void Build(Stage stage)
    {
        SetLight(stage);
        stage.Airway = new Airway();
        ShapeGround(stage);
        Skyline.Add(stage);
        PlantTree(stage);
        new Terrace(stage).Build(stage.SideB);
        TeaLawn.Add(stage);
        GrowBorder(stage);
        InviteBirds(stage);
    }

    static void SetLight(Stage stage)
    {
        stage.View = new Viewpoint { Eye = new(0, 6.3f, 33), Target = new(0, 5.6f, 0), Drift = 1.2f };
        stage.Look = new Look
        {
            SunDirection = new(-0.62f, 0.60f, 0.62f),       // afternoon, over our left shoulder
            SunColor = Hex(0xFFEBC4),
            SunPower = 2.7f,
            Zenith = Hex(0x4E8FCF),
            Horizon = Hex(0xE9EBDD),
            Glow = Hex(0xFFE6BC),
            GlowPower = 0.30f,
            AmbientSky = Hex(0xA9C6E4),
            AmbientGround = Hex(0x93916C),
            AmbientPower = 0.78f,
            Fog = 0.0036f,                                  // soft air: half pollen, half Sunday roast
            Clouds = 0.36f,
            CloudShadows = 0.30f,
        };
    }

    // ---- The land -----------------------------------------------------------------------------------------

    static void ShapeGround(Stage stage)
    {
        stage.Ground = (x, z) =>
        {
            float bumps = (Noise(x * 0.15f + 2, z * 0.15f) - 0.5f) * 0.12f;
            return bumps + Terrace.HeightAt(x, z);
        };
        stage.WithoutShadows(() => Terrain.Add(stage, (x, z, _) => GroundColor(x, z)));
        MowLawn(stage);
    }

    static Vector3 GroundColor(float x, float z)
    {
        if (Terrace.ColorAt(x, z) is { } garden) return garden;
        var rough = Mix(DarkStripe, Hex(0x92A85A), Noise(x * 0.25f, z * 0.25f));
        return Mix(rough, Grass, SmoothStep(-13, -10, z)) * (0.93f + 0.14f * Noise(x * 1.7f, z * 1.7f));
    }

    /// <summary>
    /// A lawn that is mown up and down has stripes, and they are not two kinds of grass. The roller of the mower bends
    /// the blades away from us in one lane and toward us in the next, and bent away they show more of their shiny
    /// side.
    /// <para>
    /// The ground itself cannot have them: its colors are blended from one corner of the grid to the next, and that
    /// washes out every sharp edge. So each lane is a ribbon of its own, a finger's width above the ground.
    /// </para>
    /// </summary>
    static void MowLawn(Stage stage)
    {
        const float laneWidth = 1.7f;
        const float step = 0.9f;
        const float aboveGround = 0.015f;
        var ahead = Vector2.Normalize(new(-0.42f, -0.91f));
        var across = new Vector2(-ahead.Y, ahead.X);
        for (int lane = -16; lane <= 16; lane++)
        {
            var stripe = lane % 2 == 0 ? LightStripe : DarkStripe;
            void AddCorner(float sideways, float forward)
            {
                var place = across * sideways + ahead * forward;
                float grain = 0.95f + 0.10f * Noise(place.X * 1.7f, place.Y * 1.7f);
                var color = Mix(Grass, stripe, Terrace.OnLawn(place.X, place.Y)) * grain;
                stage.Backdrop.Raw(stage.OnGround(place.X, place.Y) + new Vector3(0, aboveGround, 0), Vector3.UnitY,
                    color, default);
            }

            float left = lane * laneWidth;
            float right = left + laneWidth;
            for (float forward = -17; forward < 16; forward += step)
            {
                var middle = across * (left + laneWidth / 2) + ahead * (forward + step / 2);
                if (Terrace.OnLawn(middle.X, middle.Y) <= 0) continue;
                AddCorner(left, forward);
                AddCorner(right, forward);
                AddCorner(right, forward + step);
                AddCorner(left, forward);
                AddCorner(right, forward + step);
                AddCorner(left, forward + step);
            }
        }
    }

    // ---- Left: the tree -----------------------------------------------------------------------------------

    static void PlantTree(Stage stage)
    {
        HorseChestnut.Add(stage, stage.OnGround(-15.2f, -1.5f), height: 13.5f, spread: 0.42f, tufts: 10500,
            candles: 420, stage.SideA);
        BirdFeeder.Add(stage, stage.OnGround(-6.4f, 4.6f), height: 3.1f, yaw: 20, stage.SideA);
    }

    // ---- In front, and the birds --------------------------------------------------------------------------

    /// <summary>
    /// The border along our side of the lawn: tall in the corners, and low where we want to look over it.
    /// </summary>
    static void GrowBorder(Stage stage)
    {
        Vector3[] spires = [Hex(0x6E7BD6), Hex(0xC565A2), Hex(0xE9DDF0), Hex(0x8E62C0), Hex(0xE27F9C)];
        for (int i = 0; i < 64; i++)
        {
            float side = i % 2 * 2 - 1;
            float x = side * stage.Between(7.2f, 12.5f);
            float z = 16.2f + 1.6f * stage.Rng.NextSingle() - 0.18f * (MathF.Abs(x) - 7);
            float height = stage.Between(0.7f, 1.0f) * (0.6f + 0.17f * (MathF.Abs(x) - 6));
            FlowerSpire.Add(stage, stage.OnGround(x, z), height, bells: 30, spires[stage.Rng.Next(spires.Length)]);
        }
        (float X, float Z, uint Petals)[] bushes =
            [(-10.6f, 15.6f, 0xF1E6D2), (-7.6f, 16.6f, 0xE88AA2), (9.0f, 16.4f, 0xF3C184), (11.2f, 15.3f, 0xD23A50)];
        foreach (var (x, z, petals) in bushes)
            RoseBush.Add(stage, stage.OnGround(x, z), new(0.85f, 0.62f), leaves: 260, roses: 16, Hex(petals));
        for (int i = 0; i < 46; i++)            // daisies, which the mower missed on purpose
        {
            var spot = new Vector3(stage.Between(-9, 9), 0, stage.Between(15.6f, 18.4f));
            Flowers.Add(stage, spot, count: 7, height: 0.22f, size: 0.052f, petals: Hex(0xF6F3EA), heart: Hex(0xE5B832),
                spread: 0.6f, cup: 0.1f);
            Reeds.Add(stage, spot, count: 12, height: 0.26f, Hex(0x74A040), spread: 0.6f, width: 0.03f);
        }
    }

    static void InviteBirds(Stage stage)
    {
        stage.Residents = [(Parrots.RingNeckedParakeet, 3), (Parrots.RingNeckedParakeetHen, 2)];
        stage.BirdCount = 30;
        stage.BirdSize = 0.45f;             // smaller than the windows they pass
        stage.Loners.Add(new IndignantPigeon(stage, TeaLawn.TableTop(stage), new Random(stage.Rng.Next())));
        stage.Flight = new FlightPlan
        {
            MinHeight = 8.5f,
            MaxHeight = 11,
            Depth = 3,
            Sway = 3,
            MinLoops = 0,
            MaxLoops = 1,
            LoopWidth = 11,
            CloseVisitors = 4,
        };
    }
}
