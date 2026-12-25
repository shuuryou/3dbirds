using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// A horse chestnut in May: a green mountain with hundreds of white candles on it, all of them upright, whichever way
/// their branch is pointing. For the leaves see <see cref="Blossom"/>, which works for green as well as for pink, and
/// for the candles <see cref="ChestnutFlower"/>.
/// </summary>
public static class HorseChestnut
{
    static readonly Vector3 Bark = Hex(0x5E5148);

    /// <summary>From the sunny side to the shade.</summary>
    static readonly Vector3[] Leaves =
        [Hex(0x86A848), Hex(0x6C963E), Hex(0x578437), Hex(0x457231), Hex(0x355B2A)];

    /// <param name="spread">Half the width of the crown, as a share of the height.</param>
    /// <param name="tufts">Leaves of the whole crown, 2 triangles each.</param>
    /// <param name="candles">Places to try for a flower. Most of them turn out to be in the shade or among the leaves.
    /// </param>
    public static void Add(Stage stage, Vector3 at, float height, float spread, int tufts, int candles,
        List<Perch>? perches)
    {
        const int heaps = 17;
        var mesh = stage.Solid;
        var fork = at + new Vector3(0, height * 0.30f, 0);
        mesh.Hose([at - new Vector3(0, 0.5f, 0), at + new Vector3(0, height * 0.05f, 0), Vector3.Lerp(at, fork, 0.5f),
            fork], [height * 0.066f, height * 0.043f, height * 0.036f, height * 0.040f], sides: 10, Bark);

        var crown = at + new Vector3(0, height * 0.62f, 0);
        var crownRadii = new Vector3(spread, 0.36f, spread * 0.9f) * height;
        float leafSize = height * 1.30f / MathF.Sqrt(tufts);
        float turn = stage.Between(0, MathF.Tau);
        var buds = new List<Bud>();
        var crownHeaps = new List<Heap>();
        for (int i = 0; i < heaps; i++)
        {
            // From the bottom of the crown to its top, each heap a golden angle further round.
            float up = i / (heaps - 1f) * 1.75f - 0.80f;
            var direction = OnCircle(turn + i * 2.4f, MathF.Sqrt(MathF.Max(1 - up * up, 0)), up);
            var center = crown + direction * crownRadii * 0.66f;
            var radii = new Vector3(0.46f, 0.50f, 0.46f) * crownRadii * stage.Between(0.9f, 1.15f);

            var elbow = Vector3.Lerp(fork, center, 0.5f) + new Vector3(0, -height * 0.02f, 0);
            mesh.Hose([fork - new Vector3(0, height * 0.03f, 0), elbow, center],
                [height * 0.020f, height * 0.013f, height * 0.006f], sides: 6, Bark);
            var heap = new Heap(center, radii);
            crownHeaps.Add(heap);
            AddLeaves(stage, heap, crown, tufts / heaps, leafSize);
            SetBuds(stage, heap, crown, candles / heaps, height, buds);
            if (perches != null) AddPerches(stage, heap, crown, perches);
        }
        LightCandles(mesh, crown, crownHeaps, buds);
        stage.Obstacles.Add(new Obstacle(crown, crownRadii * 0.95f));
    }

    /// <summary>A ball of leaves, one of many in the crown.</summary>
    readonly record struct Heap(Vector3 Center, Vector3 Radii)
    {
        /// <summary>0 in the middle, 1 at the outermost leaves.</summary>
        public float FromMiddle(Vector3 place) => ((place - Center) / Radii).Length();
    }

    /// <summary>A place where a candle could stand.</summary>
    /// <param name="Tall">In meters.</param>
    /// <param name="Blush">How pink it is, 0..1.</param>
    readonly record struct Bud(Vector3 Root, float Tall, float Blush);

    /// <summary>A dark ball that nobody can see through, and the leaves around it.</summary>
    static void AddLeaves(Stage stage, Heap heap, Vector3 crown, int tufts, float leafSize)
    {
        stage.Solid.Blob(heap.Center, heap.Radii * 0.64f, detail: 2, lumpiness: 0.24f, stage.Rng.Next(),
            direction => Mix(Leaves[4] * 0.70f, Leaves[3] * 0.80f, 0.5f + 0.5f * direction.Y));
        // The lowest heaps are flatter below, or their last leaves would hang in the air around the trunk.
        bool isLow = heap.Center.Y < crown.Y - heap.Radii.Y * 0.5f;
        var cloud = isLow ? heap.Radii * new Vector3(1, 0.78f, 1) : heap.Radii;
        Blossom.AddCloud(stage, heap.Center, cloud, tufts, leafSize, crown, depth: 0.42f, Leaves);
    }

