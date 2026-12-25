using Birds3D.Cameos.Plane;
using Birds3D.Engine;
using Birds3D.Scenes;
using Birds3D.Shell;
using Raylib_cs;

namespace Birds3D.Tools;

/// <summary>Saves chosen moments of a scene as PNG (--shots), exactly reproducible for a given seed.</summary>
static class Screenshots
{
    const float TimeStep = 1 / 60f;

    public static void Run(string folder, Switches switches, int seed)
    {
        var (width, height) = switches.Size("--size", 1600, 900);
        float[] moments = [.. (switches.Numbers("--at") ?? [8]).Order()];
        // At this magnitude a float increment of 1/60 s rounds back to the same timestamp.
        if (moments.Any(t => t < 0 || t + TimeStep == t))
            throw new ArgumentException("--at requires non-negative times within the simulation clock range.");
        var scenes = Scene.Select(switches.Text("--scene"));

        int? cameoAfter = switches.Has("--cameo") ? switches.Integer("--after", fallback: 0) : null;

        Directory.CreateDirectory(folder);
        RaylibWindow.Open(width, height, "shots", ConfigFlags.HiddenWindow | ConfigFlags.Msaa4xHint);
        using (var renderer = new Renderer())
        {
            foreach (var scene in scenes)
            {
                var settings = new Settings
                {
                    Surprises = 0,
                    Airplane = false,
                    RealSizes = switches.Has("--real-sizes"),
                };
                using var run = new SceneRun(scene, settings, seed, cameoAfter,
                    ClockSwitches.FixedTime(switches));
                // Its way depends on the view, so it sets out before anybody zooms in.
                if (switches.Has("--plane")) run.SendPlane(switches.Text("--banner") ?? BannerMessages.BuiltIn);
                PointCamera(run.Stage, switches);
                if (switches.Has("--wish")) run.ShootingStars.HurryUp();
                foreach (float moment in moments)
                {
                    while (run.Time < moment)
                        run.Update(TimeStep);
                    string file = FormattableString.Invariant($"{scene.Id}-{moment:000.0}.png");
                    Save(run, renderer, width, height, Path.Combine(folder, file));
                }
            }
        }
        Raylib.CloseWindow();
    }

    /// <summary>--look x,y,z aims at a point, --zoom 4 makes it four times as large.</summary>
    static void PointCamera(Stage stage, Switches switches)
    {
        if (switches.Numbers("--look") is { } look)
        {
            if (look.Length != 3) throw new ArgumentException("--look needs three numbers: x,y,z.");
            stage.View = stage.View with { Target = new(look[0], look[1], look[2]) };
        }
        float zoom = switches.Number("--zoom", fallback: 1);
        if (zoom <= 0) throw new ArgumentException("--zoom must be more than 0.");
        stage.View = stage.View with { Fov = stage.View.Fov / zoom };
    }

    /// <summary>Render both buffers and capture the second frame before the buffer swap.</summary>
    static void Save(SceneRun run, Renderer renderer, int width, int height, string file)
    {
        Raylib.BeginDrawing();
        run.Draw(renderer, width, height);
        Raylib.EndDrawing();

        Raylib.BeginDrawing();
        run.Draw(renderer, width, height);
        Rlgl.DrawRenderBatchActive();       // flush pending draws before readback
        var image = Raylib.LoadImageFromScreen();
        bool isSaved = Raylib.ExportImage(image, file);
        Raylib.UnloadImage(image);
        if (!isSaved) throw new IOException($"The picture could not be saved as {file}.");
        Raylib.EndDrawing();
    }
}
