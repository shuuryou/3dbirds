using System.Numerics;
using Birds3D.Engine;
using Birds3D.Species;
using Birds3D.Species.Families;
using static Birds3D.Engine.Paint;

namespace Birds3D.Scenes.London;

/// <summary>
/// The garden with ambitions: a yew hedge, clipped for thirty years into the shape of a pigeon. It costs hardly any
/// code, because there is a pigeon already. A mesh is only a list of corners, and nobody says that they have to become
/// feathers: take the corners of the bird, make them four times as large, push them about a little, and paint them
/// green.
/// </summary>
static class Topiary
{
    const float Size = 2.5f;                // body length in meters; the model for it measures a quarter of that

    static readonly Vector3 Yew = Hex(0x4C7A3A);

    public static void Add(Stage stage, Vector3 foot, float yaw)
    {
        var mesh = stage.Solid;
        var bird = BirdModel.Build(Pigeons.FeralPigeon);
        float feet = bird.Rig.LegDrop * Size;
        const float hedge = 0.75f;
        mesh.Blob(foot + new Vector3(0, hedge * 0.45f, 0), new(1.05f, hedge * 0.72f, 0.85f), detail: 3,
            lumpiness: 0.07f, seed: 5,
            direction => (Yew * (0.8f + 0.25f * direction.Y)).Jitter(stage.Rng, 0.10f));

        mesh.At(foot + new Vector3(0, hedge + feet, 0), yaw, Size, () =>
        {
            var corners = bird.FarMesh.Positions;       // of the standing bird; its flying pose is in another slot
            for (int i = 0; i < corners.Count; i += 3)
            {
                var shade = Yew.Jitter(stage.Rng, 0.16f);
                mesh.Tri(Ruffle(corners[i]), Ruffle(corners[i + 1]), Ruffle(corners[i + 2]), shade);
            }
        });
    }

    /// <summary>
    /// Leaves do not lie as flat as feathers. The same corner must always move the same way, or the hedge would tear.
    /// </summary>
    static Vector3 Ruffle(Vector3 corner)
    {
        const float strength = 0.028f;
        float Wave(float a, float b) => MathF.Sin(a * 31 + b * 17) * MathF.Cos(b * 29 - a * 11);
        return corner + new Vector3(Wave(corner.Y, corner.Z), Wave(corner.Z, corner.X), Wave(corner.X, corner.Y))
            * strength;
    }
}
