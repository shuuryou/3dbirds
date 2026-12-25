using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Brick walls, brick by brick. The wall itself is a smooth box in the color of mortar; the bricks are rectangles that
/// float a finger's width in front of it. They are larger than real ones, because real ones would be smaller than a
/// pixel, and then a wall does not look like bricks but like noise.
/// </summary>
public static class Brickwork
{
    const float Length = 0.46f;             // meters, with the joint
    const float Course = 0.17f;             // height of one row
    const float Joint = 0.025f;
    const float InFront = 0.012f;

    public static readonly Vector3 Red = Hex(0x8A4A36);
    public static readonly Vector3 Mortar = Hex(0x4A4442);

    /// <summary>A rectangular block of masonry that stands on <paramref name="foot"/>, seen from the front.</summary>
    /// <param name="size">Width, height and depth.</param>
    /// <param name="sides">Also lay bricks on the left and the right, for a block that is seen at an angle.</param>
    /// <param name="mortar">Sooty and dark unless told otherwise.</param>
    public static void AddBlock(Stage stage, Vector3 foot, Vector3 size, Vector3 brick, bool sides = true,
        Vector3? mortar = null)
    {
        stage.Solid.Box(foot + new Vector3(0, size.Y / 2, 0), size, mortar ?? Mortar);
        var right = Vector3.UnitX;
        var towardUs = Vector3.UnitZ;
        AddFace(stage, foot + new Vector3(-size.X / 2, 0, size.Z / 2), right, towardUs, size.X, size.Y, brick);
        if (!sides) return;
        AddFace(stage, foot + new Vector3(-size.X / 2, 0, -size.Z / 2), towardUs, -right, size.Z, size.Y, brick);
        AddFace(stage, foot + new Vector3(size.X / 2, 0, -size.Z / 2), towardUs, right, size.Z, size.Y, brick);
    }

    /// <summary>Every other row is shifted by half a brick, or the wall would fall apart along the joints.</summary>
    static void AddFace(Stage stage, Vector3 corner, Vector3 along, Vector3 outward, float width, float height,
        Vector3 brick)
    {
        int rows = Math.Max((int)MathF.Round(height / Course), 1);
        float rowHeight = height / rows;
        var start = corner + outward * InFront;
        for (int row = 0; row < rows; row++)
        {
            var bottom = new Vector3(0, row * rowHeight + Joint / 2, 0);
            var top = new Vector3(0, (row + 1) * rowHeight - Joint / 2, 0);
            float shift = row % 2 * Length / 2;
            for (float x = -shift; x < width - Joint; x += Length)
            {
                var left = start + along * (MathF.Max(x, 0) + Joint / 2);
                var right = start + along * (MathF.Min(x + Length, width) - Joint / 2);
                // Rain runs down from the top, so the upper rows are the dirtiest.
                float soot = 0.72f + 0.28f * MathF.Min((rows - row) * rowHeight, 1);
                stage.Solid.Quad(left + bottom, right + bottom, right + top, left + top,
                    brick.Jitter(stage.Rng, 0.20f) * soot);
            }
        }
    }
}
