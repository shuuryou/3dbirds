using System.Diagnostics;
using Birds3D.Engine;
using Birds3D.TimeOfDay;
using Raylib_cs;

namespace Birds3D.Shell;

/// <summary>
/// Copies frames from a hidden raylib window to a child of the Windows preview dialog. Create the child early
/// and keep pumping messages during scene construction to avoid blocking the host.
/// </summary>
static class PreviewMode
{
    const uint MillisecondsPerFrame = 33;
    const int Sharpness = 2;                // the picture is drawn larger and shrunk, which smooths its edges

    public static void Run(Settings settings, nint host, int seed)
    {
        if (!Native.IsWindow(host)) return;
        using var window = new PreviewWindow(host);
        if (!AnswerMessages()) return;

        var size = window.Size * Sharpness;
        RaylibWindow.Open(size.Width, size.Height, "3D Birds preview",
            ConfigFlags.HiddenWindow | ConfigFlags.Msaa4xHint);
        Raylib.SetExitKey(KeyboardKey.Null);
        try
        {
            using var show = new Show(settings, seed, Clock.OfThisComputer());
            Play(show, window);
        }
        finally
        {
            Raylib.CloseWindow();
        }
    }

    static void Play(Show show, PreviewWindow window)
    {
        var clock = Stopwatch.StartNew();
        // Raylib looks for messages as well. If it finds the one that says "quit", we hear of it from raylib.
        while (AnswerMessages() && window.IsOpen && !Raylib.WindowShouldClose())
        {
            float dt = (float)clock.Elapsed.TotalSeconds;
            clock.Restart();
            if (window.IsVisible)
            {
                window.FollowHost();
                DrawFrame(show, window, dt);
            }
            Native.WaitForMessage(MillisecondsPerFrame);
        }
    }

    static unsafe void DrawFrame(Show show, PreviewWindow window, float dt)
    {
        var size = window.Size * Sharpness;
        if (Raylib.GetScreenWidth() != size.Width || Raylib.GetScreenHeight() != size.Height)
            Raylib.SetWindowSize(size.Width, size.Height);

        Raylib.BeginDrawing();
        show.Frame(dt, size.Width, size.Height);
        Rlgl.DrawRenderBatchActive();       // raylib collects small jobs; this makes it finish them now
        var picture = Raylib.LoadImageFromScreen();
        Raylib.EndDrawing();

        int byteCount = picture.Width * picture.Height * 4;
        window.Show(new ReadOnlySpan<byte>(picture.Data, byteCount), picture.Width, picture.Height);
        Raylib.UnloadImage(picture);
    }

    /// <summary>
    /// Every window belongs to a thread, and that thread has to fetch and answer what Windows wants from it. In a
    /// normal program Windows Forms does this unseen.
    /// </summary>
    /// <returns>False if we were told to quit.</returns>
    static bool AnswerMessages()
    {
        while (Native.PeekMessage(out var message, window: 0, first: 0, last: 0, Native.PmRemove))
        {
            if (message.Number == Native.WmQuit) return false;
            Native.TranslateMessage(in message);
            Native.DispatchMessage(in message);
        }
        return true;
    }
}
