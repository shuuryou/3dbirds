using Birds3D.Shell;

namespace Birds3D.Tools;

/// <summary>Dispatches development commands. Release builds exclude the Tools directory.</summary>
static class Toolbox
{
    const int Success = 0;
    const int ProblemsFound = 2;

    /// <summary>Our own switches begin with two dashes, those of Windows with a slash.</summary>
    public static bool IsAskedFor(string[] args) =>
        args.Length > 0 && args[0].StartsWith("--", StringComparison.Ordinal);

    /// <returns>The exit code of the program.</returns>
    public static int Run(string[] args)
    {
        var switches = new Switches(args);
        switches.Validate();
        int seed = switches.Integer("--seed", fallback: Environment.TickCount);

        if (switches.Text("--check") is { } checkFile)
            return FlockCheck.Run(checkFile, switches) ? Success : ProblemsFound;

        if (switches.Text("--shots") is { } folder)
            Screenshots.Run(folder, switches, seed);
        else if (switches.Text("--portraits") is { } portraitFile)
            Portraits.Run(portraitFile, switches);
        else if (switches.Text("--bench") is { } benchFile)
            Benchmark.Run(benchFile, switches);
        else if (switches.Text("--soak") is { } soakFile)
            SoakTest.Run(soakFile, seed, switches);
        else if (switches.Has("--window"))
            WindowMode.Run(Settings.Load(), switches, seed);
        else
            throw new ArgumentException("Specify a command from --window, --shots, --portraits, --check, --bench, --soak.");
        return Success;
    }
}