    static void SetBuds(Stage stage, Heap heap, Vector3 crown, int count, float height, List<Bud> buds)
    {
        for (int i = 0; i < count; i++)
        {
            var direction = Vector3.Normalize(
                new Vector3(stage.Between(-1, 1), stage.Between(-0.15f, 1), stage.Between(-0.1f, 1)));
            var root = heap.Center + direction * heap.Radii * 0.92f;
            // Only where the light comes: a candle inside the crown would be a waste.
            if (Vector3.Dot(direction, root - crown) < 0) continue;
            float tall = height * stage.Between(0.036f, 0.050f);
            buds.Add(new Bud(root, tall, Blush: stage.Rng.NextSingle() * 0.4f));
        }
    }

    /// <summary>
    /// Only now that all heaps are known can one see which places are on the outside of the crown. And every candle
    /// keeps a little distance from the others.
    /// </summary>
    static void LightCandles(MeshBuilder mesh, Vector3 crown, List<Heap> heaps, List<Bud> buds)
    {
        const float outermost = 0.90f;
        const float distance = 0.72f;       // meters from one candle to the next
        var lit = new List<Vector3>();
        foreach (var bud in buds)
        {
            if (heaps.Any(heap => heap.FromMiddle(bud.Root) < outermost)) continue;
            if (lit.Any(other => Vector3.Distance(other, bud.Root) < distance)) continue;
            lit.Add(bud.Root);
            var outward = Vector3.Normalize(bud.Root - crown);
            ChestnutFlower.Add(mesh, bud.Root, outward, bud.Tall, bud.Blush, Leaves[lit.Count % 3]);
        }
    }

    /// <summary>
    /// On branches that stick out of the leaves, and the bird sits across the branch: then there is room for a long
    /// tail.
    /// </summary>
    static void AddPerches(Stage stage, Heap heap, Vector3 crown, List<Perch> perches)
    {
        for (int i = 0; i < 4; i++)
        {
            var direction = Vector3.Normalize(
                new Vector3(stage.Between(-1, 1), stage.Between(-0.35f, 0.75f), stage.Between(0.25f, 1)));
            var seat = heap.Center + direction * heap.Radii * 1.10f;
            if (Vector3.Dot(direction, Vector3.Normalize(seat - crown)) < 0.35f) continue;
            AddBranch(stage.Solid, heap, seat, direction, Leaves[1 + i % 2]);
            var across = Vector3.Normalize(new Vector3(-direction.Z, 0, direction.X)) * (stage.Rng.Next(2) * 2 - 1);
            perches.Add(new Perch(seat + new Vector3(0, 0.03f, 0), direction, Facing: across));
        }
    }

    /// <summary>From deep inside the heap, sagging a little, past the seat to a tip with leaves.</summary>
    static void AddBranch(MeshBuilder mesh, Heap heap, Vector3 seat, Vector3 direction, Vector3 leaf)
    {
        var start = Vector3.Lerp(heap.Center, seat, 0.35f);
        var bend = Vector3.Lerp(start, seat, 0.55f) - new Vector3(0, 0.10f, 0);
        var tip = seat + direction * 0.38f + new Vector3(0, 0.10f, 0);
        mesh.Hose([start, bend, seat, tip], [0.075f, 0.050f, 0.030f, 0.012f], sides: 5, Bark);

        // Leaves at the tip and up to a little before the seat, but none where the bird sits.
        var sideways = Vector3.Normalize(new Vector3(-direction.Z, 0, direction.X));
        var facing = Vector3.Normalize(direction * 0.6f + Vector3.UnitY);
        mesh.Sway = 0.3f;
        ChestnutFlower.AddLeaf(mesh, tip, facing, 0.30f, leaf);
        foreach (float share in new[] { 0, 0.45f })
        {
            var fork = Vector3.Lerp(bend, seat, share);
            foreach (int side in new[] { -1, 1 })
            {
                var end = fork + sideways * side * 0.24f + new Vector3(0, 0.06f, 0);
                mesh.Tube(fork, end, 0.016f, 0.010f, 4, Bark, caps: false);
                ChestnutFlower.AddLeaf(mesh, end, facing, 0.36f - 0.2f * share, leaf);
            }
        }
        mesh.Sway = 0;
    }
}
