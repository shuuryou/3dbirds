using System.Numerics;
using Birds3D.Engine;

namespace Birds3D.Flocking;

/// <summary>
/// Follows the two feet of a bird over soft ground, for every bird in the same way: in a flock, in a parade, or on its
/// own. It only looks, so a bird does nothing else because of it. What the feet are like is up to the
/// <see cref="Species.Shape"/>.
/// </summary>
static class BirdTracks
{
    const float FootForward = 0.03f;        // body lengths, as in BirdLegs
    const float FootSideways = 0.40f;       // of half the width of the body
    const float PrintPerToe = 1.9f;         // the length of a whole print, with the hind toe, in toe lengths

    public static void Follow(Bird bird, Stage stage)
    {
        if (stage.Footprints is null) return;
        if (bird.Mode != BirdMode.Perched || bird.Perch.IsAfloat)
        {
            bird.Feet?.LiftAll();
            return;
        }
        var feet = bird.Feet ??= new Feet(count: 2);
        feet.StandAt(stage, bird.Position);
        var gait = bird.Gait;
        PutFoot(bird, stage, feet, foot: 0, side: 1, gait.LeftFoot);
        PutFoot(bird, stage, feet, foot: 1, side: -1, gait.RightFoot);
    }

    /// <param name="step">Ahead and up, in body lengths, see <see cref="Species.Gait"/>.</param>
    static void PutFoot(Bird bird, Stage stage, Feet feet, int foot, int side, Vector2 step)
    {
        var shape = bird.Species.Shape;
        var onBird = new Vector3(side * shape.HalfWidth * FootSideways, step.Y, FootForward + step.X) * bird.Size;
        var soles = bird.Position - new Vector3(0, bird.FootDrop, 0);
        var ahead = Vector3.Transform(Vector3.UnitZ, bird.Rotation);
        feet.Put(stage, foot, soles + Vector3.Transform(onBird, bird.Rotation), MathF.Atan2(ahead.X, ahead.Z),
            shape.FootPrint, shape.ToeLength * PrintPerToe * bird.Size);
    }
}
