using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos.People;

/// <summary>Painted facial features on a rounded head centerd at the origin and facing +Z.</summary>
static class PersonHead
{
    /// <summary>Where the middle of the head is on a person who stands up straight.</summary>
    public static readonly Vector3 Middle = new(0, 1.335f, 0.025f);

    /// <summary>Half the width, the height and the depth, in meters.</summary>
    static readonly Vector3 Radii = new(0.178f, 0.180f, 0.168f);

    /// <summary>
    /// How much light the skin gives off by itself. Skin is not paint: light goes in, wanders about under it and comes
    /// out again warm and pink, also on the side that is in the shade. Without a trace of that a face away from the
    /// lamps is as gray as putty, and she would look unwell. See it by setting this to 0 at the Christmas market.
    /// </summary>
    public const float WarmthOfSkin = 0.20f;

    static readonly Vector3 EyeColor = Hex(0x33221C);
    static readonly Vector3 MouthColor = Hex(0xB2434C);

    // On the face: x to her left, y up. The face is about 1 wide and 1 high.
    static readonly Vector2 EyePlace = new(0.335f, 0.09f);
    static readonly Vector2 CheekPlace = new(0.60f, -0.24f);
    const float MouthHeight = -0.36f;
    const float MouthHalfWidth = 0.27f;

    public static void Build(MeshBuilder mesh, PersonLook look, Expression expression, float hatSquash)
    {
        mesh.Glow = WarmthOfSkin;
        AddSkin(mesh, look, expression);
        mesh.Ball(OnFace(new(0, -0.09f), 0.010f, expression), new(0.027f, 0.024f, 0.024f), detail: 2,
            Mix(look.Skin, look.Cheeks, 0.45f));
        mesh.Glow = 0;
        foreach (int side in new[] { -1, 1 })
        {
            AddEye(mesh, expression, side);
            AddBrow(mesh, look, expression, side);
        }
        AddMouth(mesh, expression);
        Hairdo.Add(mesh, look);
        if (look.Hat is { } felt) FeltHat.Add(mesh, felt, look.HatBand, hatSquash);
    }

    // ---- The shape ----------------------------------------------------------------------------------------

    /// <summary>
    /// The skin in a direction, seen from the middle of the head: an egg, with a bump for each cheek and one for the
    /// chin. The cheeks rise when she smiles, and that does more for a smile than the mouth.
    /// </summary>
    /// <param name="lift">Meters above the skin, for paint that has to lie on it, and for hair.</param>
    public static Vector3 OnHead(Vector3 direction, float lift, float smile = 0)
    {
        direction = Vector3.Normalize(direction);
        float egg = 1 / (direction / Radii).Length();
        float cheeks = (0.013f + 0.007f * smile) * Cheek(direction, smile);
        float chin = 0.010f * Nearness(direction, new(0, -0.80f, 0.75f), sharpness: 16);
        return direction * (egg + cheeks + chin + lift);
    }

    static float Cheek(Vector3 direction, float smile)
    {
        // Both cheeks in one go: fold the head in half.
        var folded = direction with { X = MathF.Abs(direction.X) };
        return Nearness(folded, new(CheekPlace.X, CheekPlace.Y + 0.05f * smile, 1), sharpness: 15);
    }

    /// <summary>1 where two directions are the same, and softly down to 0 around it.</summary>
    static float Nearness(Vector3 direction, Vector3 center, float sharpness) =>
        MathF.Exp((Vector3.Dot(direction, Vector3.Normalize(center)) - 1) * sharpness);

    /// <summary>A point of the drawing of the face, laid on the skin.</summary>
    static Vector3 OnFace(Vector2 point, float lift, Expression expression) =>
        OnHead(new Vector3(point, 1), lift, expression.Smile);

