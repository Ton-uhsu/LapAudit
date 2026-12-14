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

        // Publish both files as one directory. A concurrent export cannot replace the winner.
        var staging = Path.Combine(deviceFolder, $".{Guid.NewGuid():N}{TempSuffix}");
        try
        {
            if (Directory.Exists(sessionFolder))
            {
                return new ExportOutcome(false, sessionFolder, null, null, ReasonCodes.InvalidData,
                    "A report for this session already exists.");
            }

            var html = _htmlRenderer.Render(report);
            var json = ReportJsonContext.SerializeReport(report);
            var bytes = (long)System.Text.Encoding.UTF8.GetByteCount(html) + System.Text.Encoding.UTF8.GetByteCount(json);
            var drive = Path.GetPathRoot(fullRoot);
            if (drive is { Length: 3 } && new DriveInfo(drive).AvailableFreeSpace < bytes)
            {
                return new ExportOutcome(false, null, null, null, ReasonCodes.ProviderUnavailable, "Insufficient space.");
            }

            Directory.CreateDirectory(staging);
            File.WriteAllText(Path.Combine(staging, JsonFileName), json);
            File.WriteAllText(Path.Combine(staging, HtmlFileName), html);
            Directory.Move(staging, sessionFolder);
            return new ExportOutcome(true, sessionFolder, Path.Combine(sessionFolder, JsonFileName),
                Path.Combine(sessionFolder, HtmlFileName), null, null);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or ArgumentException)
        {
            try
            {
                File.Delete(Path.Combine(staging, JsonFileName));
                File.Delete(Path.Combine(staging, HtmlFileName));
                Directory.Delete(staging);
            }
            catch (Exception cleanup) when (cleanup is UnauthorizedAccessException or IOException or ArgumentException)
            {
                // The drive may already be disconnected. An unpublished partial folder is safe to ignore.
            }

            return new ExportOutcome(false, null, null, null,
                ex is UnauthorizedAccessException ? ReasonCodes.AccessDenied : ReasonCodes.UnexpectedFailure, ex.Message);
        }
    }
}

/// <summary>Renders the human-readable report that must open offline (FR-075).</summary>
public interface IReportRenderer
{
    string Render(InspectionReport report);
}
