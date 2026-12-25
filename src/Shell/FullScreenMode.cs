using System.Diagnostics;
using System.Globalization;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Shell;

/// <summary>
/// Runs one raylib process per monitor. The leader passes the monitor, seed and shared quit event via inherited
/// environment variables so all processes use the standard /s command line.
/// </summary>
static class FullScreenMode
{
    const string QuitEventPrefix = @"Local\Birds3D-quit-";
    const string GroupVariable = "BIRDS3D_GROUP";       // names the event; the leader does not have it
    const string MonitorVariable = "BIRDS3D_MONITOR";   // 0 is the main one
    const string SeedVariable = "BIRDS3D_SEED";
    const int SeedStepPerMonitor = 101;     // so that every monitor shows something else
    const int FramesPerSecondWhenBlack = 10;

    // VSync sets the pace. This is for a monitor that has switched itself off and no longer gives one.
    const int MostFramesPerSecond = 240;

    /// <summary>True for the process that Windows started, false for the ones on the other monitors.</summary>
    public static bool IsLeader => Environment.GetEnvironmentVariable(GroupVariable) == null;

    public static void Run(Settings settings, int seed)
    {
        bool isLeader = IsLeader;
        string group = Environment.GetEnvironmentVariable(GroupVariable)
            ?? Environment.ProcessId.ToString(CultureInfo.InvariantCulture);
        seed = Inherited(SeedVariable, fallback: seed);
        using var quit = new EventWaitHandle(false, EventResetMode.ManualReset, QuitEventPrefix + group);

        var screens = Screen.AllScreens
            .OrderByDescending(screen => screen.Primary)
            .ThenBy(screen => screen.Bounds.X)
            .ThenBy(screen => screen.Bounds.Y)
            .ToArray();
        int monitor = Math.Clamp(Inherited(MonitorVariable, fallback: 0), 0, screens.Length - 1);
        bool stayBlack = !isLeader && !settings.AllMonitors;
        if (isLeader) StartOtherMonitors(screens.Length, group, seed);
        try
        {
            OpenWindow(screens[monitor].Bounds, takeFocus: isLeader);
            Raylib.SetTargetFPS(stayBlack ? FramesPerSecondWhenBlack : MostFramesPerSecond);
            // The show must be disposed before the window closes; see Renderer.Dispose.
            using var show = stayBlack ? null : new Show(settings, seed, Clock.OfThisComputer());
            RunUntilWoken(show, quit);
        }
        finally
        {
            // Also after an error, or the other monitors would play on without us.
            if (isLeader) quit.Set();
            CloseWindow();
        }
    }

    static void StartOtherMonitors(int monitorCount, string group, int seed)
    {
        if (Environment.ProcessPath is not { } program) return;
        for (int i = 1; i < monitorCount; i++)
        {
            var start = new ProcessStartInfo(program, "/s") { UseShellExecute = false };
            start.Environment[GroupVariable] = group;
            start.Environment[MonitorVariable] = i.ToString(CultureInfo.InvariantCulture);
            start.Environment[SeedVariable] = (seed + i * SeedStepPerMonitor).ToString(CultureInfo.InvariantCulture);
            Process.Start(start)?.Dispose();
        }
    }

    static int Inherited(string variable, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(variable), CultureInfo.InvariantCulture, out int value)
            ? value
            : fallback;

    /// <summary>A borderless window that covers one monitor, above everything else and not in the taskbar.</summary>
    static unsafe void OpenWindow(System.Drawing.Rectangle bounds, bool takeFocus)
    {
        // Msaa4x smooths the edges of triangles; VSync shows one frame per refresh of the monitor.
        RaylibWindow.Open(bounds.Width, bounds.Height, "3D Birds (OpenGL)", ConfigFlags.UndecoratedWindow
            | ConfigFlags.TopmostWindow | ConfigFlags.VSyncHint | ConfigFlags.Msaa4xHint);

        nint window = (nint)Raylib.GetWindowHandle();
        long style = Native.GetWindowLongPtr(window, Native.GwlExStyle);
        style = (style | Native.WsExToolWindow) & ~Native.WsExAppWindow;
        Native.SetWindowLongPtr(window, Native.GwlExStyle, (nint)style);
        Native.SetWindowPos(window, Native.TopMost, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            Native.SwpShow | Native.SwpFrameChanged);
        if (takeFocus) Native.SetForegroundWindow(window);
        Raylib.HideCursor();
        Raylib.SetExitKey(KeyboardKey.Null);

        // Black straight away: what follows takes a moment.
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        Raylib.EndDrawing();
    }

    static void CloseWindow()
    {
        if (!Raylib.IsWindowReady()) return;
        Raylib.ShowCursor();
        Raylib.CloseWindow();
    }

    static void RunUntilWoken(Show? show, EventWaitHandle quit)
    {
        var wake = new WakeWatch();
        while (!Raylib.WindowShouldClose() && !quit.WaitOne(0))
        {
            Raylib.BeginDrawing();
            if (show == null)
                Raylib.ClearBackground(Color.Black);
            else
                show.Frame(Raylib.GetFrameTime(), Raylib.GetRenderWidth(), Raylib.GetRenderHeight());
            Raylib.EndDrawing();

            float dt = Math.Clamp(Raylib.GetFrameTime(), 0.001f, Show.LongestStep);
            if (wake.IsWoken(dt, Raylib.GetMouseWheelMove())) break;
        }
        quit.Set();
    }
}
