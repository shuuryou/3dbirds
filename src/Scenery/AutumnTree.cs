using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A maple or a birch on the best day of its year, close enough to see that it has leaves. It is made of loose tufts
/// like the cherry trees, see <see cref="Blossom"/>. For trees further away <see cref="LeafTree"/> will do.
/// </summary>
public static class AutumnTree
{
    public static readonly Vector3[] MapleRed =
        [Hex(0xF08A2C), Hex(0xE8602A), Hex(0xD8401F), Hex(0xBC2A1E), Hex(0x8E1E1E)];
    public static readonly Vector3[] BirchGold =
        [Hex(0xF6D256), Hex(0xEFBE3C), Hex(0xE2A42E), Hex(0xC98A28), Hex(0x9C7A2A)];

    static readonly Vector3 GrayBark = Hex(0x5C5450);
    static readonly Vector3 WhiteBark = Hex(0xE2DDD2);

    /// <param name="tufts">Leaves of the whole crown; each costs 2 triangles.</param>
    /// <param name="colors">From the sunny side to the shade.</param>
    /// <param name="spread">Half the width of the crown, as a share of the height.</param>
    /// <param name="lean">How far the crown is off to the side, in meters. On a shore they lean over the water.</param>
    public static void Add(Stage stage, Vector3 at, float height, int tufts, Vector3[] colors, float spread = 0.34f,
        bool isBirch = false, Vector2 lean = default, List<Perch>? perches = null)
    {
        const int clouds = 13;
        var top = at + new Vector3(lean.X, height * 0.80f, lean.Y);
        var bark = isBirch ? WhiteBark : GrayBark;
        Vector3 OnTrunk(float up) => Vector3.Lerp(at, top, up) + new Vector3(0, 0, 0.15f * MathF.Sin(up * 5));
        AddTrunk(stage, OnTrunk, height, bark, isBirch);

        var crown = Vector3.Lerp(at, top, 0.78f);
        float size = height * 0.78f / MathF.Sqrt(tufts);        // fewer leaves are larger, so that the crown stays shut
        float turn = stage.Between(0, MathF.Tau);
        for (int i = 0; i < clouds; i++)
        {
            float up = i / (clouds - 1f);
            float width = spread * height * MathF.Sqrt(MathF.Max(1 - MathF.Pow(up * 1.5f - 0.5f, 2), 0));
            var fork = OnTrunk(0.42f + 0.50f * up);
            var center = fork + OnCircle(turn + i * 2.4f, width * 0.72f, height * 0.10f);
            stage.Solid.Tube(fork, center, height * 0.012f, height * 0.004f, 5, bark * 0.8f, caps: false);
            var radii = new Vector3(0.60f, 0.42f, 0.60f) * spread * height * stage.Between(0.75f, 1.1f);
            Blossom.AddCloud(stage, center, radii, tufts / clouds, size, crown, 0.35f + 0.35f * stage.Between(-1, 1),
                colors);
            perches?.Add(new Perch(center + new Vector3(0, radii.Y * 0.95f, 0), Vector3.UnitY) { Sheds = true });
        }
        stage.Obstacles.Add(new Obstacle(crown, new Vector3(spread * 1.1f, 0.38f, spread * 1.1f) * height));
    }

    static void AddTrunk(Stage stage, Func<float, Vector3> onTrunk, float height, Vector3 bark, bool isBirch)
    {
        const int pieces = 7;
        const int sides = 8;
        const float underground = 0.4f;     // meters; on a slope the trunk leaves no gap
        for (int i = 0; i < pieces; i++)
        {
            float from = i / (float)pieces;
            float to = (i + 1f) / pieces;
            float thick = height * 0.026f;
            var start = onTrunk(from);
            var end = onTrunk(to);
            float startRadius = thick * (1 - 0.8f * from);
            float endRadius = thick * (1 - 0.8f * to);
            // The root continues the line of the trunk, also where that leans.
            var root = Vector3.Normalize(end - start) * (i == 0 ? underground : 0);
            stage.Solid.Tube(start - root, end, startRadius, endRadius, sides, bark, caps: false);
            if (!isBirch) continue;
            for (int scar = 0; scar < 3; scar++)
            {
                float along = stage.Between(0, 1);
                float angle = stage.Between(0.2f, MathF.PI - 0.2f);
                BirchBark.AddScar(stage.Solid, start, end, startRadius, endRadius, sides, along, angle, height: 0.06f);
            }
        }
    }
}
