namespace LapAudit.Core;

public static class AppInfo
{
    /// <summary>
    /// Version string recorded in every report so a report can be traced back to the build
    /// that produced it (NFR-014).
    /// </summary>
    public static string AppVersion { get; } =
        typeof(AppInfo).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";
}
