using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A rowan in winter: a <see cref="BareTree"/> that has lost its leaves and kept its berries. They hang in flat bunches
/// from the ends of the twigs, each with a cap of snow. To a waxwing this is what a bakery is to us.
/// </summary>
public static class Rowan
{
    static readonly Vector3 Bark = Hex(0x5E524C);
    static readonly Vector3 Snow = Hex(0xEEF3FC);
    static readonly Vector3[] Reds = [Hex(0xD02418), Hex(0xE23A1C), Hex(0xB81A18)];

    /// <param name="bunches">How many bunches of berries; each is about 200 triangles.</param>
    public static void Add(Stage stage, Vector3 at, float height, int bunches, List<Perch> perches)
    {
        var branches = new List<Perch>();
        BareTree.Add(stage, at, height, Bark, branches, snow: 0.75f);
        // Wherever a bird could sit there is a branch, and that is also where berries can hang.
        foreach (var branch in branches.OrderBy(_ => stage.Rng.Next()).Take(bunches))
            HangBunch(stage, branch.Position);
        perches.AddRange(branches
            .Where(branch => branch.Outward.Z > -0.45f)
            .Select(branch => branch with { Sheds = true }));
        var crown = at + new Vector3(0, height * 0.6f, 0);
        stage.Obstacles.Add(new Obstacle(crown, new Vector3(0.30f, 0.38f, 0.30f) * height));
    }

    /// <summary>Berries in a slack umbrella: the further out, the lower.</summary>
    static void HangBunch(Stage stage, Vector3 branch)
    {
        const int berries = 13;
        var mesh = stage.Solid;
        var stalk = branch + new Vector3(stage.Between(-0.12f, 0.12f), -0.13f, stage.Between(0, 0.14f));
        mesh.Sway = 0.3f;
        mesh.Tube(branch, stalk, 0.012f, 0.012f, 3, Bark, caps: false);
        for (int i = 0; i < berries; i++)
        {
            // The golden angle spreads them evenly over a disc.
            float reach = 0.24f * MathF.Sqrt((i + 0.4f) / berries);
            var spot = stalk + OnCircle(i * 2.4f, reach, -0.03f - 1.6f * reach * reach - 0.05f * (i % 3));
            mesh.Glow = 0.10f;
            mesh.Ball(spot, new(0.062f), detail: 0, Reds[i % Reds.Length].Jitter(stage.Rng, 0.12f));
            mesh.Glow = 0;
        }
        mesh.Ball(stalk + new Vector3(0, 0.035f, 0), new(0.20f, 0.075f, 0.18f), detail: 1, Snow);
        mesh.Sway = 0;
    }
}
