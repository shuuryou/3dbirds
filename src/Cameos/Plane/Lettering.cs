using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;

namespace Birds3D.Cameos.Plane;

/// <summary>A piece of a letter between two upright cuts. Its upper and lower edge are straight.</summary>
readonly record struct Strip(float Left, float Right, float BottomLeft, float BottomRight, float TopLeft,
    float TopRight);

/// <summary>
/// Cuts letters out of cloth. Windows knows the outline of every letter, but a graphics card wants triangles. So each
/// line of text is cut from top to bottom at every corner of its outline. Between two cuts nothing bends or crosses,
/// and what is left there are simple strips with four corners. Many narrow strips can also wave in the wind.
/// </summary>
static class Lettering
{
    const string FontName = "Segoe UI";
    const string PictureFontName = "Segoe UI Emoji";     // for a cake or a balloon, here as an outline
    const float FontSize = 100;             // while cutting; the outlines are scaled afterward
    const float Flatness = 0.7f;            // how far a straight piece may be away from the curve
    const float CutSpacing = 0.8f;          // cuts closer together than this become one
    const int WidestStrip = 16;             // in cuts, so that long strokes bend with the cloth as well

    /// <summary>A straight piece of an outline, from left to right. The columns count cuts.</summary>
    /// <param name="Direction">1 if the outline runs to the right here, and -1 if it runs to the left.</param>
    readonly record struct Edge(int From, int To, float FromY, float ToY, int Direction)
    {
        public float At(float column) => FromY + (ToY - FromY) * (column - From) / (To - From);
    }

    /// <summary>The strips of one line of text. It starts at 0 and stands on the height 0.</summary>
    /// <param name="size">Of the font. A capital letter is about 0.7 times as high.</param>
    public static List<Strip> Cut(string text, float size)
    {
        var edges = FindEdges(text);
        var strips = new List<Strip>();
        int[] cuts = [.. edges.SelectMany(edge => new[] { edge.From, edge.To }).Distinct().Order()];
        for (int i = 0; i + 1 < cuts.Length; i++)
        {
            Edge[] between = [.. edges.Where(edge => edge.From <= cuts[i] && edge.To >= cuts[i + 1])];
            for (int from = cuts[i]; from < cuts[i + 1]; from += WidestStrip)
                AddStrips(strips, between, from, Math.Min(from + WidestStrip, cuts[i + 1]), size / FontSize);
        }
        return strips;
    }

    /// <summary>
    /// Goes up between two cuts and counts: an outline to the right adds one, an outline to the left takes one away.
    /// Where the count is not zero, there is ink. That is also how the hole gets into an O.
    /// </summary>
    static void AddStrips(List<Strip> strips, Edge[] edges, int from, int to, float scale)
    {
        float middle = (from + to) / 2f;
        Array.Sort(edges, (a, b) => a.At(middle).CompareTo(b.At(middle)));
        int count = 0;
        Edge bottom = default;
        foreach (var edge in edges)
        {
            if (count == 0) bottom = edge;
            count += edge.Direction;
            if (count != 0) continue;
            strips.Add(new Strip(from * CutSpacing * scale, to * CutSpacing * scale,
                bottom.At(from) * scale, bottom.At(to) * scale, edge.At(from) * scale, edge.At(to) * scale));
        }
    }

    static List<Edge> FindEdges(string text)
    {
        var edges = new List<Edge>();
        float start = 0;
        foreach (var (part, arePictures) in SplitByFont(text))
            start += AddPart(edges, part, arePictures ? PictureFontName : FontName, start);
        return edges;
    }

    /// <summary>Letters and pictures come from different fonts, so the text falls into parts.</summary>
    static List<(string Part, bool ArePictures)> SplitByFont(string text)
    {
        const int selectsVariant = 0xFE0F;  // follows some pictures, and is itself invisible
        const int joiner = 0x200D;          // glues several pictures into one
        var parts = new List<(string Part, bool ArePictures)>();
        foreach (var letter in text.EnumerateRunes())
        {
            if (letter.Value is selectsVariant or joiner) continue;
            bool isPicture = letter.Value is >= 0x1F000 and < 0x20000 or >= 0x2600 and < 0x27C0 or 0x2B50;
            if (parts.Count > 0 && parts[^1].ArePictures == isPicture)
                parts[^1] = (parts[^1].Part + letter, isPicture);
            else
                parts.Add((letter.ToString(), isPicture));
        }
        return parts;
    }

    /// <returns>How wide it is, with the spaces at its end.</returns>
    static float AddPart(List<Edge> edges, string text, string fontName, float left)
    {
        // Windows takes a similar font if this one is missing, and borrows letters that the font does not have.
        using var font = new Font(fontName, FontSize, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        using var paper = new Bitmap(1, 1);
        using var ruler = Graphics.FromImage(paper);
        float width = ruler.MeasureString(text, font, PointF.Empty, format).Width;
        using var path = new GraphicsPath();
        path.AddString(text, font.FontFamily, (int)FontStyle.Bold, FontSize, new PointF(left, 0), format);
        if (path.PointCount == 0) return width;
        path.Flatten(null, Flatness);

        float baseline = font.FontFamily.GetCellAscent(FontStyle.Bold) * FontSize
            / font.FontFamily.GetEmHeight(FontStyle.Bold);
        var points = path.PathPoints;
        byte[] kinds = path.PathTypes;
        int start = 0;
        for (int i = 0; i < points.Length; i++)
        {
            if ((kinds[i] & (byte)PathPointType.PathTypeMask) == (byte)PathPointType.Start) start = i;
            bool isLast = i + 1 == points.Length
                || (kinds[i + 1] & (byte)PathPointType.PathTypeMask) == (byte)PathPointType.Start;
            AddEdge(edges, points[i], points[isLast ? start : i + 1], baseline);
        }
        return width;
    }

    static void AddEdge(List<Edge> edges, PointF a, PointF b, float baseline)
    {
        int columnA = (int)MathF.Round(a.X / CutSpacing);
        int columnB = (int)MathF.Round(b.X / CutSpacing);
        if (columnA == columnB) return;     // upright: it lies on a cut
        // In a picture, y counts downward from the top.
        float heightA = baseline - a.Y;
        float heightB = baseline - b.Y;
        edges.Add(columnA < columnB
            ? new Edge(columnA, columnB, heightA, heightB, Direction: 1)
            : new Edge(columnB, columnA, heightB, heightA, Direction: -1));
    }
}
