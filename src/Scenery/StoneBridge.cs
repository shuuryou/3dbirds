using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A small humped bridge of brick, trimmed with white stone, that takes the street over a side canal. It runs along X.
/// Two curves make it: a parabola for the street and half an ellipse for the opening. The wall is what lies between.
/// </summary>
public static class StoneBridge
{
    const float HalfWidth = 1.35f;          // meters
    const float ParapetHeight = 0.80f;
    const float ParapetThickness = 0.26f;
    const int Steps = 22;
    const int Courses = 7;

    static readonly Vector3 Brick = Hex(0xB06A50);
    static readonly Vector3 WhiteStone = Hex(0xE8E2D4);

    /// <param name="from">Middle of the street at the left end.</param>
    /// <param name="rise">Of the street in the middle, in meters.</param>
    /// <param name="waterLevel">Where the opening begins.</param>
    /// <returns>The top of the parapet on our side, for birds.</returns>
    public static PerchRow Add(Stage stage, Vector3 from, float length, float rise, float waterLevel)
    {
        const float abutment = 0.10f;       // the share at either end where it stands on the bank
        float Street(float t) => from.Y + rise * 4 * t * (1 - t);
        float Opening(float t)
        {
            float across = (t - 0.5f) / (0.5f - abutment);          // -1 to 1 between the banks
            float height = from.Y + rise - 0.42f - waterLevel;
            return waterLevel + height * MathF.Sqrt(MathF.Max(1 - across * across, 0));
        }

        var mesh = stage.Solid;
        for (int i = 0; i < Steps; i++)
        {
            float t = i / (float)Steps;
            float next = (i + 1f) / Steps;
            float x = from.X + t * length;
            float nextX = from.X + next * length;
            foreach (int side in new[] { -1, 1 })
            {
                float z = from.Z + side * HalfWidth;
                void Band(float low, float nextLow, float high, float nextHigh, float outward, Vector3 color) =>
                    mesh.Quad(new(x, low, z + side * outward), new(nextX, nextLow, z + side * outward),
                        new(nextX, nextHigh, z + side * outward), new(x, high, z + side * outward), color);

                for (int course = 0; course < Courses; course++)
                {
                    // Every layer of bricks follows the hump, as if the whole wall had been bent.
                    float Layer(float t, int number) =>
                        float.Lerp(Opening(t), Street(t) + ParapetHeight, number / (float)Courses);
                    Band(Layer(t, course), Layer(next, course), Layer(t, course + 1), Layer(next, course + 1), 0,
                        Brick.Jitter(stage.Rng, 0.13f));
                }
                // White stones around the opening, and a white line at the height of the street.
                Band(Opening(t), Opening(next), Opening(t) + 0.30f, Opening(next) + 0.30f, 0.05f,
                    WhiteStone.Jitter(stage.Rng, 0.06f));
                Band(Street(t) - 0.06f, Street(next) - 0.06f, Street(t) + 0.09f, Street(next) + 0.09f, 0.05f,
                    WhiteStone);
                float inside = z - side * ParapetThickness;
                mesh.Quad(new(x, Street(t), inside), new(nextX, Street(next), inside),
                    new(nextX, Street(next) + ParapetHeight, inside), new(x, Street(t) + ParapetHeight, inside),
                    Brick * 0.95f);
                AddCoping(mesh, x, nextX, Street(t) + ParapetHeight, Street(next) + ParapetHeight,
                    z - side * ParapetThickness / 2);
            }
            // The steps lie between the parapets. If they reached the outside of the wall, both would be at the same
            // depth there, and the graphics card would show now one and now the other, in streaks.
            mesh.Box(new((x + nextX) / 2, (Street(t) + Street(next)) / 2 - 0.05f, from.Z),
                new(nextX - x, 0.12f, HalfWidth * 2 - ParapetThickness),
                i % 2 == 0 ? WhiteStone * 0.92f : Hex(0x9C9A98));
            // The vault, as one sees it from the water.
            const float vault = HalfWidth + 0.05f;
            mesh.Quad(new(x, Opening(t), from.Z - vault), new(nextX, Opening(next), from.Z - vault),
                new(nextX, Opening(next), from.Z + vault), new(x, Opening(t), from.Z + vault), Brick * 0.75f);
        }
        float parapet = from.Z + HalfWidth - ParapetThickness / 2;
        var top = Enumerable.Range(0, Steps + 1).Select(i => i / (float)Steps)
            .Select(t => new Vector3(from.X + t * length, Street(t) + ParapetHeight + 0.10f, parapet));
        return new PerchRow(top, Vector3.UnitZ);
    }

    static void AddCoping(MeshBuilder mesh, float x, float nextX, float y, float nextY, float z)
    {
        const float half = ParapetThickness / 2 + 0.05f;
        var up = new Vector3(0, 0.10f, 0);
        Vector3 nearLeft = new(x, y, z + half), nearRight = new(nextX, nextY, z + half);
        Vector3 farLeft = new(x, y, z - half), farRight = new(nextX, nextY, z - half);
        mesh.Quad(nearLeft + up, nearRight + up, farRight + up, farLeft + up, WhiteStone);
        mesh.Quad(nearLeft, nearRight, nearRight + up, nearLeft + up, WhiteStone * 0.95f);
        mesh.Quad(farLeft, farRight, farRight + up, farLeft + up, WhiteStone * 0.95f);
    }
}
