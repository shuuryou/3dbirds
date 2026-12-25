using System.Numerics;

namespace Birds3D.Species;

/// <summary>What sits on the head: eyes, bill and crest. The head itself is part of the skin.</summary>
static class BirdHead
{
    public static void Add(PosedMesh mesh, BirdSpecies species, BirdSkin skin)
    {
        AddEye(mesh, species, skin, side: -1);
        AddEye(mesh, species, skin, side: 1);
        AddBill(mesh, species, skin);
        if (species.Shape.HasPouch) AddPouch(mesh, species, skin);
        for (int i = 0; i < species.Shape.FishInBill; i++)
            AddFish(mesh, species, skin, i);
        if (species.Shape.CrestLength > 0) AddCrest(mesh, species, skin);
        if (species.Shape.Topknot > 0) AddTopknot(mesh, species, skin);
    }

    // ---- Eyes ---------------------------------------------------------------------------------------------

    static void AddEye(PosedMesh mesh, BirdSpecies species, BirdSkin skin, int side)
    {
        const float pupilHeight = 0.30f;        // in eye radii, like everything here
        const float ringHeight = 0.12f;
        var socket = skin.EyeSocket(side);
        float radius = species.Shape.HeadRadius * species.Shape.EyeSize;
        AddLens(mesh, socket, radius, pupilHeight, species.Plumage.Eye);
        AddGlint(mesh, socket, radius, pupilHeight);
        // A wider and almost flat one below it leaves a colored edge.
        if (species.Plumage.EyeRing is { } ring)
            AddLens(mesh, socket, radius, ringHeight, ring, width: species.Shape.EyeRingSize);
    }

    /// <summary>
    /// An eye lies in the head, and only a little of it looks out. So this is no ball, but a shallow dome that bends
    /// along with the head and has its edge in the feathers. Balls look glued on as soon as a bird comes close.
    /// </summary>
    /// <param name="height">How far its middle stands out, in eye radii.</param>
    /// <param name="width">From the middle to the edge, in eye radii.</param>
    static void AddLens(PosedMesh mesh, EyeSocket socket, float radius, float height, Vector3 color, float width = 1)
    {
        const int rings = 3;
        const int corners = 14;
        const float edgeHeight = 0.02f;         // almost nothing; at 0 skin and eye would flicker through each other
        mesh.Sheet(rings, corners,
            (ring, corner) =>
            {
                float outward = ring / (float)rings;
                float around = corner * MathF.Tau / corners;
                float dome = float.Lerp(height, edgeHeight, outward * outward);
                var place = new Vector2(MathF.Cos(around), MathF.Sin(around)) * outward * width;
                return socket.At(place * radius, dome * radius);
            },
            (_, _) => color,
            isTube: true);
    }

    /// <summary>The sun mirrored in the eye: one white cell. It is what makes an animal look alive.</summary>
    static void AddGlint(PosedMesh mesh, EyeSocket socket, float radius, float height)
    {
        const float size = 0.28f;
        mesh.Sheet(1, 1,
            (row, column) => socket.At(new Vector2(0.10f + size * column, 0.26f + size * row) * radius,
                (height + 0.02f) * radius),
            (_, _) => Vector3.One);
    }

    // ---- Bill ---------------------------------------------------------------------------------------------

    /// <summary>The middle of the bill at a point along its length, 0..1, from the center of the head.</summary>
    static Vector3 BillLine(Shape shape, float along)
    {
        float bend = shape.BillHook * shape.BillLength * along * along * along;
        return new Vector3(0, -0.12f * shape.HeadRadius - bend, 0.80f * shape.HeadRadius + shape.BillLength * along);
    }

    public static PosedPoint BillTip(Shape shape, BirdSkin skin) => skin.OnHead(BillLine(shape, along: 1));

    static void AddBill(PosedMesh mesh, BirdSpecies species, BirdSkin skin)
    {
        int sides = mesh.Detail.RodSides + 2;
        var shape = species.Shape;
        var bands = species.Plumage.BillBands;
        float[] rows = bands == null ? [0, 0.3f, 0.6f, 0.85f, 1] : RowsForBands(bands);
        mesh.Sheet(rows.Length - 1, sides,
            (row, column) =>
            {
                float angle = column * MathF.Tau / sides;
                float thickness = shape.BillRadius * (1 - 0.93f * MathF.Pow(rows[row], shape.BillTaper));
                var around = new Vector3(MathF.Sin(angle), MathF.Cos(angle) * shape.BillDepth, 0) * thickness;
                return skin.OnHead(BillLine(shape, rows[row]) + around);
            },
            (row, column) => bands == null
                ? BillColor(species.Plumage, rows[row], up: MathF.Cos(column * MathF.Tau / sides))
                : bands[row / 2].Color,
            isTube: true);
    }

    /// <summary>
    /// Where each band begins and ends. So every border is in the list twice, in the color of either side: colors
    /// are blended between rows, and two rows in the same place leave no room for a blend.
    /// </summary>
    static float[] RowsForBands((float Until, Vector3 Color)[] bands)
    {
        var rows = new float[bands.Length * 2];
        for (int i = 0; i < bands.Length; i++)
        {
            rows[i * 2] = i == 0 ? 0 : bands[i - 1].Until;
            rows[i * 2 + 1] = bands[i].Until;
        }
        return rows;
    }

