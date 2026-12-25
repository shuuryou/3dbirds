// 3D Birds (OpenGL). Copyright (C) 2026 Shuuryou, https://github.com/shuuryou/3dbirds
// All source files of this project, shaders included, are licensed under the GNU General Public License, version 3 only
// (see LICENSE), with additional terms under its section 7 (see ADDITIONAL-TERMS.md). There is no warranty.

using Birds3D.Engine;
using Birds3D.Shell;
#if DEBUG
using Birds3D.Tools;
#endif

namespace Birds3D;

/// <summary>Dispatches Windows screensaver modes and Debug commands. See ARCHITECTURE.md for arguments.</summary>
static class Program
{
    const int Success = 0;
    const int Crashed = 1;

    [STAThread]
    static int Main(string[] args)
    {
        var commandLine = new CommandLine(args);
        try
        {
            // The preview inherits DPI handling from the host dialog.
            if (commandLine.Mode != ScreensaverMode.Preview) ApplicationConfiguration.Initialize();
#if DEBUG
            if (Toolbox.IsAskedFor(args)) return Toolbox.Run(args);
#endif
            commandLine.Validate();
            Run(commandLine);
            return Success;
        }
        catch (Exception e)
        {
            ReportCrash(e, commandLine);
            return Crashed;
        }
    }

    static void Run(CommandLine commandLine)
    {
        var settings = Settings.Load();
        int seed = Environment.TickCount;
        switch (commandLine.Mode)
        {
            case ScreensaverMode.FullScreen:
                FullScreenMode.Run(settings, seed);
                break;
            case ScreensaverMode.Preview when commandLine.HostWindow is { } parent:
                PreviewMode.Run(settings, parent, seed);
                break;
            case ScreensaverMode.Settings:
                SettingsForm.Run(settings, commandLine.HostWindow ?? 0);
                break;
        }
    }

    static void ReportCrash(Exception e, CommandLine commandLine)
    {
        string details = CrashLog.Save(e);
        // Only the leader reports graphics failures on multi-monitor systems.
        bool isGraphicsMissing = e is GraphicsException && commandLine.Mode == ScreensaverMode.FullScreen
            && FullScreenMode.IsLeader;
        if (commandLine.Mode == ScreensaverMode.Settings || isGraphicsMissing)
            MessageBox.Show(e.Message + "\n\n" + details, "3D Birds (OpenGL)");
    }
}
