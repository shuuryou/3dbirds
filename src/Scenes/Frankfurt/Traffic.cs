using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.Frankfurt;

/// <summary>
/// A boat, a tram and an airplane: something is always on its way somewhere. Each is a <see cref="Prop"/> whose place
/// follows from the time alone, so nothing has to be remembered from frame to frame.
/// </summary>
static class Traffic
{
    public static void Add(Stage stage, float waterLevel)
    {
        SendOutTheBoat(stage, waterLevel);
        RunTheTram(stage);
        LandAPlane(stage);
    }

    /// <summary>An excursion boat with its evening lights on. There and back again takes it four minutes.</summary>
    static void SendOutTheBoat(Stage stage, float waterLevel)
    {
        var boat = new MeshBuilder();
        boat.AddLoft([new(-9, 0.2f, 0), new(-7.5f, 0.1f, 0), new(4, 0.1f, 0), new(8, 0.5f, 0), new(9.6f, 0.9f, 0)],
            [new(1.2f, 0.7f), new(1.9f, 0.9f), new(1.9f, 0.9f), new(1.2f, 0.8f), new(0.1f, 0.2f)], sides: 10,
            sideways: Vector3.UnitZ, (_, up) => up > 0.1f ? Hex(0xD9DCE0) : Hex(0x26406A));
        boat.Box(new(-1.5f, 1.7f, 0), new(12, 1.5f, 2.9f), Hex(0xD9DCE0));
        boat.Box(new(-1.5f, 2.55f, 0), new(12.8f, 0.16f, 3.3f), Hex(0x8C96A4));
        boat.Box(new(3.0f, 3.2f, 0), new(1.8f, 1.2f, 1.9f), Hex(0xE4E6E8));
        boat.Glow = 1.5f;
        foreach (float z in new[] { -1.5f, 1.5f })
        {
            for (int i = 0; i < 9; i++)
                boat.Box(new(-6.6f + i * 1.28f, 1.8f, z), new(0.95f, 0.75f, 0.06f), Hex(0xFFD594));
        }
        boat.Glow = 0;
        HangLightsOverDeck(boat);

        stage.Props.Add(new Prop(boat, time =>
        {
            // A sine turns around gently at both ends, out of sight.
            float phase = time * MathF.Tau / 240 - 0.5f;
            float x = 75 * MathF.Sin(phase);
            float turn = MathF.Cos(phase) > 0 ? 0 : MathF.PI;
            float rocking = 0.012f * MathF.Sin(time * 0.8f);
            return Matrix4x4.CreateRotationX(rocking)
                * Matrix4x4.CreateRotationY(turn)
                * Matrix4x4.CreateTranslation(x, waterLevel + 0.25f, -52);
        }));
    }

    /// <summary>A string of bulbs from pole to pole, along the edge of the roof.</summary>
    static void HangLightsOverDeck(MeshBuilder boat)
    {
        const int bows = 3;
        const int bulbsPerBow = 5;
        const int bulbs = bows * bulbsPerBow;
        const float roof = 2.6f;            // meters above the water line
        const float poleHeight = 1.1f;
        const float sag = 0.45f;
        var metal = Hex(0x8C96A4);
        Vector3 OnWire(int bulb)
        {
            float inBow = bulb % bulbsPerBow / (float)bulbsPerBow;
            float x = float.Lerp(-7.7f, 4.7f, bulb / (float)bulbs);
            return new(x, roof + poleHeight - sag * 4 * inBow * (1 - inBow), 1.55f);
        }

        for (int i = 0; i <= bulbs; i++)
        {
            var hook = OnWire(i);
            if (i > 0) boat.Tube(OnWire(i - 1), hook, 0.025f, 0.025f, 3, metal * 0.5f, caps: false);
            if (i % bulbsPerBow == 0) boat.Tube(hook with { Y = roof }, hook, 0.05f, 0.04f, 4, metal);
            boat.Glow = 1.5f;
            boat.Ball(hook, new Vector3(0.08f), detail: 1, Hex(0xFFE2A0));
            boat.Glow = 0;
        }
    }

    /// <summary>Along the far quay, every fifty seconds, nearly empty.</summary>
    static void RunTheTram(Stage stage)
    {
        const float carLength = 8.2f;
        const float journey = 300;          // meters, most of them out of sight
        const float speed = 9;              // meters per second
        var tram = new MeshBuilder();
        for (int car = 0; car < 3; car++)
        {
            float x = car * (carLength + 0.4f);
            tram.Box(new(x, 0.75f, 0), new(carLength, 1.0f, 2.2f), Hex(0x2F8C8C));
            tram.Box(new(x, 2.75f, 0), new(carLength, 0.35f, 2.2f), Hex(0xD8DEDC));
            tram.Glow = 1.7f;
            tram.Box(new(x, 1.9f, 0), new(carLength - 0.3f, 1.35f, 2.1f), Hex(0xFFF0C8));
            tram.Glow = 0;
            for (int post = 0; post <= 5; post++)
            {
                float along = (post / 5f - 0.5f) * (carLength - 0.2f);
                tram.Box(new(x + along, 1.9f, 0), new(0.2f, 1.35f, 2.24f), Hex(0x2A4A4E));
            }
        }
        stage.Props.Add(new Prop(tram, time =>
        {
            float x = journey / 2 - (time * speed + 110) % journey;
            return Matrix4x4.CreateTranslation(x, 0.9f, -84.4f);
        }));
    }

    /// <summary>One small light on its way down to the airport. Somebody up there has a window seat.</summary>
    static void LandAPlane(Stage stage)
    {
        var plane = new MeshBuilder { Glow = 5 };
        plane.Ball(Vector3.Zero, new Vector3(0.55f), detail: 1, Hex(0xFFF6E0));
        plane.Ball(new(3.2f, 0.4f, 0), new Vector3(0.35f), detail: 1, Hex(0xFF5038));
        stage.Props.Add(new Prop(plane, time =>
        {
            float progress = (time / 95 + 0.35f) % 1;
            return Matrix4x4.CreateTranslation(280 - 560 * progress, 118 - 40 * progress, -420);
        }));
    }
}
