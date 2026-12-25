using System.Numerics;

namespace Birds3D.Species;

/// <summary>
/// One moment of a walk, in body lengths: how far the head is ahead of its usual place (Nod), and for each foot how
/// far it is ahead and how high it is lifted. All zero is a bird that stands still.
/// </summary>
public readonly record struct Gait(float Nod, Vector2 LeftFoot, Vector2 RightFoot)
{
    /// <summary>How far one step takes the bird.</summary>
    public const float StepLength = 0.40f;

    const float Lift = 0.13f;
    const float StillShare = 0.65f;         // of each step, in which the head does not move

    /// <summary>
    /// Pigeons do not nod. They hold the head still in the air, to see sharply, while the body walks on beneath it,
    /// and then push it forward to where they are going. So from the body's point of view the head slides back
    /// exactly as fast as the bird walks, and then darts ahead. The feet do the same, in turns.
    /// </summary>
    /// <param name="steps">How many steps it has taken so far; 2.5 is in the middle of the third.</param>
    /// <param name="share">0 stands, 1 walks; in between it is starting or stopping.</param>
    /// <param name="stride">The length of its steps, where 1 is a <see cref="StepLength"/>.</param>
    /// <param name="running">
    /// 1 for a bird in such a hurry that it has no time to look: at a run even a pigeon keeps its head still.
    /// </param>
    public static Gait At(float steps, float share, float stride = 1, float running = 0)
    {
        float step = steps % 1;
        float reach = StepLength * stride * StillShare / 2 * (1 - running);
        float nod = step < StillShare
            ? float.Lerp(reach, -reach, step / StillShare)
            : float.Lerp(-reach, reach, (step - StillShare) / (1 - StillShare));
        return new Gait(nod * share, Foot(steps, share, stride), Foot(steps + 1, share, stride));
    }

    /// <summary>One step on the ground, sliding back under the body, and one through the air.</summary>
    static Vector2 Foot(float steps, float share, float stride)
    {
        float round = steps % 2;
        float ahead = round < 1 ? 0.5f - round : round - 1.5f;
        float lifted = round < 1 ? 0 : MathF.Sin((round - 1) * MathF.PI);
        return new Vector2(ahead * StepLength * stride, lifted * Lift) * share;
    }
}
