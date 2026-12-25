using System.Numerics;

namespace Birds3D.Species;

/// <summary>The tail: a fan of feathers, half folded when perched.</summary>
static class BirdTail
{
    const float Root = -0.40f;              // where it leaves the body; -Z is behind the bird
    const float RootHalfWidth = 0.055f;
    const float ClosedWidth = 0.60f;
    const float Overlap = 0.25f;            // of the width of a feather

    public static void Add(PosedMesh mesh, BirdSpecies species)
    {
        int count = mesh.Detail.TailFeathers;

        // From the number of a feather to -1 (left edge) .. 1 (right edge).
        float Across(float feather) => 2 * feather / count - 1;

        for (int feather = 0; feather < count; feather++)
        {
            float middle = Across(feather + 0.5f);
            float side = middle * count / (count - 1);      // the outer feathers as a whole count as -1 and 1
            Feather.Add(mesh,
                (across, along) => Point(species.Shape, Across(feather - Overlap + across * (1 + 2 * Overlap)),
                    along, layer: 1 - MathF.Abs(middle)),
                (across, along, _) => species.Plumage.Tail(side, along) * (0.94f + 0.12f * MathF.Abs(across - 0.5f)),
                thickness: species.Shape.Pose(new Vector3(0, 0.014f, 0)),
                gap: 0.2f,
                part: BirdPart.Body);
        }
        if (species.Shape.HasBustle) AddBustle(mesh, species);
    }

    /// <summary>A point of the fan. The middle feathers lie on top, layer 1; the outer ones below, layer 0.</summary>
    static PosedPoint Point(Shape shape, float across, float along, float layer)
    {
        float fromMiddle = MathF.Abs(across);
        float length = shape.TailFork > 0
            ? shape.TailLength - shape.TailFork * (1 - fromMiddle * fromMiddle)
            : shape.TailLength + shape.TailFork * fromMiddle;
        float halfWidth = float.Lerp(RootHalfWidth, shape.TailHalfWidth, along);
        var flying = new Vector3(
            across * halfWidth,
            0.02f + layer * 0.022f - 0.10f * halfWidth * fromMiddle,    // slightly rounded, like a roof
            -length * along);
        var closed = new Vector3(flying.X * ClosedWidth, flying.Y - 0.45f * halfWidth * fromMiddle, flying.Z);
        var root = new Vector3(0, 0, Root);
        return new PosedPoint(shape.SitUp(root + Shape.NoseUp(closed, -shape.TailLift)), root + flying);
    }

    /// <summary>
    /// Plumes that droop over the tail while standing. In flight all their corners meet in one point inside the
    /// body, so they vanish.
    /// </summary>
    static void AddBustle(PosedMesh mesh, BirdSpecies species)
    {
        const int plumes = 7;
        const float bustleAlong = 1.5f;     // tells the plumage rule that this is not the tail itself
        var shape = species.Shape;
        var color = species.Plumage.Tail(0, bustleAlong);
        for (int plume = 0; plume < plumes; plume++)
        {
            float side = 2f * plume / (plumes - 1) - 1;
            float length = 0.70f - 0.16f * side * side;
            Feather.Add(mesh,
                (across, along) =>
                {
                    float width = (across - 0.5f) * 0.12f;
                    // The middle plumes lie flat, those at the sides hang on edge, like thatch on a roof.
                    float x = side * (0.10f + 0.07f * along) + width * (1 - 0.6f * MathF.Abs(side));
                    float y = 0.20f - 0.62f * along * along - 0.10f * side * side - width * side;
                    var standing = new Vector3(x, y, -0.20f - length * along);
                    return new PosedPoint(shape.SitUp(standing), new Vector3(0, 0, -0.2f));
                },
                (across, _, _) => color * (0.9f + 0.3f * across),
                thickness: new PosedPoint(new Vector3(0, 0.03f, 0), Vector3.Zero),
                gap: 0.8f,
                part: BirdPart.Body);
        }
    }
}