    static void AddSkin(MeshBuilder mesh, PersonLook look, Expression expression)
    {
        // Around the head from the back over her right side, and down from the crown to the chin.
        static Vector3 Direction(float u, float v)
        {
            float around = (u - 0.5f) * MathF.Tau;
            float down = v * MathF.PI;
            float outward = MathF.Sin(down);
            return new Vector3(MathF.Sin(around) * outward, MathF.Cos(down), MathF.Cos(around) * outward);
        }
        mesh.AddSurface(columns: 32, rows: 20,
            (u, v) => OnHead(Direction(u, v), 0, expression.Smile),
            (u, v, _) => Mix(look.Skin, look.Cheeks, 0.80f * Cheek(Direction(u, v), smile: 0.5f)));
    }

    // ---- The paint ----------------------------------------------------------------------------------------

    /// <summary>
    /// A stroke of paint from left to right, between an upper and a lower edge. Both are heights on the face, asked
    /// with a number from -1 (left end) over 0 (middle) to 1 (right end).
    /// </summary>
    static void AddStroke(MeshBuilder mesh, Expression expression, float middle, float halfWidth, int columns,
        Func<float, float> upper, Func<float, float> lower, Vector3 color)
    {
        const float paint = 0.0035f;            // meters above the skin, or the two would flicker through each other
        mesh.AddSurface(columns, rows: 2,
            (u, v) =>
            {
                float along = u * 2 - 1;
                float height = float.Lerp(upper(along), lower(along), v);
                return OnFace(new(middle + along * halfWidth, height), paint, expression);
            },
            (_, _, _) => color);
    }

    /// <summary>
    /// Open it is an upright oval. Shut it is an arch. Both have an upper and a lower edge, so on the way from one to
    /// the other only two lines move.
    /// </summary>
    static void AddEye(MeshBuilder mesh, Expression expression, int side)
    {
        float shut = expression.EyesClosed;
        float height = EyePlace.Y + 0.055f * expression.EyesUp * (1 - shut);
        float halfWidth = float.Lerp(0.074f, 0.125f, shut);

        static float Oval(float along) => 0.100f * MathF.Sqrt(MathF.Max(1 - along * along, 0));
        static float Arch(float along) => 0.075f * (1 - along * along) - 0.030f;
        static float Brush(float along) => 0.021f * MathF.Sqrt(MathF.Max(1 - 0.8f * along * along, 0));

        AddStroke(mesh, expression, side * EyePlace.X, halfWidth, columns: 10,
            upper: x => height + float.Lerp(Oval(x), Arch(x) + Brush(x), shut),
            lower: x => height + float.Lerp(-Oval(x), Arch(x) - Brush(x), shut),
            EyeColor);

        // One white dot, on the same side in both eyes because there is only one sky. Without it nobody is at home.
        float glint = 0.0048f * MathF.Max(1 - shut * 1.6f, 0.02f);
        mesh.Ball(OnFace(new(side * EyePlace.X - 0.024f, height + 0.040f), 0.0035f, expression),
            new(glint, glint, glint * 0.5f), detail: 1, Vector3.One);
    }

    static void AddBrow(MeshBuilder mesh, PersonLook look, Expression expression, int side)
    {
        float height = 0.285f + 0.030f * expression.Smile + 0.030f * MathF.Max(expression.EyesUp, 0);
        float Arch(float along) => height + 0.030f * (1 - along * along);
        AddStroke(mesh, expression, side * (EyePlace.X + 0.02f), halfWidth: 0.115f, columns: 6,
            upper: x => Arch(x) + 0.016f, lower: x => Arch(x) - 0.012f, look.Hair * 0.86f);
    }

    /// <summary>A closed mouth that is thick in the middle and ends in two points, a little further up.</summary>
    static void AddMouth(MeshBuilder mesh, Expression expression)
    {
        float halfWidth = MouthHalfWidth * (0.72f + 0.28f * expression.Smile);
        float corners = 0.075f + 0.075f * expression.Smile;
        float Line(float along) => MouthHeight - 0.045f * expression.Smile + corners * along * along;
        static float Thick(float along) => 0.024f * (1 - 0.75f * along * along);
        AddStroke(mesh, expression, middle: 0, halfWidth, columns: 14,
            upper: x => Line(x) + Thick(x), lower: x => Line(x) - Thick(x), MouthColor);
    }
}