    static Vector3 BillColor(Plumage plumage, float along, float up)
    {
        if (up < -0.3f && plumage.LowerBill is { } lower) return lower;
        return along > 0.8f ? plumage.BillTip ?? plumage.Bill : plumage.Bill;
    }

    /// <summary>Loose skin that hangs from the lower bill, deepest near the throat.</summary>
    static void AddPouch(PosedMesh mesh, BirdSpecies species, BirdSkin skin)
    {
        const int rows = 6;
        const int columns = 6;
        var shape = species.Shape;
        mesh.Sheet(rows, columns,
            (row, column) =>
            {
                float along = row / (float)rows * 0.92f;
                float angle = column * MathF.PI / columns;              // half a circle, from side to side
                float width = shape.BillRadius * 0.92f * (1 - 0.80f * along);
                float depth = shape.BillRadius * 2.6f * MathF.Pow(1 - along, 0.7f) * MathF.Sin(0.5f + along * 2.6f);
                var hang = new Vector3(MathF.Cos(angle) * width, -MathF.Sin(angle) * depth, 0);
                return skin.OnHead(BillLine(shape, along) + hang);
            },
            (_, _) => species.Plumage.Pouch);
    }

    /// <summary>
    /// A sand eel, held by its middle: one narrow sheet that droops on both sides. A puffin carries ten at a time, and
    /// nobody knows how it catches the last one without dropping the first.
    /// </summary>
    static void AddFish(PosedMesh mesh, BirdSpecies species, BirdSkin skin, int number)
    {
        const int cells = 6;
        var shape = species.Shape;
        float place = 0.45f + 0.40f * number / MathF.Max(shape.FishInBill - 1, 1);
        float halfLength = shape.BillLength * (0.95f - 0.12f * (number % 3));
        float lean = 0.10f * (number % 3 - 1);
        var middle = BillLine(shape, place) - new Vector3(0, 0.25f * shape.BillRadius, 0);
        mesh.Sheet(cells, 1,
            (row, column) =>
            {
                float along = row * 2f / cells - 1;                     // -1 at the tail, 1 at the head
                float depth = shape.BillLength * 0.17f * (1.05f - MathF.Pow(MathF.Abs(along), 3));
                float droop = -0.45f * along * along * halfLength;
                var point = middle + new Vector3(along * halfLength, droop, lean * along * along);
                return skin.OnHead(point + new Vector3(0, (column * 2 - 1) * depth, 0));
            },
            (_, column) => column == 1 ? new Vector3(0.36f, 0.45f, 0.52f) : new Vector3(0.86f, 0.90f, 0.92f));
    }

    /// <summary>A row of balls that grow and overlap, along a curve that goes up and then tips over.</summary>
    static void AddTopknot(PosedMesh mesh, BirdSpecies species, BirdSkin skin)
    {
        const int balls = 6;
        float length = species.Shape.Topknot;
        var root = new Vector3(0, 0.90f, 0.30f) * species.Shape.HeadRadius;
        for (int ball = 0; ball < balls; ball++)
        {
            float along = ball / (balls - 1f);
            var offset = new Vector3(0, 0.95f * along - 0.62f * along * along * along,
                0.10f * along + 0.55f * along * along * along);
            float radius = length * (0.075f + 0.115f * along);
            mesh.Ball(skin.OnHead(root + offset * length), new Vector3(0.7f, 1.35f, 1.1f) * radius,
                species.Plumage.Bill);
        }
    }

    // ---- Crest --------------------------------------------------------------------------------------------

    /// <summary>
    /// A few narrow feathers that rise from the crown and lean back: a single row on edge, best seen from the side,
    /// or two tufts that are best seen from the front.
    /// </summary>
    static void AddCrest(PosedMesh mesh, BirdSpecies species, BirdSkin skin)
    {
        float split = species.Shape.CrestSplit;
        if (split > 0) AddTuft(mesh, species, skin, side: -split);
        AddTuft(mesh, species, skin, side: split);
    }

    static void AddTuft(PosedMesh mesh, BirdSpecies species, BirdSkin skin, float side)
    {
        const int feathers = 3;
        var shape = species.Shape;
        float radius = shape.HeadRadius;
        float split = MathF.Abs(side);
        var color = species.Plumage.Head(Vector3.UnitY);
        // Turns the flat side of the feathers from sideways to forward.
        var across = Vector3.Lerp(new Vector3(0, 0.7f, 0.7f), Vector3.UnitX, split) * radius * 0.34f;
        for (int feather = 0; feather < feathers; feather++)
        {
            float length = shape.CrestLength * (1 - 0.2f * feather);            // the front one is the longest
            var root = new Vector3(side * 0.62f, 0.80f - 0.12f * split, 0.35f - 0.40f * feather) * radius;
            Feather.Add(mesh,
                (width, along) =>
                {
                    var rise = new Vector3(side * 0.3f, 0.75f, -0.75f + 0.35f * along) * length;
                    if (shape.CrestSweep > 0) rise = Shape.NoseUp(rise, shape.CrestSweep);
                    return skin.OnHead(root + rise * along + across * (width - 0.5f));
                },
                (_, _, _) => color,
                thickness: default,
                gap: 1,
                part: BirdPart.Body);
        }
    }
}
