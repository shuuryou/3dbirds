using System.Numerics;
using Birds3D.Engine;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Cameos;

/// <summary>
/// The head of a <see cref="Sloth"/>, around its own middle and looking along +Z: round, flat in front, with a fringe.
/// All lengths are in shares of the body, like those of the sloth itself.
/// </summary>
static class SlothHead
{
    static readonly Vector3 Face = Hex(0xE3D2AE);
    static readonly Vector3 Mask = Hex(0x4A372A);
    static readonly Vector3 Black = Hex(0x15110F);
    static readonly Vector3 Snout = new(0, -0.055f, 0.150f);
    static readonly Vector3 SnoutSize = new(0.125f, 0.080f, 0.090f);

    /// <param name="smile">See <see cref="Sloth.Smile"/>.</param>
    /// <param name="eyesOpen">See <see cref="Sloth.EyesOpen"/>.</param>
    public static void Add(MeshBuilder mesh, float smile, float eyesOpen)
    {
        mesh.AddLoft(
            [new(0, 0, -0.23f), new(0, 0.01f, -0.18f), new(0, 0.01f, -0.03f), new(0, 0, 0.10f), new(0, -0.01f, 0.165f),
                new(0, -0.01f, 0.19f)],
            [new(0.03f, 0.03f), new(0.165f, 0.16f), new(0.245f, 0.225f), new(0.215f, 0.195f), new(0.13f, 0.115f),
                new(0.02f, 0.02f)],
            sides: 20, Vector3.UnitX,
            (along, up) =>
            {
                bool isFace = along > 0.64f && up < 0.93f;
                bool isEdge = along is > 0.56f and <= 0.64f;
                float streaks = 0.5f + 0.5f * Noise(along * 20, up * 4);
                return isFace ? Face : isEdge ? Sloth.PaleFur : Mix(Sloth.DarkFur, Sloth.Fur, streaks);
            });
        AddFringe(mesh);
        AddMane(mesh);
        // The snout is only a small cushion.
        mesh.Ball(Snout, SnoutSize, detail: 2, Face * 1.04f);
        mesh.Ball(new(0, -0.022f, 0.243f), new(0.044f, 0.028f, 0.022f), detail: 1, Black);
        AddMouth(mesh, smile);
        foreach (int side in new[] { -1, 1 })
            AddEye(mesh, side, eyesOpen);
    }

    /// <summary>Hair that falls over the forehead, combed by nobody.</summary>
    static void AddFringe(MeshBuilder mesh)
    {
        const int strands = 26;
        for (int i = 0; i < strands; i++)
        {
            float around = (i + 0.5f) / strands * 2 - 1;                // -1 at one ear, 1 at the other
            float angle = around * 1.75f;
            var outward = new Vector3(MathF.Sin(angle), MathF.Cos(angle), 0);
            var root = outward * new Vector3(0.226f, 0.212f, 0) + new Vector3(0, 0, 0.085f);
            float reach = 0.92f + 0.2f * Noise(i * 1.3f, 2);
            var tip = outward * new Vector3(0.185f, 0.125f, 0) * reach + new Vector3(0, 0, 0.188f);
            var half = new Vector3(outward.Y, -outward.X, 0) * 0.024f;
            var normal = Vector3.Normalize(outward + new Vector3(0, 0, 0.8f));
            var color = Mix(Sloth.DarkFur, Sloth.Fur, Noise(i * 2.1f, 5));
            AddStrand(mesh, root - half, root + half, tip, normal, color);
        }
    }

