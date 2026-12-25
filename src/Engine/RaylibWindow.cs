using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Raylib_cs;

namespace Birds3D.Engine;

/// <summary>Graphics initialization or rendering failure.</summary>
public sealed class GraphicsException(string message) : Exception(message);

/// <summary>Initializes the raylib window and checks for failures reported only in the native log.</summary>
static class RaylibWindow
{
    /// <summary>Bounded diagnostic log for context and shader errors.</summary>
    static readonly List<string> Warnings = [];

    public static string Diagnostics => string.Join(Environment.NewLine, Warnings);

    public static void Open(int width, int height, string title, ConfigFlags flags)
    {
        ListenToRaylib();
        Raylib.SetConfigFlags(flags);
        Raylib.InitWindow(width, height, title);
        if (!Raylib.IsWindowReady())
            throw new GraphicsException("OpenGL 3.3 is not available on this display.\n" + Diagnostics);
    }

    /// <summary>Capture native warnings and errors in the windowed application.</summary>
    static unsafe void ListenToRaylib()
    {
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        Raylib.SetTraceLogCallback(&Remember);
    }

    // raylib passes a printf format string and a native argument list.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static unsafe void Remember(int level, sbyte* text, sbyte* arguments)
    {
        const int MaxWarnings = 50;
        if (Warnings.Count < MaxWarnings)
            Warnings.Add(Logging.GetLogMessage((nint)text, (nint)arguments));
    }
}
