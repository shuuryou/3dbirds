using System.Numerics;
using Birds3D.Engine;
using Birds3D.Scenery;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.NorthWoods;

/// <summary>
/// The other side of the lake: a wall of spruces, maples and birches, and behind it wooded hills, each bluer than the
/// one before. The first row are proper trees. Further up a spruce is two paper cones and a maple is a ball on a stick,
/// and at that distance nobody can tell.
/// </summary>
static class FarShore
{
    static readonly Vector3[] Maple = [Hex(0xC93C14), Hex(0xAE2412), Hex(0xD9601C), Hex(0x94201A)];
    static readonly Vector3[] Birch = [Hex(0xE2A828), Hex(0xD8921E), Hex(0xCFA436)];
    static readonly Vector3[] Oak = [Hex(0xAE5A20), Hex(0x8E4C22), Hex(0x86702C)];
    static readonly Vector3 Spruce = Hex(0x254034);
    static readonly Vector3 WhiteBark = Hex(0xD8D4CA);
    static readonly Vector3 DarkBark = Hex(0x4E403A);

    /// <param name="shoreline">Z of the water's edge at a place X.</param>
    public static void Plant(Stage stage, Func<float, float> shoreline)
    {
        PlantFirstRow(stage, shoreline);
        PlantHillside(stage, shoreline);
        // Nobody flies that far back, and every obstacle costs time for every bird.
        stage.Obstacles.RemoveAll(obstacle => obstacle.Center.Z < -35);
    }

    static void PlantFirstRow(Stage stage, Func<float, float> shoreline)
    {
        for (float x = -66; x < 68; x += stage.Between(2.0f, 3.4f))
        {
            var spot = stage.OnGround(x, shoreline(x) - stage.Between(2.5f, 9));
            // They stand in groups, as if they had something against each other.
            float company = Noise(x * 0.15f + 40, 3) + stage.Between(-0.16f, 0.16f);
            if (company < 0.50f)
            {
                Conifer.Add(stage, spot, stage.Between(8, 14.5f), snow: 0, green: Spruce);
                continue;
            }
            bool isBirch = company > 0.66f;
            LeafTree.Add(stage, spot, stage.Between(5.5f, 10), isBirch ? Birch : Maple, perches: null,
                spread: isBirch ? 0.20f : 0.30f, heaps: 6, bark: isBirch ? WhiteBark : null, detail: 1);
        }
        for (float x = -60; x < 62; x += stage.Between(1.2f, 3))
        {
            // Red bushes and gray stones along the water.
            var spot = stage.OnGround(x, shoreline(x) - stage.Between(0.2f, 1.6f));
            bool isStone = stage.Rng.NextSingle() < 0.45f;
            var color = isStone ? Hex(0x8B8783) : stage.Rng.NextSingle() < 0.6f ? Hex(0xA8382A) : Hex(0xC78A34);
            float size = stage.Between(0.6f, isStone ? 1.1f : 2.0f);
            stage.Solid.Blob(spot, new Vector3(1.4f, 0.75f, 1) * size, detail: 1, lumpiness: 0.2f, stage.Rng.Next(),
                direction => (color * (0.85f + 0.2f * direction.Y)).Jitter(stage.Rng, 0.1f));
        }
    }

    static void PlantHillside(Stage stage, Func<float, float> shoreline)
    {
        const int trees = 1000;
        for (int i = 0; i < trees; i++)
        {
            // From near to far, so that the front ones save us the work of painting the ones behind.
            float back = i / (float)trees;
            float z = -66 - 84 * back + stage.Between(-3, 3);
            float x = stage.Between(-1, 1) * (62 - z * 0.42f);
            if (z > shoreline(x) - 9) continue;
            PlantHillsideTree(stage, stage.OnGround(x, z), isFarBack: back > 0.5f);
        }
    }

    static void PlantHillsideTree(Stage stage, Vector3 spot, bool isFarBack)
    {
        float company = Noise(spot.X * 0.06f + 7, spot.Z * 0.06f) + stage.Between(-0.24f, 0.24f);
        if (company < 0.50f)
        {
            AddPaperSpruce(stage, spot, stage.Between(5.5f, 9.5f));
            return;
        }
        var colors = company < 0.62f ? Oak : company < 0.74f ? Birch : Maple;
        var tone = colors[stage.Rng.Next(colors.Length)].Jitter(stage.Rng, 0.12f);
        float size = stage.Between(1.2f, 1.9f);
        AddTrunk(stage, spot, size, colors == Birch ? WhiteBark : DarkBark);
        if (isFarBack)
        {
            // So far back one tall egg does the work of two balls.
            AddCrown(stage, spot + new Vector3(0, 2.0f * size, 0), new Vector3(1.15f, 1.3f, 1.15f) * size, tone);
            return;
        }
        for (int ball = 0; ball < 2; ball++)
        {
            float aside = (ball - 0.5f) * stage.Between(0.4f, 1.0f);
            var middle = spot + new Vector3(aside, 1.7f + ball, 0) * size;
            AddCrown(stage, middle, new Vector3(1, 0.92f, 1) * size, tone);
        }
    }

    /// <summary>
    /// A strip of paper that faces us is enough for a trunk that far away. Without it, the crown would hang in the
    /// air.
    /// </summary>
    static void AddTrunk(Stage stage, Vector3 foot, float size, Vector3 bark)
    {
        var halfWidth = new Vector3(0.14f * size, 0, 0);
        var root = foot - new Vector3(0, 0.4f, 0);
        var top = foot + new Vector3(0, 1.3f * size, 0);
        stage.Solid.Quad(root - halfWidth, root + halfWidth, top + halfWidth, top - halfWidth, bark);
    }

    static void AddCrown(Stage stage, Vector3 middle, Vector3 radii, Vector3 tone) =>
        stage.Solid.Blob(middle, radii, detail: 1, lumpiness: 0.20f, stage.Rng.Next(),
            direction => (tone * (0.74f + 0.30f * direction.Y)).Jitter(stage.Rng, 0.10f));

    static void AddPaperSpruce(Stage stage, Vector3 foot, float height)
    {
        var green = Spruce.Jitter(stage.Rng, 0.2f);
        Vector3 Up(float share) => foot + new Vector3(0, share * height, 0);
        stage.Solid.Tube(Up(-0.03f), Up(0.72f), height * 0.19f, 0, 6, green * 0.8f, caps: false, green);
        stage.Solid.Tube(Up(0.42f), Up(1), height * 0.125f, 0, 6, green * 0.9f, caps: false, green * 1.15f);
    }

    /// <summary>The next valley, and the next, until the color is gone.</summary>
    public static void RaiseBlueHills(Stage stage)
    {
        Ridge.Add(stage, z: -205, height: 27, vary: 8, scale: 0.07f, Hex(0x24504E), top: Hex(0x2C5A5E));
        Ridge.Add(stage, z: -290, height: 50, vary: 13, scale: 0.05f, Hex(0x2C5E9A));
        Ridge.Add(stage, z: -400, height: 74, vary: 17, scale: 0.04f, Hex(0x3E7CC0));
    }
}
