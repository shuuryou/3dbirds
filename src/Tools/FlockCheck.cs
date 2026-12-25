using System.Diagnostics;
using System.Numerics;
using System.Text;
using Birds3D.Engine;
using Birds3D.Flocking;
using Birds3D.Scenes;
using Birds3D.Shell;
using Birds3D.Species;
using Birds3D.TimeOfDay;

namespace Birds3D.Tools;

/// <param name="Details">Who made which mistake and when; only shown if there is a problem.</param>
readonly record struct CheckResult(bool IsGood, string Line, IReadOnlyList<string> Details);

/// <summary>Checks model geometry and simulates flock behavior without a graphics context.</summary>
static class FlockCheck
{
    // In body lengths
    const float MostSinking = 0.02f;
    const float LongestBirdModel = 6;       // anything further out is a mistake in the numbers

    /// <summary>Writes the report, and returns true if there were no problems.</summary>
    public static bool Run(string file, Switches switches)
    {
        int minutes = switches.Integer("--minutes", fallback: 10);
        int seeds = switches.Integer("--seeds", fallback: 2);
        if (minutes < 1 || seeds < 1) throw new ArgumentException("--minutes and --seeds must be at least 1.");
        var scenes = Scene.Select(switches.Text("--scene"));
        var now = ClockSwitches.FixedTime(switches);
        bool realSizes = switches.Has("--real-sizes");

        var report = new StringBuilder();
        int problems = 0;
        var results = VertexLayoutCheck.Run()
            .Concat(Birds.All.Select(CheckModel))
            .Concat(PlaneCheck.Run(scenes))
            .Concat(CheckFlights(scenes, minutes, seeds, now, realSizes))
            .Concat(DisturbanceCheck.Run(scenes, seeds, now, realSizes));
        foreach (var (isGood, line, details) in results)
        {
            report.AppendLine((isGood ? "ok   " : "BAD  ") + line);
            if (isGood) continue;
            problems++;
            foreach (string detail in details)
                report.AppendLine("         " + detail);
        }
        report.AppendLine(problems == 0 ? "ALL GOOD" : problems + " PROBLEM(S)");
        File.WriteAllText(file, report.ToString());
        return problems == 0;
    }

    static CheckResult CheckModel(BirdSpecies species)
    {
        var model = BirdModel.For(species);
        var mesh = model.Mesh;
        // Both slots hold positions: one for each pose.
        bool isGood = mesh.Positions.Concat(mesh.Normals).All(IsReasonable);
        var errors = VertexLayoutCheck.CheckBird(model);
        float lowest = LowestPoint(species);
        // The soles must be exactly where the flock thinks they are, and nothing may stick into the ground.
        bool standsWell = MathF.Abs(lowest + model.Rig.LegDrop) < MostSinking;
        return new(isGood && standsWell && errors.Count == 0,
            $"{species.Name,-34} {mesh.VertexCount / 3,5} triangles, {model.FarMesh.VertexCount / 3,5} far away, "
            + $"lowest point {lowest + model.Rig.LegDrop,6:0.000} from the soles", errors);
    }

    /// <summary>
    /// Of the standing bird. A tail that is meant to hang past the feet does not count, nor do the wingtips that lie on
    /// it.
    /// </summary>
    static float LowestPoint(BirdSpecies species)
    {
        var shape = species.Shape;
        if (shape.TailHangs)
            species = species with { Shape = shape with { TailLength = 0, TailFork = 0, WingLength = 0 } };
        return BirdModel.Build(species).Mesh.Positions.Min(point => point.Y);
    }

    static bool IsReasonable(Vector3 point) => IsFinite(point) && point.Length() < LongestBirdModel;

    static bool IsFinite(Vector3 vector) => float.IsFinite(vector.X + vector.Y + vector.Z);

    /// <summary>
    /// Every scene with every flock size and seed. They are independent, so run them side by side, but leave the
    /// machine some room.
    /// </summary>
    static CheckResult[] CheckFlights(IReadOnlyList<Scene> scenes, int minutes, int seeds, LocalTime now,
        bool realSizes)
    {
        var jobs = (
            from scene in scenes
            from size in new[] { 0, 1, 2 }
            from seed in Enumerable.Range(1, seeds)
            select (scene, size, seed)).ToList();
        var results = new CheckResult[jobs.Count];
        var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
        Parallel.For(0, jobs.Count, options, i =>
        {
            var (scene, size, seed) = jobs[i];
            results[i] = CheckFlight(scene, size, seed, minutes, now, realSizes);
        });
        return results;
    }

    static CheckResult CheckFlight(Scene scene, int size, int seed, int minutes, LocalTime now, bool realSizes)
    {
        const int stepsPerMinute = 60 * 60;
        var settings = new Settings
        {
            FlockSize = size,
            MinutesPerScene = minutes,
            Surprises = 0,
            Airplane = false,
            RealSizes = realSizes,
        };
        var clock = Stopwatch.StartNew();
        using var run = new SceneRun(scene, settings, seed * 7919 + size, now: now);
        double buildTime = clock.Elapsed.TotalMilliseconds;

        var observer = new FlockObserver(run);
        int steps = checked(minutes * stepsPerMinute);
        clock.Restart();
        for (int i = 0; i < steps; i++)
        {
            run.Time = 1;           // keep the scene from ending
            run.Update(FlockObserver.TimeStep);
            observer.Observe();
        }
        double stepTime = clock.Elapsed.TotalMilliseconds / steps;

        var stage = run.Stage;
        int triangles = (stage.Solid.VertexCount + stage.Backdrop.VertexCount + stage.Skyline.VertexCount) / 3;
        string line = $"{scene.Id,-16} size {size} seed {seed}: {run.Flock.Birds.Count,3} birds, "
            + $"perches {stage.SideA.Count}/{stage.SideB.Count}, {observer.Summary()} | "
            + $"build {buildTime:0}ms, {triangles / 1000}k tris, sim {stepTime:0.000}ms/frame";
        return new(observer.IsGood(minutes), line, observer.Details);
    }
}
