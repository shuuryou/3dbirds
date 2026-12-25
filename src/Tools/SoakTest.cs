using System.Diagnostics;
using System.Text;
using Birds3D.Engine;
using Birds3D.Shell;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Tools;

/// <summary>Cycle through scenes rapidly and sample memory usage to detect leaks.</summary>
static class SoakTest
{
    const double DurationSeconds = 45;
    const float TimeStep = 1 / 25f;         // accelerate simulation during the test

    public static void Run(string file, int seed, Switches switches)
    {
        var (width, height) = switches.Size("--size", 320, 180);
        RaylibWindow.Open(width, height, "soak", ConfigFlags.HiddenWindow | ConfigFlags.Msaa4xHint);

        var report = new StringBuilder();
        report.AppendLine($"{width}x{height}, seed {seed}, 4x MSAA requested");
        var privateMiB = new List<double>();
        var residentMiB = new List<double>();
        var playbackFrames = new List<double>();
        double? blackSince = null;
        double nextSample = 0;
        int scenesShown = 0;
        var clock = Stopwatch.StartNew();
        // A day passes meanwhile, so that every hour gets its turn.
        double speed = TimeSpan.FromDays(1).TotalSeconds / DurationSeconds;
        var wholeDay = Clock.SetTo(LocalTime.OfPictures.Wall, LocalTime.ZoneOfPictures, speed);
        var settings = new Settings { MinutesPerScene = Settings.ShortestScene, Surprises = 3 };
        using (var show = new Show(settings, seed, wholeDay))
        {
            while (clock.Elapsed.TotalSeconds < DurationSeconds)
            {
                long start = Stopwatch.GetTimestamp();
                Raylib.BeginDrawing();
                show.Frame(TimeStep, width, height);
                Raylib.EndDrawing();
                double frameMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

                // Sample during playback as well as transitions. Forcing a collection here masks peaks.
                double seconds = clock.Elapsed.TotalSeconds;
                if (seconds >= nextSample || show.JustChanged)
                {
                    var memory = ProcessMemory.Read();
                    privateMiB.Add(memory.PrivateMiB);
                    residentMiB.Add(memory.ResidentMiB);
                    nextSample = seconds + 0.1;
                }
                if (show.Current is not { } current)
                {
                    blackSince ??= seconds - frameMs / 1000;
                    continue;
                }
                if (!show.JustChanged)
                {
                    playbackFrames.Add(frameMs);
                    continue;
                }
                if (scenesShown > 0 && blackSince is double startSeconds)
                    report.AppendLine($"Black interval: {(seconds - startSeconds) * 1000:F1} ms");
                blackSince = null;
                scenesShown++;
                report.AppendLine(Describe(show, current, seconds, privateMiB[^1]));
            }
        }
        report.AppendLine(scenesShown + " scenes shown");
        if (privateMiB.Count > 0)
        {
            report.AppendLine($"Private MiB: mean {privateMiB.Average():F1}, sampled peak {privateMiB.Max():F1}");
            report.AppendLine($"Working set MiB: mean {residentMiB.Average():F1}, sampled peak {residentMiB.Max():F1}");
        }
        if (playbackFrames.Count > 0)
        {
            playbackFrames.Sort();
            double p99 = playbackFrames[(int)Math.Ceiling(playbackFrames.Count * 0.99) - 1];
            report.AppendLine($"Playback: {playbackFrames.Count} frames, p99 {p99:F2} ms, " +
                $"max {playbackFrames[^1]:F2} ms");
        }
        File.WriteAllText(file, report.ToString());
        Raylib.CloseWindow();
    }

    static string Describe(Show show, SceneRun current, double seconds, double privateMiB)
    {
        string cameo = current.Cameo != null ? "yes" : "no";
        return $"{seconds,5:0.0}s  {current.Scene.Id,-16} cameo: {cameo,-3} "
            + $"previous cameo shown: {show.PreviousCameoShown}  private memory {privateMiB:F1} MiB";
    }
}
