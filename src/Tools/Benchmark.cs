using System.Diagnostics;
using System.Text;
using Birds3D.Engine;
using Birds3D.Scenes;
using Birds3D.Shell;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Tools;

/// <summary>
/// Measures frame time with a large flock, both early in the scene and during the slowest sampled cameo
/// interval.
/// </summary>
sealed class Benchmark(Renderer renderer, int width, int height, LocalTime time)
{
    const float TimeStep = 1 / 60f;
    const float StartTime = 14;             // seconds into the scene
    const int FrameCount = 150;
    const int Seed = 5;

    // Sample a few frames per interval, then replay the slowest intervals with the same seed
    // at full frame density to reduce the effect of scheduling noise.
    const int FramesPerStretch = 30;        // half a second
    const int FramesPerLook = 3;
    const int Finalists = 6;
    const float LongestWait = 180;          // seconds until a cameo has to come
    const float LongestCameo = 120;         // seconds; no tool should wait forever for a guest that will not leave

    /// <summary>Half a second of a cameo: when it starts, and what a frame costs.</summary>
    readonly record struct Stretch(float Start, double PerFrame);

    public static void Run(string file, Switches switches)
    {
        var (width, height) = switches.Size("--size", 2560, 1440);
        var scenes = Scene.Select(switches.Text("--scene"));
        var report = new StringBuilder();

        RaylibWindow.Open(width, height, "bench", ConfigFlags.HiddenWindow | ConfigFlags.Msaa4xHint);
        using (var renderer = new Renderer())
        {
            var benchmark = new Benchmark(renderer, width, height, ClockSwitches.FixedTime(switches));
            foreach (var scene in scenes)
                report.AppendLine($"{benchmark.MeasureEarly(scene)}; {benchmark.MeasureCameo(scene)}");
        }
        Raylib.CloseWindow();
        File.WriteAllText(file, report.ToString());
    }

    /// <param name="surprises">0 for a scene without its cameo, 3 for one that is sure to have it.</param>
    SceneRun Prepare(Scene scene, int surprises) =>
        new(scene, new Settings { FlockSize = 2, Surprises = surprises, Airplane = false }, Seed,
            cameoAfter: surprises > 0 ? 0 : null, time);

    string MeasureEarly(Scene scene)
    {
        using var run = Prepare(scene, surprises: 0);
        while (run.Time < StartTime)
            run.Update(TimeStep);

        // The first frame also uploads the scene.
        var clock = Stopwatch.StartNew();
        DrawNextFrame(run);
        WaitForGraphicsCard();
        double firstFrame = clock.Elapsed.TotalMilliseconds;

        double perFrame = MeasureFrames(run, FrameCount);
        return $"{scene.Id,-20} {width}x{height}  {perFrame:0.00} ms/frame, first frame {firstFrame:0} ms, "
            + $"{run.Flock.Birds.Count} birds, {renderer.FlockDraws} flock draws in the last camera pass";
    }

    string MeasureCameo(Scene scene)
    {
        if (scene.Cameos.Count == 0) return "no cameo";
        var stretches = LookThroughCameo(scene);
        if (stretches.Count == 0) return "cameo did not start within the timeout";
        var finalists = stretches.OrderByDescending(stretch => stretch.PerFrame).Take(Finalists);
        var slowest = MeasureAgain(scene, finalists).MaxBy(stretch => stretch.PerFrame);
        return $"slowest cameo interval (0.5 s) {slowest.PerFrame:0.00} ms/frame at {slowest.Start:0.0} s";
    }

    /// <summary>Sample frame times in half-second intervals during the cameo.</summary>
    List<Stretch> LookThroughCameo(Scene scene)
    {
        using var run = Prepare(scene, surprises: 3);
        while (!run.IsCameoRunning && run.Time < LongestWait)
            run.Update(TimeStep);

        var stretches = new List<Stretch>();
        float latestEnd = run.Time + LongestCameo;
        while (run.IsCameoRunning && run.Time < latestEnd)
        {
            float start = run.Time;
            stretches.Add(new Stretch(start, MeasureFrames(run, FramesPerLook)));
            while (run.Time < start + FramesPerStretch * TimeStep)
                run.Update(TimeStep);
        }
        return stretches;
    }

    /// <summary>Plays the cameo once more, and stops for a proper measurement at the given stretches.</summary>
    List<Stretch> MeasureAgain(Scene scene, IEnumerable<Stretch> finalists)
    {
        using var run = Prepare(scene, surprises: 3);
        var measured = new List<Stretch>();
        foreach (float start in finalists.Select(stretch => stretch.Start).Order())
        {
            while (run.Time < start)
                run.Update(TimeStep);
            measured.Add(new Stretch(run.Time, MeasureFrames(run, FramesPerStretch)));
        }
        return measured;
    }

    /// <summary>
    /// Mean frame time in milliseconds, excluding a warm-up frame and synchronization overhead.
    /// </summary>
    double MeasureFrames(SceneRun run, int count)
    {
        DrawNextFrame(run);
        WaitForGraphicsCard();

        // Measure synchronization overhead with an empty queue.
        var clock = Stopwatch.StartNew();
        WaitForGraphicsCard();
        double waiting = clock.Elapsed.TotalMilliseconds;

        clock.Restart();
        for (int i = 0; i < count; i++)
            DrawNextFrame(run);
        WaitForGraphicsCard();
        return (clock.Elapsed.TotalMilliseconds - waiting) / count;
    }

    void DrawNextFrame(SceneRun run)
    {
        run.Update(TimeStep);
        Raylib.BeginDrawing();
        run.Draw(renderer, width, height);
        Raylib.EndDrawing();
    }

    /// <summary>
    /// Read one pixel to wait for queued GPU work without the overhead of a full framebuffer transfer.
    /// </summary>
    static unsafe void WaitForGraphicsCard() => Raylib.MemFree(Rlgl.ReadScreenPixels(1, 1));
}
