using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The family wash, flapping. Cloth here is a grid of small quads that knows how strongly the wind moves each row:
/// not at all along the line, where the pegs are, and more toward the hem. The vertex shader does the rest.
/// </summary>
public static class WashingLine
{
    const float Sag = 0.28f;
    const float HemSway = 5.5f;             // how much more than a branch the lower edge moves

    static readonly Vector3 Linen = Hex(0xF4F1EA);
    static readonly Vector3 Blue = Hex(0x4F7FB0);
    static readonly Vector3 Red = Hex(0xC24A41);
    static readonly Vector3 Rose = Hex(0xDDA0A0);
    static readonly Vector3 Yellow = Hex(0xE3BE58);

    /// <param name="from">Foot of the left-hand post. About ten meters of line fits everything.</param>
    /// <param name="perches">Receives places along the line: birds do not mind clean sheets.</param>
    public static void Add(Stage stage, Vector3 from, Vector3 to, float height, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        var along = Vector3.Normalize((to - from) with { Y = 0 });
        foreach (var foot in new[] { from, to })
            AddPost(mesh, foot, height, new Vector3(-along.Z, 0, along.X));

        var up = new Vector3(0, height, 0);
        float length = Vector3.Distance(from, to);
        var onLine = StringUp(mesh, from + up, to + up);
        HangEverything(new Cloth(mesh, onLine), length);
        if (perches == null) return;
        for (float distance = 0.4f; distance < length - 0.2f; distance += 0.55f)
            perches.Add(new Perch(onLine(distance) + new Vector3(0, 0.02f, 0), Vector3.UnitY));
    }

    /// <summary>
    /// A line without posts, from one window to another across a lane or a canal. It takes as much of the wash as there
    /// is room for.
    /// </summary>
    /// <param name="bareEnds">Meters of line at either end where nothing hangs, because nobody can reach it.</param>
    public static void AddBetween(Stage stage, Vector3 from, Vector3 to, float bareEnds = 0.35f)
    {
        Vector3[] colors = [Linen, Blue, Linen, Yellow, Rose, Linen, Red];
        float length = Vector3.Distance(from, to);
        var cloth = new Cloth(stage.Solid, StringUp(stage.Solid, from, to));
        int first = stage.Rng.Next(colors.Length);
        float place = bareEnds;
        for (int piece = 0; ; piece++)
        {
            float width = stage.Between(0.45f, 1.1f);
            if (place + width > length - bareEnds) return;
            var color = colors[(first + piece) % colors.Length];
            var second = piece % 3 == 2 ? Linen : color;
            cloth.Hang(place, width, drop: stage.Between(0.7f, 1.25f),
                (_, down) => (int)(down * 7) % 2 == 0 ? color : second);
            place += width + stage.Between(0.08f, 0.25f);
        }
    }

    /// <summary>Answers where the line is after so many meters.</summary>
    static Func<float, Vector3> StringUp(MeshBuilder mesh, Vector3 from, Vector3 to)
    {
        float length = Vector3.Distance(from, to);
        Vector3 OnLine(float distance)
        {
            float t = distance / length;
            return Vector3.Lerp(from, to, t) - new Vector3(0, Sag * 4 * t * (1 - t), 0);
        }

        const int pieces = 16;
        for (int i = 0; i < pieces; i++)
            mesh.Tube(OnLine(length * i / pieces), OnLine(length * (i + 1) / pieces), 0.016f, 0.016f, 4, Linen * 0.8f);
        return OnLine;
    }

    static void AddPost(MeshBuilder mesh, Vector3 foot, float height, Vector3 across)
    {
        var wood = Hex(0x7A6552);
        var top = foot + new Vector3(0, height, 0);
        mesh.Tube(foot - new Vector3(0, 0.3f, 0), top + new Vector3(0, 0.12f, 0), 0.075f, 0.065f, 7, wood);
        mesh.Tube(top - across * 0.5f, top + across * 0.5f, 0.045f, 0.045f, 5, wood);
    }

