using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;

namespace Birds3D.Cameos.People;

/// <summary>
/// Everything below the chin: a coat, two arms with mittens, two legs with sensible shoes, and a scarf. It bends, so it
/// is built again in every frame (see <see cref="FlexibleMesh"/>), each time for another <see cref="Posture"/>.
/// <para>
/// Mittens are not laziness. A hand with five fingers that is nearly right looks wrong, and a mitten cannot look
/// wrong. The same goes for most of a person: what one leaves out cannot frighten anybody.
/// </para>
/// </summary>
static class PersonBody
{
    const float UpperArm = 0.25f;
    const float Forearm = 0.24f;
    const float HemHeight = 0.25f;
    const float CollarHeight = 1.16f;

    /// <summary>
    /// Half the width of the coat at even steps from the hem to the collar. This one row of numbers is the figure.
    /// </summary>
    static readonly float[] Outline = [0.285f, 0.280f, 0.272f, 0.264f, 0.256f, 0.246f, 0.226f, 0.188f, 0.090f];

    const float Depth = 0.93f;              // from front to back, as a share of the width

    public static void Build(MeshBuilder mesh, PersonLook look, Posture posture)
    {
        AddLeg(mesh, look, posture, side: 1);
        AddLeg(mesh, look, posture, side: -1);
        mesh.At(posture.Sway, () =>
        {
            AddCoat(mesh, look, posture);
            AddArm(mesh, look, posture, side: 1);
            AddArm(mesh, look, posture, side: -1);
            mesh.At(posture.Chest, () => WoollyScarf.Add(mesh, new(0, 1.150f, 0.015f), radius: 0.118f,
                thickness: 0.048f, look.Scarf, look.ScarfStripe));
            if (posture.BagSide != 0)
                ShoppingBag.Add(mesh, posture.Hand(posture.BagSide), posture.BagSwing);
        });
    }

    // ---- The coat -----------------------------------------------------------------------------------------

    /// <summary>
    /// The whole coat as one formula: go up to a height, and from there outward in some direction. Buttons and
    /// pockets ask the same formula, so they stay on the cloth however she bends.
    /// </summary>
    /// <param name="angle">Radians around the coat; 0 is straight ahead, and a quarter turn is her left side.</param>
    /// <param name="lift">Meters above the cloth.</param>
    static Vector3 OnCoat(PersonLook look, Posture posture, float angle, float height, float lift)
    {
        float up = Math.Clamp((height - HemHeight) / (CollarHeight - HemHeight), 0, 1);
        float width = Smooth(Outline, up) * look.Roundness + lift;
        // A tummy, and shoulders that have carried a lot of shopping.
        float tummy = 0.022f * MathF.Sin(up * MathF.PI);
        var straight = new Vector3(
            MathF.Sin(angle) * width, height, MathF.Cos(angle) * width * Depth + tummy);
        return posture.Bend(straight);
    }

    /// <summary>As <see cref="Sample"/>, but it goes through the values in a curve instead of in straight lines.
    /// </summary>
    static float Smooth(float[] values, float t)
    {
        float place = t * (values.Length - 1);
        int index = Math.Min((int)place, values.Length - 2);
        float before = values[Math.Max(index - 1, 0)];
        float after = values[Math.Min(index + 2, values.Length - 1)];
        return CatmullRom(new(before), new(values[index]), new(values[index + 1]), new(after), place - index).X;
    }

    static void AddCoat(MeshBuilder mesh, PersonLook look, Posture posture)
    {
        mesh.AddSurface(columns: 26, rows: 16,
            (u, v) => OnCoat(look, posture, (u - 0.5f) * MathF.Tau, float.Lerp(CollarHeight, HemHeight, v), lift: 0),
            (_, v, _) => v > 0.93f ? look.Coat * 0.82f : look.Coat);

        // The edge where it closes, four large buttons, and two pockets.
        mesh.AddSurface(columns: 1, rows: 12,
            (u, v) => OnCoat(look, posture, float.Lerp(-0.135f, -0.105f, u), float.Lerp(1.10f, HemHeight, v), 0.004f),
            (_, _, _) => look.Coat * 0.62f);
        for (int button = 0; button < 4; button++)
        {
            var place = OnCoat(look, posture, angle: 0, height: 0.47f + button * 0.155f, lift: 0.006f);
            mesh.Ball(place, new(0.029f, 0.029f, 0.015f), detail: 1, look.Buttons);
        }
        foreach (int side in new[] { -1, 1 })
        {
            mesh.AddSurface(columns: 3, rows: 1,
                (u, v) => OnCoat(look, posture, side * 0.72f + (u - 0.5f) * 0.52f, 0.63f - 0.055f * v, 0.008f),
                (_, _, _) => look.Coat * 0.76f);
        }
    }

    // ---- Arms and legs ------------------------------------------------------------------------------------

    static void AddArm(MeshBuilder mesh, PersonLook look, Posture posture, int side)
    {
        var shoulder = posture.Shoulder(side);
        var hand = WithinReach(shoulder, posture.Hand(side));
        var elbow = FindJoint(shoulder, hand, UpperArm, Forearm, bendToward: new(side * 0.6f, -0.5f, -0.45f));
        var wrist = Vector3.Lerp(elbow, hand, 0.82f);
        mesh.AddLoft([shoulder, elbow, wrist], [new(0.076f), new(0.074f), new(0.068f)], sides: 12, Vector3.UnitZ,
            (along, _) => along > 0.88f ? look.Coat * 0.82f : look.Coat);

        // A mitten: a ball that is longer in the direction of the arm, and a thumb on the inside.
        var along = Vector3.Normalize(hand - elbow);
        var thumbSide = Vector3.Normalize(new Vector3(-side * 0.8f, 0.25f, 0.6f));
        mesh.AddLoft([wrist, hand, hand + along * 0.050f, hand + along * 0.068f],
            [new(0.046f), new(0.054f), new(0.036f), new(0.004f)], sides: 10, Vector3.UnitZ, (_, _) => look.Mittens);
        mesh.Ball(hand + thumbSide * 0.050f + along * 0.006f, new(0.022f, 0.026f, 0.022f), detail: 1, look.Mittens);
    }

    /// <summary>An arm does not get longer because something is far away.</summary>
    static Vector3 WithinReach(Vector3 shoulder, Vector3 hand)
    {
        const float longest = UpperArm + Forearm - 0.012f;
        var way = hand - shoulder;
        return way.Length() > longest ? shoulder + Vector3.Normalize(way) * longest : hand;
    }

    static void AddLeg(MeshBuilder mesh, PersonLook look, Posture posture, int side)
    {
        var sole = posture.Foot(side);
        var ankle = sole + new Vector3(0, 0.075f, -0.030f);
        var underTheCoat = new Vector3(side * 0.085f, 0.40f - posture.Squat, sole.Z * 0.45f);
        mesh.AddLoft([underTheCoat, ankle], [new(0.062f), new(0.047f)], sides: 9, Vector3.UnitX,
            (_, _) => look.Stockings);
        mesh.Ball(sole + new Vector3(0, 0.046f, 0.022f), new(0.062f, 0.046f, 0.105f), detail: 2, look.Shoes);
        mesh.Box(sole + new Vector3(0, 0.017f, -0.045f), new(0.080f, 0.034f, 0.060f), look.Shoes * 0.7f);
    }
}