    /// <summary>The rest of the hair: over the crown and down the back of its head.</summary>
    static void AddMane(MeshBuilder mesh)
    {
        const int strands = 90;
        for (int i = 0; i < strands; i++)
        {
            // Points spread evenly over a ball: equal steps along the axis, and a golden angle around it.
            float back = float.Lerp(-0.97f, 0.35f, (i + 0.5f) / strands);
            float angle = i * 2.4f;
            float wide = MathF.Sqrt(1 - back * back);
            var outward = new Vector3(wide * MathF.Cos(angle), wide * MathF.Sin(angle), back);
            var root = outward * new Vector3(0.236f, 0.217f, 0.215f);
            var hang = outward * 0.35f + new Vector3(0, -0.85f, -0.35f);
            var tip = root + hang * (0.09f + 0.07f * Noise(i * 0.9f, 7));
            var half = Vector3.Normalize(Vector3.Cross(outward, hang)) * 0.026f;
            var color = Mix(Sloth.DarkFur, Sloth.PaleFur, Noise(i * 1.9f, 3));
            AddStrand(mesh, root - half, root + half, tip, outward, color);
        }
    }

    /// <summary>MeshBuilder.Raw takes places in the world, so this turns them along with the head.</summary>
    static void AddStrand(MeshBuilder mesh, Vector3 left, Vector3 right, Vector3 tip, Vector3 normal, Vector3 color)
    {
        var direction = mesh.ToWorldNormal(normal);
        mesh.Raw(mesh.ToWorld(left), direction, color, default);
        mesh.Raw(mesh.ToWorld(right), direction, color, default);
        mesh.Raw(mesh.ToWorld(tip), direction, color, default);
    }

    /// <summary>A dark stripe that runs down past the eye makes it look a little sad; the mouth knows better.</summary>
    static void AddEye(MeshBuilder mesh, int side, float eyesOpen)
    {
        var place = new Vector3(side * 0.094f, 0.034f, 0.162f);
        var slant = Matrix4x4.CreateRotationZ(-side * 0.50f) * Matrix4x4.CreateRotationY(side * 0.45f)
            * Matrix4x4.CreateTranslation(place + new Vector3(side * 0.022f, -0.010f, -0.006f));
        mesh.At(slant, () => mesh.Ball(Vector3.Zero, new(0.080f, 0.043f, 0.026f), detail: 1, Mask));

        float open = MathF.Max(eyesOpen, 0.12f);
        float wide = 1 + 0.25f * MathF.Max(eyesOpen - 1, 0);
        mesh.Ball(place + new Vector3(0, 0, 0.018f), new(0.031f * wide, 0.032f * open, 0.017f), detail: 1, Black);
        // The sun in its eye. It goes when the lid comes down.
        float glint = 0.011f * SmoothStep(0.3f, 0.8f, open);
        mesh.Ball(place + new Vector3(0.009f, 0.011f * open, 0.034f), new(glint, glint, glint * 0.6f), detail: 0,
            Vector3.One);
    }

    /// <summary>One line over the snout. All expression is in how high its ends go.</summary>
    static void AddMouth(MeshBuilder mesh, float smile)
    {
        const int points = 7;
        var line = new Vector3[points];
        float halfWidth = float.Lerp(0.078f, 0.112f, smile);
        for (int i = 0; i < points; i++)
        {
            float across = i / (points - 1f) * 2 - 1;
            float x = across * halfWidth;
            float y = -0.086f + float.Lerp(0.014f, 0.062f, smile) * across * across - 0.012f * smile;
            // Which depth has the snout there? Solve the formula of an egg, x^2 + y^2 + z^2 = 1, for z.
            float left = 1 - MathF.Pow((x - Snout.X) / SnoutSize.X, 2) - MathF.Pow((y - Snout.Y) / SnoutSize.Y, 2);
            line[i] = new Vector3(x, y, Snout.Z + SnoutSize.Z * MathF.Sqrt(MathF.Max(left, 0.03f)) + 0.002f);
        }
        var radii = new Vector2[points];
        Array.Fill(radii, new Vector2(0.0075f));
        radii[0] = radii[^1] = new Vector2(0.004f);
        mesh.AddLoft(line, radii, sides: 5, Vector3.UnitZ, (_, _) => Mask * 0.7f);
    }
}
