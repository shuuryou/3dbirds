using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// An umbrella thorn. Everything that eats leaves ends at the height of a giraffe, so the tree puts all of them on top,
/// spread out flat to catch the sun. Against the light it is a black cut-out, and then only the outline counts: the
/// lace of small leaves along the edge does more for it than all the wood.
/// </summary>
public static class Acacia
{
    const float TurnPerLimb = 2.4f;         // radians; close to the golden angle, so they never line up
    const int SpraysPerTier = 46;

    static readonly Vector3 Bark = Hex(0x1E1614);
    static readonly Vector3 Leaves = Hex(0x211F15);

    /// <param name="lean">How far the crown stands to one side of the foot, as a share of the height.</param>
    /// <param name="limbs">Each carries a cushion of leaves; about 700 triangles apiece.</param>
    public static void Add(Stage stage, Vector3 at, float height, float lean, int limbs = 9)
    {
        var mesh = stage.Solid;
        var fork = at + new Vector3(lean * 0.55f, 0.36f, 0) * height;
        var knee = at + new Vector3(lean * 0.10f, 0.17f, 0.02f) * height;
        var foot = at - new Vector3(0, 0.3f, 0);
        mesh.Hose([foot, knee, fork], [height * 0.042f, height * 0.030f, height * 0.024f], 8, Bark);

        // A few heavy arms first, and only from their ends the thin ones that carry the leaves.
        var crown = at + new Vector3(lean, 0, 0) * height;
        var arms = new Vector3[4];
        for (int i = 0; i < arms.Length; i++)
        {
            float angle = i * MathF.Tau / arms.Length + stage.Between(-0.45f, 0.45f);
            float reach = height * stage.Between(0.17f, 0.27f);
            arms[i] = crown + OnCircle(angle, reach, height * stage.Between(0.58f, 0.70f));
            var bow = Vector3.Lerp(fork, arms[i], 0.5f) + OnCircle(angle, height * 0.05f);
            mesh.Hose([fork - new Vector3(0, height * 0.03f, 0), bow, arms[i]],
                [height * 0.021f, height * 0.016f, height * 0.011f], 6, Bark);
        }
        for (int i = 0; i < limbs; i++)
        {
            float outward = MathF.Sqrt((i + 0.4f) / limbs);                 // the square root spreads them evenly
            float angle = i * TurnPerLimb + stage.Between(-0.3f, 0.3f);
            // Highest in the middle, but only just: the crown of an umbrella thorn is all but level.
            float level = height * (0.93f - 0.13f * outward * outward + stage.Between(-0.025f, 0.025f));
            var tier = crown + OnCircle(angle, height * 0.58f * outward, level);

            var arm = arms.MinBy(end => Vector3.Distance(end, tier));
            var elbow = Vector3.Lerp(arm, tier, 0.5f) - new Vector3(0, height * 0.02f, 0);
            mesh.Hose([arm, elbow, tier], [height * 0.010f, height * 0.007f, height * 0.004f], 4, Bark);
            AddTier(stage, tier, new Vector3(0.21f, 0.035f, 0.19f) * height * stage.Between(0.8f, 1.15f));
        }
        stage.Obstacles.Add(new Obstacle(crown + new Vector3(0, height * 0.86f, 0),
            new Vector3(0.72f, 0.16f, 0.72f) * height));
    }

    /// <summary>A flat cushion, and around its rim small sprays of leaves that let the sky through.</summary>
    static void AddTier(Stage stage, Vector3 middle, Vector3 radii)
    {
        var mesh = stage.Solid;
        mesh.Sway = 0.3f;
        mesh.Blob(middle, radii, detail: 2, lumpiness: 0.22f, stage.Rng.Next(),
            direction => (Leaves * (0.85f + 0.25f * direction.Y)).Jitter(stage.Rng, 0.12f));
        for (int i = 0; i < SpraysPerTier; i++)
        {
            float angle = stage.Between(0, MathF.Tau);
            var direction = OnCircle(angle, 1);
            // Every spray grows out of the cushion, which is widest halfway up and closes toward the top.
            float outward = stage.Between(0.65f, 0.88f);
            float up = stage.Between(-0.4f, 0.65f);
            outward *= MathF.Sqrt(1 - up * up);
            var root = middle + (direction * outward + new Vector3(0, up, 0)) * radii;
            float length = radii.X * stage.Between(0.12f, 0.30f);
            var tip = root + direction * length + new Vector3(0, stage.Between(-0.1f, 0.5f) * length, 0);
            var width = new Vector3(stage.Between(-0.3f, 0.3f), 0.35f, stage.Between(-0.3f, 0.3f)) * length;
            mesh.Tri(root, tip, Vector3.Lerp(root, tip, 0.5f) + width, Leaves.Jitter(stage.Rng, 0.2f));
        }
        mesh.Sway = 0;
    }
}
