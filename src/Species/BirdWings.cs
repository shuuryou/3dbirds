using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>
/// A wing is an arm covered with small feathers (the coverts), and a row of long flight feathers behind it. Flying,
/// it is spread flat to the side; perched, the same feathers slide over each other against the flank. The beating is
/// not modeled here: the vertex shader bends the wing at the shoulder and the elbow.
/// <para>
/// Positions on the spread wing are (span, chord): span from 0 at the shoulder to 1 at the tip, chord from 0 at the
/// front edge to 1 at the rear. On the closed wing they are (back, up): back from 0 at the front to 1 at its tip,
/// up from 0 at the lower edge to 1 at the upper one.
/// </para>
/// </summary>
static class BirdWings
{
    /// <summary>Where the arm ends and only feathers go on, as a span.</summary>
    public const float HandEnd = 0.72f;

    /// <summary>The coverts reach this far back, as a chord.</summary>
    const float CovertChord = 0.55f;

    const float Overlap = 0.35f;            // of the width of a feather
    const float ShoulderZ = 0.12f;
    const float ElbowShare = 0.42f;         // of the length of the wing
    const float FoldedFront = 0.22f;        // where the closed wing begins, in body lengths from the center

    /// <summary>Where the wing hinges, as (sideways, up).</summary>
    public static Vector2 Shoulder(Shape shape) => new(shape.HalfWidth * 0.72f, shape.HalfHeight * 0.42f);

    /// <summary>Distance from the shoulder to the second hinge.</summary>
    public static float Elbow(Shape shape) => shape.WingLength * ElbowShare;

    public static void Add(PosedMesh mesh, BirdSpecies species, BirdSkin skin)
    {
        if (species.Shape.WingLength <= 0) return;
        var outline = new WingOutline(species.Shape);
        foreach (int side in new[] { -1, 1 })
        {
            AddFlightFeathers(mesh, species, skin, outline, side);
            AddCoverts(mesh, species, skin, outline, side);
        }
    }

    // ---- Flight feathers ----------------------------------------------------------------------------------

    static void AddFlightFeathers(PosedMesh mesh, BirdSpecies species, BirdSkin skin, WingOutline outline, int side)
    {
        var shape = species.Shape;
        int count = mesh.Detail.WingFeathers;
        for (int feather = 0; feather < count; feather++)
        {
            float layer = 1 - feather / (float)count;           // the inner ones lie on top
            // Only the feathers of the hand stand apart like fingers.
            float gap = shape.WingFingers * Mathematics.SmoothStep(0.45f, 0.75f, feather / (float)count);

            // From the width of this feather to its place in the whole row.
            float InRow(float across) => Math.Clamp((feather + across * (1 + Overlap)) / count, 0, 1);

            Feather.Add(mesh,
                (across, along) => new PosedPoint(
                    FoldedFeather(shape, skin, side, InRow(across), along, layer),
                    SpreadFeather(shape, outline, side, InRow(across), along, layer)),
                (across, along, isUnderside) =>
                {
                    var place = Vector2.Lerp(outline.Root(InRow(across)), outline.Tip(InRow(across)), along);
                    float span = place.X / shape.WingLength;
                    var color = ColorAt(species.Plumage, span, outline.Chord(span, place.Y), isUnderside);
                    // A shade darker where it disappears under its neighbor: that draws a line between the two.
                    return color * (0.84f + 0.24f * across);
                },
                thickness: new PosedPoint(new Vector3(side * 0.008f, 0, 0), new Vector3(0, 0.010f, 0)),
                gap,
                part: BirdPart.Wing);
        }
    }

    static Vector3 SpreadFeather(Shape shape, WingOutline outline, int side, float inRow, float along, float layer)
    {
        var place = Vector2.Lerp(outline.Root(inRow), outline.Tip(inRow), along);
        place.Y += 0.05f * inRow * MathF.Sin(along * MathF.PI);         // feathers of the hand curve backward
        float span = place.X / shape.WingLength;
        return Spread(shape, side, place, Arch(span, outline.Chord(span, place.Y)) + 0.012f * (layer - 0.5f));
    }

