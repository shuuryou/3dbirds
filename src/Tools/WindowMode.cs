using Birds3D.Engine;
using Birds3D.Scenes;
using Birds3D.Shell;
using Raylib_cs;

namespace Birds3D.Tools;

/// <summary>Resizable Debug host for the screensaver render loop.</summary>
static class WindowMode
{
    public static void Run(Settings settings, Switches switches, int seed)
    {
        if (switches.Text("--scene") is { } id)
        {
            var wanted = Scene.Find(id);
            settings.DisabledScenes =
                [.. Scene.All.Where(scene => scene != wanted).Select(scene => scene.Id)];
        }
        if (switches.Has("--cameo")) settings.Surprises = 3;
        if (switches.Has("--real-sizes")) settings.RealSizes = true;
        if (switches.Text("--banner") is { } message) settings.BannerMessages = [message];

        RaylibWindow.Open(1600, 900, "3D Birds (OpenGL)",
            ConfigFlags.VSyncHint | ConfigFlags.Msaa4xHint | ConfigFlags.ResizableWindow);

        // Dispose the show while its OpenGL context is still active.
        using (var show = new Show(settings, seed, ClockSwitches.RunningClock(switches))
        {
            HasManyShootingStars = switches.Has("--wish"),
            AlwaysSendsPlane = switches.Has("--plane"),
        })
        {
            while (!Raylib.WindowShouldClose())
            {
                Raylib.BeginDrawing();
                show.Frame(Raylib.GetFrameTime(), Raylib.GetRenderWidth(), Raylib.GetRenderHeight());
                Raylib.EndDrawing();
            }
        }
        Raylib.CloseWindow();
    }
}
