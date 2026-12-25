using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using static Birds3D.Engine.Mathematics;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenery;

/// <summary>
/// The house of a beaver: a heap of mud under a heap of sticks, with the front door under water. It looks like an
/// accident and lasts for thirty years.
/// </summary>
public static class BeaverLodge
{
    static readonly Vector3 Mud = Hex(0x4A3C30);
    static readonly Vector3 Weathered = Hex(0x8F8476);
    static readonly Vector3 Fresh = Hex(0xC9A878);          // where the bark has just been eaten

    /// <param name="at">Its middle, on the surface of the water.</param>
    /// <param name="radius">In meters; it is a little over half as high.</param>
    public static void Add(Stage stage, Vector3 at, float radius, int sticks, List<Perch>? perches)
    {
        var mesh = stage.Solid;
        var size = new Vector3(radius, radius * 0.56f, radius * 0.9f);
        mesh.Blob(at, size * 0.93f, detail: 2, lumpiness: 0.10f, stage.Rng.Next(), _ => Mud.Jitter(stage.Rng, 0.15f));
        for (int i = 0; i < sticks; i++)
        {
            float around = stage.Between(0, MathF.Tau);
            float up = MathF.Pow(stage.Rng.NextSingle(), 0.8f) * 0.98f;
            var direction = OnCircle(around, MathF.Sqrt(1 - up * up), up);
            var middle = at + direction * size * stage.Between(0.93f, 1.03f);
            // Lying on the slope: at a right angle to the way out, and mostly downhill.
            var downhill = Vector3.Normalize(new Vector3(direction.X * up, -MathF.Sqrt(1 - up * up) - 0.02f,
                direction.Z * up));
            var level = Vector3.Cross(direction, downhill);
            var along = Vector3.Normalize(downhill + level * stage.Between(-1.3f, 1.3f) + direction * 0.12f);
            float half = radius * stage.Between(0.14f, 0.36f);
            float thick = stage.Between(0.022f, 0.055f);
            var color = (stage.Rng.NextSingle() < 0.16f ? Fresh : Weathered).Jitter(stage.Rng, 0.22f);
            mesh.Tube(middle - along * half, middle + along * half, thick, thick * 0.7f, 5, color);
        }
        stage.Obstacles.Add(new Obstacle(at, size));
        if (perches == null) return;
        perches.Add(new Perch(at + new Vector3(0, size.Y * 1.05f, 0), Vector3.UnitY));
        for (int i = 0; i < 5; i++)
        {
            var direction = Vector3.Normalize(OnCircle(0.35f + i * 0.62f, 1, 1.05f));
            perches.Add(new Perch(at + direction * size * 1.05f, direction));
        }
    }

    /// <summary>What is left of a tree when a beaver has finished: a pencil.</summary>
    public static void AddStump(Stage stage, Vector3 at, float height, float radius)
    {
        var mesh = stage.Solid;
        var bark = at + new Vector3(0, height * 0.42f, 0);
        var bite = at + new Vector3(0, height * 0.66f, 0);
        mesh.Tube(at - new Vector3(0, 0.3f, 0), bark, radius * 1.35f, radius, 9, Weathered * 0.75f);
        mesh.Tube(bark, bite, radius, radius * 0.45f, 9, Fresh * 0.85f, caps: false);
        mesh.Tube(bite, at + new Vector3(0, height, 0), radius * 0.45f, radius * 0.06f, 9, Fresh, caps: false);
        for (int i = 0; i < 26; i++)            // and the shavings
        {
            var spot = at + OnCircle(stage.Between(0, MathF.Tau), radius * stage.Between(1.2f, 3.4f));
            spot = stage.OnGround(spot.X, spot.Z) + new Vector3(0, 0.02f, 0);
            var along = OnCircle(stage.Between(0, MathF.Tau), 0.07f, 0.02f);
            mesh.Tri(spot - along, spot + along, spot + new Vector3(along.Z, 0.02f, -along.X) * 0.6f, Fresh);
        }
    }
}
