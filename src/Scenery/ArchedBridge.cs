using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A vermilion footbridge that takes a jump over the water, from one block of stone to another. Everything on it
/// follows the same arch, a parabola, so there is one function for the arch, and planks, beams and railings only ask
/// it how high they are.
/// </summary>
public static class ArchedBridge
{
    const float HalfWidth = 1.05f;          // meters
    const float RailHeight = 0.95f;
    const int Bays = 8;                     // stretches of railing between two posts
    const int StepsPerBay = 4;

    static readonly Vector3 Vermilion = Hex(0xD2432A);
    static readonly Vector3 Planks = Hex(0xA8896A);
    static readonly Vector3 Bronze = Hex(0x4F6158);
    static readonly Vector3 Granite = Hex(0x9A978E);

    /// <param name="from">One end, at the height of the planks. It stands in the water, with the bank just behind it.
    /// </param>
    /// <param name="rise">How much higher it is in the middle than at the ends, in meters.</param>
    /// <returns>The top of the railing on our side, for birds.</returns>
    public static PerchRow Add(Stage stage, Vector3 from, Vector3 to, float rise)
    {
        var mesh = stage.Solid;
        var along = Vector3.Normalize((to - from) with { Y = 0 });
        var side = new Vector3(-along.Z, 0, along.X);
        if (side.Z < 0) side = -side;

        Vector3 Arch(float t) => Vector3.Lerp(from, to, t) + new Vector3(0, rise * 4 * t * (1 - t), 0);

        const int steps = Bays * StepsPerBay;
        for (int i = 0; i < steps; i++)
        {
            var start = Arch(i / (float)steps);
            var end = Arch((i + 1f) / steps);
            AddPlanks(stage, start, end, side);
            foreach (int hand in new[] { -1, 1 })
            {
                var edge = side * hand * HalfWidth;
                AddBeam(mesh, start + edge, end + edge, side * 0.09f, from: -0.42f, to: -0.02f);        // the main beam
                AddBeam(mesh, start + edge, end + edge, side * 0.04f, from: 0.18f, to: 0.27f);
                AddBeam(mesh, start + edge, end + edge, side * 0.04f, from: 0.52f, to: 0.60f);
                mesh.Tube(start + edge + Up(RailHeight), end + edge + Up(RailHeight), 0.065f, 0.065f, 6, Vermilion,
                    caps: false);
            }
        }
        for (int bay = 0; bay <= Bays; bay++)
        {
            foreach (int hand in new[] { -1, 1 })
                AddPost(mesh, Arch(bay / (float)Bays) + side * hand * HalfWidth, isTall: bay is 0 or Bays or Bays / 2);
        }
        foreach (float t in new[] { 0.30f, 0.70f })
            AddTrestle(mesh, Arch(t), side, stage.Water?.Level ?? from.Y);
        AddAbutment(stage, from, -along);
        AddAbutment(stage, to, along);

        var rail = Enumerable.Range(0, steps + 1)
            .Select(i => Arch(i / (float)steps) + side * HalfWidth + Up(RailHeight + 0.06f));
        return new PerchRow(rail, side);
    }

    /// <summary>
    /// What a bridge rests on: a block of masonry at the edge of the water, and behind it one long step down into the
    /// garden.
    /// </summary>
    /// <param name="ashore">Along the bridge, away from the water.</param>
    static void AddAbutment(Stage stage, Vector3 end, Vector3 ashore)
    {
        const float below = 1.6f;           // meters; far enough down to stand on the bed of any pond
        const float wide = HalfWidth * 2 + 0.44f;
        var mesh = stage.Solid;
        float yaw = MathF.Atan2(-ashore.Z, ashore.X) * 180 / MathF.PI;
        // Here X runs ashore, and the planks end at x = 0.
        mesh.At(end, yaw, scale: 1, () =>
        {
            mesh.Box(new(0.42f, -below / 2 - 0.10f, 0), new(1.16f, below, wide), Granite * 0.86f);
            mesh.Box(new(0.42f, -0.06f, 0), new(1.26f, 0.12f, wide + 0.10f), Granite * 1.08f);
            mesh.Box(new(1.58f, -below / 2 - 0.20f, 0), new(1.24f, below, wide - 0.30f), Granite);
        });
    }

    static Vector3 Up(float meters) => new(0, meters, 0);

    static void AddPlanks(Stage stage, Vector3 start, Vector3 end, Vector3 side)
    {
        const int planks = 2;
        for (int i = 0; i < planks; i++)
        {
            var near = Vector3.Lerp(start, end, (i + 0.04f) / planks);
            var far = Vector3.Lerp(start, end, (i + 0.96f) / planks);
            stage.Solid.Quad(near - side * HalfWidth, near + side * HalfWidth, far + side * HalfWidth,
                far - side * HalfWidth, Planks.Jitter(stage.Rng, 0.12f));
        }
    }

    /// <summary>A piece of timber along the arch, between two heights: four sides, no ends.</summary>
    static void AddBeam(MeshBuilder mesh, Vector3 start, Vector3 end, Vector3 halfThick, float from, float to)
    {
        Vector3[] near =
            [
                start - halfThick + Up(from), start + halfThick + Up(from),
                start + halfThick + Up(to), start - halfThick + Up(to),
            ];
        var way = end - start;
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            mesh.Quad(near[i], near[next], near[next] + way, near[i] + way, Vermilion);
        }
    }

    /// <summary>The tall ones wear a bronze onion, which keeps the rain out of the end of the wood.</summary>
    static void AddPost(MeshBuilder mesh, Vector3 at, bool isTall)
    {
        float top = isTall ? RailHeight + 0.28f : RailHeight;
        mesh.Tube(at - Up(0.35f), at + Up(top), 0.085f, 0.085f, 8, Vermilion * 0.96f);
        if (!isTall) return;
        mesh.Tube(at + Up(top), at + Up(top + 0.12f), 0.10f, 0.10f, 8, Bronze);
        mesh.Ball(at + Up(top + 0.20f), new(0.11f, 0.11f, 0.11f), detail: 1, Bronze * 1.2f);
        mesh.Tube(at + Up(top + 0.27f), at + Up(top + 0.42f), 0.05f, 0.005f, 6, Bronze, caps: false);
    }

    static void AddTrestle(MeshBuilder mesh, Vector3 deck, Vector3 side, float waterLevel)
    {
        const float underWater = 1;
        foreach (int hand in new[] { -1, 1 })
        {
            var top = deck + side * hand * HalfWidth * 0.8f - Up(0.1f);
            mesh.Tube(top with { Y = waterLevel - underWater }, top, 0.13f, 0.13f, 8, Vermilion * 0.9f);
        }
        var bar = deck - Up(0.55f);
        mesh.Tube(bar - side * HalfWidth * 1.25f, bar + side * HalfWidth * 1.25f, 0.10f, 0.10f, 6, Vermilion);
    }
}