    /// <summary>From left to right, with distances as shares of the line.</summary>
    static void HangEverything(Cloth cloth, float length)
    {
        cloth.Hang(0.05f * length, width: 1.9f, drop: 1.65f, (_, _) => Linen);
        HangShirt(cloth, 0.285f * length, (_, down) => (int)(down * 9) % 2 == 0 ? Blue : Linen);
        cloth.Hang(0.43f * length, width: 1.5f, drop: 1.25f, Gingham);
        HangLongJohns(cloth, 0.62f * length, Rose);
        cloth.Hang(0.72f * length, width: 1.75f, drop: 1.6f, (_, down) => down > 0.86f ? Blue : Linen);
        for (int sock = 0; sock < 3; sock++)        // there is always one missing
            cloth.Hang(0.905f * length + sock * 0.25f, width: 0.15f, drop: 0.48f, (_, _) => sock == 1 ? Red : Yellow);
    }

    /// <summary>The red checks of every picnic: where two stripes cross, the color is twice as deep.</summary>
    static Vector3 Gingham(float across, float down)
    {
        int stripes = (int)(across * 8) % 2 + (int)(down * 7) % 2;
        return Mix(Linen, Red, stripes * 0.5f);
    }

    static void HangShirt(Cloth cloth, float at, Func<float, float, Vector3> color)
    {
        cloth.Hang(at, width: 0.28f, drop: 0.55f, color);
        cloth.Hang(at + 0.28f, width: 0.72f, drop: 1.05f, color);
        cloth.Hang(at + 1.0f, width: 0.28f, drop: 0.55f, color);
    }

    /// <summary>Grandfather's. Two legs under one waist.</summary>
    static void HangLongJohns(Cloth cloth, float at, Vector3 color)
    {
        cloth.Hang(at, width: 0.34f, drop: 1.4f, (_, _) => color);
        cloth.Hang(at + 0.34f, width: 0.10f, drop: 0.45f, (_, _) => color);
        cloth.Hang(at + 0.44f, width: 0.34f, drop: 1.4f, (_, _) => color);
    }

    /// <summary>Anything that hangs from the line, whose shape is given as "the point after so many meters".</summary>
    sealed class Cloth(MeshBuilder mesh, Func<float, Vector3> onLine)
    {
        const float Cell = 0.16f;           // meters; small enough to bend, large enough to be cheap

        /// <param name="start">Meters along the line.</param>
        /// <param name="color">Asked per cell with (across, down), both from 0 to 1.</param>
        public void Hang(float start, float width, float drop, Func<float, float, Vector3> color)
        {
            int columns = Math.Max(2, (int)(width / Cell));
            int rows = Math.Max(3, (int)(drop / Cell));
            var along = Vector3.Normalize(onLine(start + width) - onLine(start));
            var outward = Vector3.Normalize(new Vector3(-along.Z, 0, along.X));

            void AddCorner(int column, int row, Vector3 shade)
            {
                float across = column / (float)columns;
                float down = row / (float)rows;
                // Folds that open toward the hem.
                float fold = MathF.Sin((start + across * width) * 7) * 0.09f * MathF.Sqrt(down);
                var position = onLine(start + across * width) - new Vector3(0, down * drop, 0) + outward * fold;
                mesh.Raw(mesh.ToWorld(position), Vector3.Zero, shade, new Vector2(HemSway * down * down * drop, 0));
            }

            for (int column = 0; column < columns; column++)
            {
                for (int row = 0; row < rows; row++)
                {
                    var shade = color((column + 0.5f) / columns, (row + 0.5f) / rows);
                    AddCorner(column, row, shade);
                    AddCorner(column + 1, row, shade);
                    AddCorner(column + 1, row + 1, shade);
                    AddCorner(column, row, shade);
                    AddCorner(column + 1, row + 1, shade);
                    AddCorner(column, row + 1, shade);
                }
            }
        }
    }
}
