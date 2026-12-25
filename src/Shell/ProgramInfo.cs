using System.Reflection;

namespace Birds3D.Shell;

/// <summary>What the program knows about itself. All of it is written down once, in Birds3D.csproj.</summary>
static class ProgramInfo
{
    const string WebsiteKey = "Website";

    static readonly Assembly Program = typeof(ProgramInfo).Assembly;

    public static string Name => Program.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "3D Birds";

    /// <summary>1.0, then when it was built: the days since the year 2000 and the time of day as HHmm.</summary>
    public static string Version => Program.GetName().Version?.ToString() ?? "unknown";

    public static string Copyright =>
        Program.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

    /// <summary>Null if the build did not say.</summary>
    public static string? Website => Program.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(entry => entry.Key == WebsiteKey)?.Value;
}
