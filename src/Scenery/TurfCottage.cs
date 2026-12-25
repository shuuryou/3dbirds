using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The oldest kind of house in the Faroe Islands: tarred black boards, small white windows, and a meadow on the roof.
/// The grass keeps the warmth in and the roof on.
/// </summary>
public static class TurfCottage
{
    static readonly HouseStyle Style = new()
    {
        Width = 7.2f,
        Depth = 4.6f,
        Wall = 2.1f,
        Roof = 1.9f,
        Eaves = 0.35f,
        WallColor = Hex(0x25211F),
        RoofColor = Hex(0x5E7A34),
        TrimColor = Hex(0xEFEBE0),
        DoorColor = Hex(0xA8322A),
        ChimneyColor = Hex(0x6F6A66),
        WindowColor = Hex(0x6A7F8C),
        WindowGlow = 0.06f,
        Windows = 3,
        Planks = true,
    };

    /// <param name="yaw">Degrees: 0 faces the viewer, more turns it to the right.</param>
    public static void Add(Stage stage, Vector3 at, float yaw, Vector3 grass)
    {
        House.Add(stage, at, yaw, Style, perches: null);
        StackStoneFoot(stage, at, yaw);
        PlantRoof(stage, at, yaw, grass);
    }

    /// <summary>A foot of rough stones, painted white, as they do there. It makes way for the door.</summary>
    static void StackStoneFoot(Stage stage, Vector3 at, float yaw)
    {
        // Where House puts the door, and how wide that is with its frame.
        const float door = -0.35f * 7.2f / 2;
        const float halfDoor = 1.15f / 2;
        stage.Solid.At(at, yaw, scale: 1, () =>
        {
            for (float x = -Style.Width / 2; x < Style.Width / 2 - 0.5f; x += 0.55f)
            {
                float height = stage.Between(0.95f, 1.1f);
                var color = Hex(0xC9C5BA).Jitter(stage.Rng, 0.12f);
                float left = x + 0.01f;
                float right = left + 0.52f;
                // A stone that would stand in the doorway is cut off at the frame.
                if (left < door) right = MathF.Min(right, door - halfDoor);
                else left = MathF.Max(left, door + halfDoor);
                if (right - left < 0.05f) continue;
                stage.Solid.Box(new((left + right) / 2, -0.18f, Style.Depth / 2 + 0.06f),
                    new(right - left, height, 0.22f), color);
            }
        });
    }

    static void PlantRoof(Stage stage, Vector3 at, float yaw, Vector3 grass)
    {
        const float thickness = 0.14f;          // of the roof of a House
        var place = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateTranslation(at);
        float ridge = Style.Wall + Style.Roof + thickness;
        float halfDepth = Style.Depth / 2 + Style.Eaves;
        float slope = Style.Roof / (Style.Depth / 2);
        for (int i = 0; i < 420; i++)
        {
            float x = stage.Between(-0.53f, 0.53f) * Style.Width;
            // Mostly on the front half, which is the one we see.
            float z = stage.Between(-0.25f, 1) * halfDepth;
            var foot = new Vector3(x, ridge - MathF.Abs(z) * slope, z);
            Turf.AddTuft(stage, Vector3.Transform(foot, place), blades: 5, stage.Between(0.22f, 0.42f),
                Mix(grass, Hex(0xA9A050), 0.5f * stage.Rng.NextSingle()));
        }
    }
}
