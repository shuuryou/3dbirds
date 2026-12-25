using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// Every room of an old London house had a fire, every fire a flue of its own, and every flue ends in a clay pot. The
/// sweeps and builders of a hundred years chose the pots, never two of them the same one, so a roof looks like an
/// orchestra that is about to tune. Works inside <see cref="MeshBuilder.At(Vector3, float, float, Action)"/>.
/// </summary>
public static class ChimneyStack
{
    const float PotGap = 0.43f;             // meters from one pot to the next
    const float Depth = 0.85f;

    static readonly Vector3[] Clays = [Hex(0xB5633F), Hex(0xC98A5C), Hex(0xA65436), Hex(0xD2AE80), Hex(0xBF7248)];
    static readonly Vector3 Cap = Hex(0xA39A8B);
    static readonly Vector3 Soot = Hex(0x15110F);
    static readonly Vector3 Zinc = Hex(0x8E979C);

    enum Pot { Plain, Tall, Crowned, Squat, Cowled }

    /// <param name="foot">Where the brickwork begins; hide it inside the roof.</param>
    /// <param name="height">Up to the capstone, in meters.</param>
    /// <param name="smoking">The pot with a fire below it, counted from the left; -1 for none.</param>
    public static void Add(Stage stage, Vector3 foot, int pots, float height, Vector3 brick, Vector3 mortar,
        List<Perch>? perches, int smoking = -1)
    {
        var mesh = stage.Solid;
        float width = pots * PotGap + 0.25f;
        Brickwork.AddBlock(stage, foot, new(width, height, Depth), brick, sides: true, mortar);
        // Two courses that stick out, and a slab on top of them: it throws the rain clear of the wall.
        Brickwork.AddBlock(stage, foot + new Vector3(0, height - 0.52f, 0), new(width + 0.14f, 0.17f, Depth + 0.14f),
            brick * 1.05f, sides: true, mortar);
        Brickwork.AddBlock(stage, foot + new Vector3(0, height - 0.34f, 0), new(width + 0.28f, 0.17f, Depth + 0.28f),
            brick * 0.95f, sides: true, mortar);
        mesh.Box(foot + new Vector3(0, height - 0.10f, 0), new(width + 0.18f, 0.16f, Depth + 0.18f), Cap);

        for (int i = 0; i < pots; i++)
        {
            var place = foot + new Vector3((i - (pots - 1) / 2f) * PotGap, height - 0.03f, 0);
            var kind = (Pot)stage.Rng.Next(5);
            var rim = AddPot(stage, place, kind);
            if (i == smoking) stage.Smoke.Add(new SmokeSource(mesh.ToWorld(rim), 0.8f, new(0.7f, 0.25f, -0.2f)));
            else if (kind != Pot.Cowled) perches?.Add(OnRim(stage, mesh.ToWorld(rim), radius: 0.17f));
        }
        var middle = mesh.ToWorld(foot + new Vector3(0, height * 0.6f, 0));
        stage.Obstacles.Add(new Obstacle(middle, new(width / 2 + 0.2f, height * 0.6f, width / 2 + 0.2f)));
    }

    /// <summary>
    /// A bird with a long tail stands on the far edge and looks across the hole, or its tail would go down the chimney.
    /// </summary>
    static Perch OnRim(Stage stage, Vector3 rim, float radius)
    {
        float angle = stage.Between(0.05f, 0.95f) * MathF.PI;       // anywhere from right through us to left
        var facing = OnCircle(angle, 1);
        return new Perch(rim - facing * radius + new Vector3(0, 0.01f, 0), Vector3.UnitY, facing);
    }

    /// <summary>Answers where the middle of its rim is, seen from the house.</summary>
    static Vector3 AddPot(Stage stage, Vector3 foot, Pot kind)
    {
        var mesh = stage.Solid;
        var clay = Clays[stage.Rng.Next(Clays.Length)].Jitter(stage.Rng, 0.10f);
        float tall = kind switch
        {
            Pot.Tall => 1.05f,
            Pot.Squat => 0.42f,
            _ => 0.72f,
        } * stage.Between(0.92f, 1.10f);
        Vector3 Up(float meters) => foot + new Vector3(0, meters, 0);

        mesh.Tube(foot, Up(tall), 0.185f, 0.145f, 10, clay, caps: false);
        mesh.Tube(Up(tall - 0.10f), Up(tall), 0.185f, 0.185f, 10, clay * 1.08f);
        mesh.Tube(Up(tall), Up(tall + 0.006f), 0.125f, 0.125f, 10, Soot);
        if (kind == Pot.Tall)
            mesh.Tube(Up(tall * 0.48f), Up(tall * 0.48f + 0.07f), 0.195f, 0.195f, 10, clay * 1.08f);
        if (kind == Pot.Crowned)
        {
            for (int i = 0; i < 8; i++)
            {
                var root = Up(tall) + OnCircle((i + 0.5f) * MathF.Tau / 8, 0.16f);
                mesh.Tube(root, root + new Vector3(0, 0.13f, 0), 0.05f, 0.008f, 4, clay, caps: false);
            }
        }
        if (kind == Pot.Cowled)
        {
            // A little tin hat on three legs, against the rain and the pigeons.
            for (int i = 0; i < 3; i++)
            {
                var root = Up(tall) + OnCircle(i * MathF.Tau / 3, 0.13f);
                mesh.Tube(root, root + new Vector3(0, 0.22f, 0), 0.015f, 0.015f, 3, Zinc, caps: false);
            }
            mesh.Tube(Up(tall + 0.20f), Up(tall + 0.40f), 0.25f, 0.02f, 10, Zinc);
        }
        return Up(tall);
    }
}
