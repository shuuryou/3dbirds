using System.Numerics;

namespace Birds3D.Species;

/// <summary>One flight feather or tail feather: a long, thin blade with a raised shaft and a rounded tip.</summary>
static class Feather
{
    const int CellsOnTop = 2;               // left and right of the shaft
    const int CellsBelow = 1;

    /// <param name="vane">
    /// Where the feather lies: (across, along) runs from 0 to 1 over its width, and from 0 at the root to 1 at the tip.
    /// </param>
    /// <param name="color">Gets the same two numbers, and whether it is the underside.</param>
    /// <param name="thickness">From the vane to the top of the shaft.</param>
    /// <param name="gap">How much narrower the last part is, 0..1, which leaves a gap to the next feather.</param>
    public static void Add(PosedMesh mesh, Func<float, float, PosedPoint> vane,
        Func<float, float, bool, Vector3> color, PosedPoint thickness, float gap, BirdPart part)
    {
        float[] rows = mesh.Detail.FeatherRows;
        // Every side has its own crossings, although they lie in the same place, so each can have its own color.
        mesh.Sheet(rows.Length - 1, CellsOnTop,
            (row, column) => Top(rows[row], column / (float)CellsOnTop),
            (row, column) => color(column / (float)CellsOnTop, rows[row], false),
            part: part);
        mesh.Sheet(rows.Length - 1, CellsBelow,
            (row, column) => vane(Narrow(column, rows[row]), rows[row]),
            (row, column) => color(column, rows[row], true),
            part: part);

        PosedPoint Top(float along, float across)
        {
            bool isShaft = across == 0.5f;
            if (isShaft) return vane(across, along) + thickness * (1 - 0.7f * along);
            // The corners of the tip lie a little back, so it is round.
            return vane(Narrow(across, along), MathF.Min(along, 0.965f));
        }

        // Full width at first, narrower near the end.
        float Narrow(float across, float along)
        {
            float width = along <= 0.6f ? 1 : along < 1 ? 1 - 0.55f * gap : 0.62f - 0.32f * gap;
            return 0.5f + (across - 0.5f) * width;
        }
    }
}
