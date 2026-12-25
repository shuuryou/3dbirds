using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>An iron railing along a quay or a balcony: thin enough to look through, and a favorite of birds.</summary>
public static class Railing
{
    const float Height = 1.05f;             // meters
    const float WidestPostGap = 2.4f;
    const float BarGap = 0.24f;
    const float PerchGap = 0.62f;
    const float HandrailRadius = 0.035f;

    static readonly Vector3 Iron = Hex(0x2B3A3C);

    public static void Add(Stage stage, Vector3 from, Vector3 to, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        float length = Vector3.Distance(from, to);
        var up = Vector3.UnitY;
        Vector3 At(float distance, float height) => Vector3.Lerp(from, to, distance / length) + up * height;

        mesh.Tube(At(0, Height), At(length, Height), HandrailRadius, HandrailRadius, 6, Iron);
        mesh.Tube(At(0, 0.88f), At(length, 0.88f), 0.015f, 0.015f, 4, Iron);
        mesh.Tube(At(0, 0.14f), At(length, 0.14f), 0.018f, 0.018f, 4, Iron);
        // The posts share the length evenly, so that there is one at both ends.
        int fields = Math.Max((int)MathF.Ceiling(length / WidestPostGap), 1);
        float postGap = length / fields;
        for (int post = 0; post <= fields; post++)
        {
            float distance = post * postGap;
            mesh.Tube(At(distance, 0), At(distance, Height), 0.045f, 0.04f, 6, Iron);
            mesh.Ball(At(distance, Height + 0.05f), new Vector3(0.07f), detail: 1, Iron);
        }
        for (float distance = BarGap; distance < length; distance += BarGap)
            mesh.Tube(At(distance, 0.14f), At(distance, 0.88f), 0.012f, 0.012f, 3, Iron, caps: false);

        if (perches == null) return;
        for (float distance = PerchGap / 2; distance < length; distance += PerchGap)
        {
            bool isOnKnob = MathF.Abs(MathF.IEEERemainder(distance, postGap)) < 0.2f;
            if (!isOnKnob) perches.Add(new Perch(At(distance, Height + HandrailRadius), up));
        }
    }
}