    static Vector3 FoldedFeather(Shape shape, BirdSkin skin, int side, float inRow, float along, float layer)
    {
        // The roots disappear under the coverts, into the flank.
        float outward = -0.03f * (1 - MathF.Min(along * 5, 1)) + 0.008f + 0.010f * layer;
        float up = 0.96f - 0.92f * inRow;
        // The inner feathers cover the others like a fan that is pushed together; the outer ones reach the tip.
        float tip = 0.62f + 0.38f * Mathematics.SmoothStep(0, 0.8f, inRow);
        return Folded(shape, skin, side, back: float.Lerp(0.20f, tip, along), up, outward);
    }

    // ---- Coverts ------------------------------------------------------------------------------------------

    /// <summary>
    /// The arm: a sheet that starts under the wing, bends around the front edge and ends on top, over the roots of
    /// the flight feathers.
    /// </summary>
    static void AddCoverts(PosedMesh mesh, BirdSpecies species, BirdSkin skin, WingOutline outline, int side)
    {
        const int spanSteps = 7;
        // How far back each column lies: 0 is the front edge, 1 the last covert. Below zero is the underside.
        float[] columns = [-0.90f, -0.33f, 0, 0.18f, 0.58f, 1];
        var shape = species.Shape;

        float SpanOf(int row) => row / (float)spanSteps * (HandEnd + 0.03f);

        // Toward the hand the coverts get shorter.
        float ChordOf(int row, int column) =>
            CovertChord * MathF.Abs(columns[column]) * (1 - 0.45f * row / spanSteps);

        mesh.Sheet(spanSteps, columns.Length - 1,
            (row, column) => new PosedPoint(
                FoldedCovert(shape, skin, side, up: 1 - row / (float)spanSteps, columns[column]),
                SpreadCovert(shape, outline, side, SpanOf(row), ChordOf(row, column), columns[column] < 0)),
            (row, column) => ColorAt(species.Plumage, SpanOf(row), ChordOf(row, column), columns[column] < 0),
            part: BirdPart.Wing);
    }

    static Vector3 SpreadCovert(Shape shape, WingOutline outline, int side, float span, float chord,
        bool isUnderside)
    {
        float forward = float.Lerp(outline.Front(span), outline.Rear(span), chord);
        float thickness = 0.012f + 0.05f * (1 - span) * MathF.Sin(MathF.Min(chord * 2.2f, 1) * MathF.PI);
        float height = Arch(span, chord) + (isUnderside ? -thickness : thickness);
        return Spread(shape, side, new Vector2(span * shape.WingLength, forward), height);
    }

    static Vector3 FoldedCovert(Shape shape, BirdSkin skin, int side, float up, float column)
    {
        if (column < 0) return Folded(shape, skin, side, back: 0.3f, up: 0.5f, outward: -0.09f);    // out of sight

        float fromMiddle = 2 * up - 1;
        float roundFront = 0.20f * fromMiddle * fromMiddle * (1 - column);
        // The front edge sinks into the feathers of the breast.
        float outward = -0.05f + 0.085f * Mathematics.SmoothStep(0, 0.15f, column);
        return Folded(shape, skin, side, shape.FoldedCover * column + roundFront, up, outward);
    }

    // ---- Two poses ----------------------------------------------------------------------------------------

    /// <summary>Curved from front to rear near the body, like the wing of an airplane, and flat at the tip.</summary>
    static float Arch(float span, float chord) => 0.045f * MathF.Sin(chord * MathF.PI) * (1 - 0.8f * span);

    static Vector3 Spread(Shape shape, int side, Vector2 place, float height)
    {
        var shoulder = Shoulder(shape);
        return new Vector3(side * (shoulder.X + place.X), shoulder.Y + height, ShoulderZ + place.Y);
    }

    /// <summary>The closed wing lies against the flank and tapers toward the tail.</summary>
    static Vector3 Folded(Shape shape, BirdSkin skin, int side, float back, float up, float outward)
    {
        float z = float.Lerp(FoldedFront, shape.FoldedWingTip, back);
        float halfHeight = (0.64f * (1 - MathF.Pow(back, 1.6f)) + 0.05f) * shape.HalfHeight;
        float middle = float.Lerp(0.12f, 0.16f, back) * shape.HalfHeight;
        float y = middle + halfHeight * (2 * up - 1);
        float x = MathF.Max(skin.Flank(y, z), 0.035f) + outward;
        return shape.SitUp(new Vector3(side * x, y, z));
    }

    static Vector3 ColorAt(Plumage plumage, float span, float chord, bool isUnderside) =>
        isUnderside && plumage.Underwing is { } underwing ? underwing(span, chord) : plumage.Wing(span, chord);
}
