using System.Numerics;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenes;
using Birds3D.Shell;
using Birds3D.TimeOfDay;

namespace Birds3D.Tools;

/// <summary>Verify that each bird reclaims a distinct perch after repeated scares and scripted cameos.</summary>
static class DisturbanceCheck
{
    // Seconds
    const float LongestCalm = 60;           // before a flock should be sitting again
    const float LongestCrossing = 90;
    const float LongestFright = 1.5f;       // until the last bird is in the air
    const float LongestCameo = 90;
    const int Scares = 8;

    public static IEnumerable<CheckResult> Run(IReadOnlyList<Scene> scenes, int seeds, LocalTime now,
        bool realSizes)
    {
        foreach (var scene in scenes)
        {
            foreach (int seed in Enumerable.Range(1, seeds))
            {
                yield return CheckScares(scene, seed, now, realSizes);
                if (scene.Cameos.Count == 0) continue;
                // An even and an odd number of crossings: once with the flock on the left, once on the right.
                yield return CheckCameo(scene, seed, afterCrossings: 0, now, realSizes);
                yield return CheckCameo(scene, seed, afterCrossings: 1, now, realSizes);
            }
        }
    }

    static CheckResult CheckScares(Scene scene, int seed, LocalTime now, bool realSizes)
    {
        var settings = new Settings { FlockSize = 2, Surprises = 0, Airplane = false, RealSizes = realSizes };
        using var run = new SceneRun(scene, settings, seed * 104729, now: now);
        var observer = new FlockObserver(run);
        var rng = new Random(seed);
        float slowest = 0;
        int goodEndings = 0;
        for (int i = 0; i < Scares; i++)
        {
            bool isCalm = StepUntil(() => !run.Flock.Traveling, LongestCalm, run, observer) != null;
            Wait(1 + 5 * rng.NextSingle(), run, observer);
            // Every other time the fright comes when the flock was just leaving by itself.
            if (i % 2 == 1) StepUntil(() => run.Flock.Traveling, LongestCalm, run, observer);

            int side = run.Flock.Side;
            var victim = run.Flock.Birds[rng.Next(run.Flock.Birds.Count)];
            run.Flock.Scare(victim.Position + new Vector3(rng.NextSingle() * 4 - 2, 0, 1));
            // Whoever had already left for the other side is in the air as well.
            bool IsAnyoneLeft() => run.Flock.Birds.Any(bird => bird.Mode == BirdMode.Perched && bird.Side == side);
            slowest = MathF.Max(slowest, StepUntil(() => !IsAnyoneLeft(), LongestCalm, run, observer) ?? LongestCalm);

            bool hasLanded = StepUntil(() => !run.Flock.Traveling, LongestCrossing, run, observer) != null;
            if (isCalm && hasLanded && run.Flock.Side != side && observer.IsEveryoneHome()) goodEndings++;
        }
        bool isGood = goodEndings == Scares && slowest < LongestFright && observer.IsGood(minutes: 1);
        return new(isGood,
            $"{scene.Id,-16} seed {seed} scared {Scares} times: {goodEndings} good endings, all gone within "
            + $"{slowest:0.0}s, {observer.Summary()}", observer.Details);
    }

    static CheckResult CheckCameo(Scene scene, int seed, int afterCrossings, LocalTime now, bool realSizes)
    {
        var settings = new Settings { MinutesPerScene = 10, Airplane = false, RealSizes = realSizes };
        using var run = new SceneRun(scene, settings, seed * 15485863, cameoAfter: afterCrossings, now);
        var observer = new FlockObserver(run);
        float wait = StepUntil(() => run.IsCameoRunning, LongestCalm * 2, run, observer) ?? float.PositiveInfinity;
        float length = StepUntil(() => run.IsCameoDone, LongestCameo, run, observer) ?? float.PositiveInfinity;
        StepUntil(() => !run.Flock.Traveling, LongestCrossing, run, observer);

        bool isGood = float.IsFinite(wait + length) && observer.IsEveryoneHome() && observer.IsGood(minutes: 0);
        return new(isGood, $"{scene.Id,-16} seed {seed} {run.Cameo?.GetType().Name} after {afterCrossings} crossings: "
            + $"{length:0}s, {observer.Summary()}", observer.Details);
    }

    static void Wait(float seconds, SceneRun run, FlockObserver observer) =>
        StepUntil(() => false, seconds, run, observer);

    /// <summary>Returns how many seconds it took, or null if it did not happen in time.</summary>
    static float? StepUntil(Func<bool> condition, float longest, SceneRun run, FlockObserver observer)
    {
        for (float time = 0; time < longest; time += FlockObserver.TimeStep)
        {
            if (condition()) return time;
            run.Time = 1;           // keep the scene from ending
            run.Update(FlockObserver.TimeStep);
            observer.Observe();
        }
        return null;
    }
}
