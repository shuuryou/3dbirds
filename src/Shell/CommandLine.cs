using System.Globalization;

namespace Birds3D.Shell;

public enum ScreensaverMode { None, FullScreen, Preview, Settings }

/// <summary>Parses Windows screensaver arguments. Debug switches are dispatched separately in Program.</summary>
public sealed class CommandLine(string[] args)
{
    /// <summary>Double-clicking the screensaver opens settings.</summary>
    public ScreensaverMode Mode
    {
        get
        {
            if (args.Length == 0) return ScreensaverMode.Settings;
            // "/c:1234" is /c with a window. Some programs write "-s" instead of "/s".
            return args[0].Split(':')[0].ToLowerInvariant() switch
            {
                "/s" or "-s" => ScreensaverMode.FullScreen,
                "/p" or "-p" => ScreensaverMode.Preview,
                "/c" or "-c" => ScreensaverMode.Settings,
                _ => ScreensaverMode.None,
            };
        }
    }

    /// <summary>Reject unknown modes and extra arguments.</summary>
    public void Validate()
    {
        if (Mode == ScreensaverMode.None) throw new ArgumentException($"There is no switch '{args[0]}'.");
        bool isWindowNext = args.Length > 1 && long.TryParse(args[1], CultureInfo.InvariantCulture, out _);
        int known = isWindowNext ? 2 : 1;
        if (args.Length > known) throw new ArgumentException($"'{args[known]}' does not belong after '{args[0]}'.");
    }

    /// <summary>
    /// Optional preview parent or settings owner supplied as a separate argument or after a colon.
    /// </summary>
    public nint? HostWindow
    {
        get
        {
            if (args.Length == 0) return null;
            int colon = args[0].IndexOf(':');
            string? handle = colon >= 0 ? args[0][(colon + 1)..] : args.ElementAtOrDefault(1);
            return long.TryParse(handle, CultureInfo.InvariantCulture, out long value) ? (nint)value : null;
        }
    }
}
