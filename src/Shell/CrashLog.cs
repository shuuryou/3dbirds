namespace Birds3D.Shell;

/// <summary>Records the most recent unhandled exception in the temporary directory.</summary>
static class CrashLog
{
    /// <summary>Returns a sentence about where the details are.</summary>
    public static string Save(Exception e)
    {
        string file = Path.Combine(Path.GetTempPath(), "3dbirds_error.log");
        try
        {
            File.WriteAllText(file, e.ToString());
            return "Details: " + file;
        }
        catch (Exception logError) when (logError is IOException or UnauthorizedAccessException)
        {
            return "The details could not be saved: " + logError.Message;
        }
    }
}
