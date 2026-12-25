using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Species;

/// <summary>
/// Legs with a bend and feet with toes. What looks like a knee that bends the wrong way is the ankle: a bird stands
/// on its toes. In flight the legs are tucked into the belly or trail behind.
/// </summary>
static class BirdLegs
{
    const float FootZ = 0.03f;

    /// <summary>Three toes forward and one back, in degrees from straight ahead.</summary>
    static readonly float[] ToeAngles = [-32, 0, 32, 180];

    public static void Add(PosedMesh mesh, BirdSpecies species)
    {
        if (species.Shape.LegRadius <= 0) return;
        AddLeg(mesh, species, side: -1);
        AddLeg(mesh, species, side: 1);
    }

    static void AddLeg(PosedMesh mesh, BirdSpecies species, int side)
    {
        var shape = species.Shape;
        float radius = shape.LegRadius;
        float x = side * shape.HalfWidth * 0.40f;
        float hipHeight = -shape.HalfHeight * 0.70f;
        float footHeight = -shape.LegLength + radius;       // the soles are exactly LegLength below the center
        float ankleHeight = float.Lerp(footHeight, hipHeight, 0.52f);
        float ankleBack = shape.AnkleBack * (hipHeight - footHeight);

        // Trailing legs reach beyond the tail; tucked ones hardly leave the feathers of the belly.
        float reach = shape.LegsTrail ? shape.LegLength * 0.85f : 0.13f;
        float flyingHeight = shape.LegsTrail ? -0.06f : -shape.HalfHeight * 0.72f;
        float flyingZ = shape.LegsTrail ? -0.38f : -0.16f;
        Vector3 InFlight(float along) => new(side * 0.05f, flyingHeight, flyingZ - reach * along);

        var part = side > 0 ? BirdPart.LeftLeg : BirdPart.RightLeg;
        var hip = new PosedPoint(new Vector3(x, hipHeight, FootZ - 0.03f), InFlight(0), Follow: 0);
        var ankle = new PosedPoint(new Vector3(x, ankleHeight, FootZ - ankleBack), InFlight(0.5f), Follow: 0.48f);
        var foot = new PosedPoint(new Vector3(x, footHeight, FootZ), InFlight(1), Follow: 1);
        var color = species.Plumage.Legs;

        // The thigh is a feathered trouser that comes out of the belly.
        float thigh = MathF.Min(shape.HalfWidth * 0.30f, 0.075f);
        var knee = PosedPoint.Mix(hip, ankle, 0.75f);
        AddRod(mesh, hip, knee, thigh, radius * 1.3f, species.Plumage.Body(0.6f, -0.9f), part);
        AddRod(mesh, PosedPoint.Mix(hip, ankle, 0.4f), ankle, radius, radius * 1.15f, color, part);
        AddRod(mesh, ankle, foot, radius * 1.15f, radius, color, part);
        AddFoot(mesh, shape, foot, color, part);
    }

    static void AddFoot(PosedMesh mesh, Shape shape, PosedPoint foot, Vector3 color, BirdPart part)
    {
        PosedPoint Toe(float degrees, float share)
        {
            float angle = degrees * MathF.PI / 180;
            float length = shape.ToeLength * share * (degrees == 180 ? 0.6f : 1);
            var standing = new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * length;
            var together = new Vector3(MathF.Sin(angle) * 0.2f, 0, -MathF.Abs(MathF.Cos(angle))) * length;
            return foot + new PosedPoint(standing, together);
        }

        foreach (float degrees in ToeAngles)
            AddRod(mesh, foot, Toe(degrees, 1), shape.LegRadius, shape.LegRadius * 0.6f, color, part);

        if (!shape.HasWebbedFeet) return;
        for (int web = 0; web < 2; web++)
        {
            // Two cells from toe to toe, the middle one drawn in a little.
            mesh.Sheet(1, 2,
                (row, column) => row == 0
                    ? foot
                    : Toe(float.Lerp(ToeAngles[web], ToeAngles[web + 1], column / 2f), column == 1 ? 0.78f : 0.94f),
                (_, _) => color * 0.92f,
                part: part);
        }
    }

    static void AddRod(PosedMesh mesh, PosedPoint start, PosedPoint end, float startRadius, float endRadius,
        Vector3 color, BirdPart part)
    {
        int sides = mesh.Detail.RodSides;
        mesh.Sheet(1, sides,
            (row, column) =>
            {
                float angle = column * MathF.Tau / sides;
                var center = row == 0 ? start : end;
                float radius = row == 0 ? startRadius : endRadius;
                return center + new PosedPoint(
                    AroundRod(end.Perched - start.Perched, angle) * radius,
                    AroundRod(end.Flying - start.Flying, angle) * radius);
            },
            (_, _) => color,
            isTube: true,
            part: part);
    }

    /// <summary>A direction at right angles to the rod. Rods here never point sideways.</summary>
    static Vector3 AroundRod(Vector3 direction, float angle)
    {
        var front = Vector3.Normalize(Vector3.Cross(direction, Vector3.UnitX));
        var right = Vector3.Normalize(Vector3.Cross(front, direction));
        return right * MathF.Cos(angle) + front * MathF.Sin(angle);
    }
}
