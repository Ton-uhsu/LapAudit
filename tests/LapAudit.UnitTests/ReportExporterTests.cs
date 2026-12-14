using LapAudit.Contracts;
using LapAudit.Reporting;

namespace LapAudit.UnitTests;

public class ReportExporterTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "lapaudit-tests-" + Guid.NewGuid().ToString("N"));

    public ReportExporterTests()
    {
        Directory.CreateDirectory(_root);
    }

    [Fact]
    public void InterruptedRenderCanRetryWithoutPartialReport()
    {
        var report = CreateReport("retry", DateTimeOffset.Now);
        Assert.False(new ReportExporter(new FailedRenderer()).Export(report, _root).Success);
        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
        Assert.True(new ReportExporter().Export(report, _root).Success);
    }

    private sealed class FailedRenderer : IReportRenderer
    {
        public string Render(InspectionReport report) => throw new IOException("Simulated I/O failure");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }

        GC.SuppressFinalize(this);
    }

    private static InspectionReport CreateReport(string sessionId, DateTimeOffset startedAt) => new()
    {
        AppVersion = "0.1.0",
        SessionId = sessionId,
        StartedAt = startedAt,
        FinishedAt = startedAt.AddMinutes(1),
        Verdict = OverallVerdict.Passed,
        Device = new DeviceIdentity
        {
            Manufacturer = "HP",
            Model = "Victus",
            ReportFolderName = "hp-victus",
        },
        Results =
        [
            new InspectionResult
            {
                TestId = TestIds.Cpu,
                Title = "CPU",
                Mode = ResultMode.Automatic,
                Status = ResultStatus.Pass,
                Source = "test",
            },
        ],
    };

    [Fact]
    public void Export_WritesJsonAndHtmlUnderReportsDeviceSession()
    {
        var outcome = new ReportExporter().Export(CreateReport("sid1", DateTimeOffset.UtcNow), _root);

        Assert.True(outcome.Success, outcome.Message);
        Assert.True(File.Exists(outcome.JsonPath));
        Assert.True(File.Exists(outcome.HtmlPath));
        Assert.Contains(Path.Combine("Reports", "hp-victus"), outcome.ReportDirectory!, StringComparison.Ordinal);
    }

    [Fact]
    public void Export_RefusesToOverwriteAnExistingSessionFolder()
    {
        var started = DateTimeOffset.UtcNow;
        var report = CreateReport("sid1", started);
        var exporter = new ReportExporter();

        var first = exporter.Export(report, _root);
        Assert.True(first.Success, first.Message);

        // Same session id and timestamp folder already exists with content.
        var second = exporter.Export(report, _root);

        Assert.False(second.Success);
        Assert.Equal(ReasonCodes.InvalidData, second.ReasonCode);
    }

    [Fact]
    public void Export_KeepsOlderSessionsWhenANewOneIsWritten()
    {
        var exporter = new ReportExporter();

        var first = exporter.Export(CreateReport("sidA", DateTimeOffset.UtcNow), _root);
        var second = exporter.Export(CreateReport("sidB", DateTimeOffset.UtcNow.AddSeconds(1)), _root);

        Assert.True(first.Success, first.Message);
        Assert.True(second.Success, second.Message);
        Assert.True(File.Exists(first.JsonPath));
        Assert.True(File.Exists(second.JsonPath));
    }

    [Fact]
    public void Export_ReportsMissingDestination_InsteadOfThrowing()
    {
        var missing = Path.Combine(_root, "does-not-exist");

        var outcome = new ReportExporter().Export(CreateReport("sid1", DateTimeOffset.UtcNow), missing);

        Assert.False(outcome.Success);
        Assert.Equal(ReasonCodes.ProviderUnavailable, outcome.ReasonCode);
    }

    [Fact]
    public void Export_HtmlHasNoExternalResources_SoItOpensOffline()
    {
        var outcome = new ReportExporter().Export(CreateReport("sid1", DateTimeOffset.UtcNow), _root);

        Assert.True(outcome.Success, outcome.Message);

        var html = File.ReadAllText(outcome.HtmlPath!);
        Assert.DoesNotContain("http://", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link ", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Export_LeavesNoPartialFilesBehind()
    {
        var outcome = new ReportExporter().Export(CreateReport("sid1", DateTimeOffset.UtcNow), _root);

        Assert.True(outcome.Success, outcome.Message);
        Assert.Empty(Directory.GetFiles(outcome.ReportDirectory!, "*.partial"));
    }
}
