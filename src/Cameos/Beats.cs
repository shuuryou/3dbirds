using Birds3D.Engine;

namespace Birds3D.Cameos;

/// <summary>Lines that turn up in many a <see cref="Screenplay"/>.</summary>
static class Beats
{
    public static Beat Wait(float seconds) => dt => (seconds -= dt) <= 0;

    /// <summary>
    /// Takes a number from one value to another, and starts and stops so gently that you cannot say when.
    /// </summary>
    public static Beat Slide(float seconds, float from, float to, Action<float> set)
    {
        float elapsed = 0;
        return dt =>
        {
            elapsed += dt;
            set(float.Lerp(from, to, Mathematics.SmoothStep(0, seconds, elapsed)));
            return elapsed >= seconds;
        };
    }

    /// <summary>Several beats at the same time; over when the last of them is.</summary>
    public static Beat Together(params Beat[] beats)
    {
        var left = beats.ToList();
        return dt =>
        {
            left.RemoveAll(beat => beat(dt));
            return left.Count == 0;
        };
    }
}
