using LapAudit.Contracts;

namespace LapAudit.Reporting;

/// <summary>Result of a report export attempt.</summary>
public sealed record ExportOutcome(
    bool Success,
    string? ReportDirectory,
    string? JsonPath,
    string? HtmlPath,
    string? ReasonCode,
    string? Message);

/// <summary>
/// Writes a report to <c>&lt;root&gt;/Reports/&lt;device&gt;/&lt;timestamp-session&gt;/</c>.
/// Never overwrites an existing report folder (FR-076), never hardcodes a drive letter
/// (NFR-010), and writes to a temporary name before renaming so a partial write cannot
/// masquerade as a complete report (NFR-013).
/// </summary>
public sealed class ReportExporter
{
    private const string ReportsFolderName = "Reports";
    private const string JsonFileName = "report.json";
    private const string HtmlFileName = "report.html";
    private const string TempSuffix = ".partial";

    private readonly IReportRenderer _htmlRenderer;

    public ReportExporter(IReportRenderer? htmlRenderer = null)
    {
        _htmlRenderer = htmlRenderer ?? new HtmlReportRenderer();
    }

    /// <summary>
    /// Exports into <paramref name="rootDirectory"/>, which is normally the USB root
    /// (AppContext.BaseDirectory) or a folder the operator picked.
    /// </summary>
    public ExportOutcome Export(InspectionReport report, string rootDirectory)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            return new ExportOutcome(false, null, null, null, ReasonCodes.InvalidData, "No report destination was chosen.");
        }

        string fullRoot;
        try
        {
            fullRoot = Path.GetFullPath(rootDirectory);
        }
        catch (ArgumentException ex)
        {
            return new ExportOutcome(false, null, null, null, ReasonCodes.InvalidData, ex.Message);
        }

        if (!Directory.Exists(fullRoot))
        {
            return new ExportOutcome(false, null, null, null, ReasonCodes.ProviderUnavailable,
                $"Report destination does not exist: {fullRoot}");
        }

        var deviceFolder = Path.Combine(fullRoot, ReportsFolderName, report.Device.ReportFolderName);
        var sessionFolder = Path.Combine(deviceFolder, Core.ReportPathBuilder.BuildSessionFolderName(report.StartedAt, report.SessionId));

        try
        {
            Directory.CreateDirectory(sessionFolder);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new ExportOutcome(false, null, null, null, ReasonCodes.AccessDenied, ex.Message);
        }
        catch (IOException ex)
        {
            return new ExportOutcome(false, null, null, null, ReasonCodes.UnexpectedFailure, ex.Message);
        }

        if (Directory.EnumerateFileSystemEntries(sessionFolder).Any())
        {
            return new ExportOutcome(false, sessionFolder, null, null, ReasonCodes.InvalidData,
                "A report for this session already exists; refusing to overwrite it.");
        }

        var jsonPath = Path.Combine(sessionFolder, JsonFileName);
        var htmlPath = Path.Combine(sessionFolder, HtmlFileName);

        try
        {
            WriteAtomically(jsonPath, ReportJsonContext.SerializeReport(report));
            WriteAtomically(htmlPath, _htmlRenderer.Render(report));
        }
        catch (UnauthorizedAccessException ex)
        {
            TryRemove(sessionFolder);
            return new ExportOutcome(false, null, null, null, ReasonCodes.AccessDenied, ex.Message);
        }
        catch (IOException ex)
        {
            TryRemove(sessionFolder);
            return new ExportOutcome(false, null, null, null, ReasonCodes.UnexpectedFailure, ex.Message);
        }

        return new ExportOutcome(true, sessionFolder, jsonPath, htmlPath, null, null);
    }

    private static void WriteAtomically(string path, string content)
    {
        var tempPath = path + TempSuffix;
        File.WriteAllText(tempPath, content);

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        File.Move(tempPath, path);
    }

    private static void TryRemove(string directory)
    {
        try
        {
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
            }
        }
        catch (IOException)
        {
            // Cleanup is best-effort; the caller already has a failure to report.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>Renders the human-readable report that must open offline (FR-075).</summary>
public interface IReportRenderer
{
    string Render(InspectionReport report);
}
