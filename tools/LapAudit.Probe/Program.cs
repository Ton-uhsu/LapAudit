using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Diagnostics.Engine;
using LapAudit.Reporting;
using LapAudit.Windows.Providers;

namespace LapAudit.Probe;

/// <summary>
/// Headless harness for roadmap steps 1–3: run the real automatic scan and write both report
/// files. Used to compare readings against <c>powercfg /batteryreport</c> and Windows
/// reference tools on a physical machine before the WPF shell exists.
/// </summary>
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var options = ProbeOptions.Parse(args);
        if (options.ShowHelp)
        {
            ProbeOptions.PrintUsage();
            return 0;
        }

        var rules = InspectionRuleSet.Default;
        var sessionId = Guid.NewGuid().ToString("N");
        var startedAt = DateTimeOffset.Now;
        var session = new InspectionSession(sessionId, startedAt)
        {
            Operator = new OperatorContext
            {
                TechnicianId = options.Technician,
                AssetTag = options.AssetTag,
            },
        };

        Console.WriteLine($"LapAudit probe {AppInfo.AppVersion}");
        Console.WriteLine($"Session {sessionId}");
        Console.WriteLine($"Privilege: {ElevationContext.Describe()}");
        Console.WriteLine();

        var inventory = new SystemInventoryProvider();
        var identity = inventory.ReadIdentity();
        Console.WriteLine($"Device: {identity.Manufacturer} {identity.Model} (folder: {identity.ReportFolderName})");
        Console.WriteLine();

        // Inventory participates as a result so the report has one shape for every item.
        session.Record(new InspectionResult
        {
            TestId = TestIds.SystemInventory,
            Title = "System inventory",
            RequirementId = "FR-010",
            Mode = ResultMode.Automatic,
            Status = ResultStatus.Pass,
            Source = "WMI",
            Measurements = identity.Fields,
            RuleVersion = rules.Version,
        });

        var modules = new IScanModule[]
        {
            new CpuScanModule(rules),
            new GpuScanModule(rules),
            new MemoryScanModule(rules),
            new StorageScanModule(rules),
            new BatteryScanModule(rules),
            new CoolingScanModule(rules),
            new DisplayScanModule(rules),
            new DevicesScanModule(rules),
            new InputAudioScanModule(rules),
            new NetworkScanModule(rules),
            new WindowsHealthScanModule(rules),
            new SecurityScanModule(rules),
        };

        var runner = new ScanRunner(modules, rules);
        var progress = new Progress<ScanProgress>(p =>
        {
            if (p.ModuleId != "done")
            {
                Console.WriteLine($"  scanning {p.ModuleId} ({p.Completed + 1}/{p.Total})…");
            }
        });

        var outcomes = await runner.RunAsync(progress, TimeSpan.FromSeconds(options.TimeoutSeconds));
        foreach (var outcome in outcomes)
        {
            session.RecordCapability(outcome.Capability);
            session.Record(outcome.Result);

            Console.WriteLine(
                $"  {outcome.Result.TestId,-22} {outcome.Result.Status,-14} " +
                $"{outcome.Duration.TotalMilliseconds,7:F0} ms  " +
                $"{outcome.Result.Measurements.Count} reading(s)" +
                (outcome.Result.ReasonCode is null ? string.Empty : $"  [{outcome.Result.ReasonCode}]"));
        }

        var report = session.FinalizeReport(identity, AppInfo.AppVersion, rules, DateTimeOffset.Now);

        Console.WriteLine();
        Console.WriteLine($"Verdict: {report.Verdict}");
        foreach (var reason in report.VerdictReasons)
        {
            Console.WriteLine($"  - {reason}");
        }

        if (options.DryRun)
        {
            Console.WriteLine();
            Console.WriteLine("Dry run: report not written.");
            Console.WriteLine(ReportJsonContext.SerializeReport(report));
            return 0;
        }

        var destination = options.OutputDirectory ?? AppContext.BaseDirectory;
        if (!EnsureDestination(destination))
        {
            return 2;
        }

        var exporter = new ReportExporter();
        var export = exporter.Export(report, destination);

        Console.WriteLine();
        if (!export.Success)
        {
            Console.WriteLine($"Export failed [{export.ReasonCode}]: {export.Message}");
            return 2;
        }

        Console.WriteLine($"Report written to {export.ReportDirectory}");
        Console.WriteLine($"  JSON: {export.JsonPath}");
        Console.WriteLine($"  HTML: {export.HtmlPath}");
        return 0;
    }

    /// <summary>
    /// Creates the destination when it is missing so a mistyped drive letter fails early
    /// with a clear message instead of surfacing later as an export error.
    /// </summary>
    private static bool EnsureDestination(string destination)
    {
        try
        {
            Directory.CreateDirectory(destination);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Console.WriteLine($"Cannot use output directory '{destination}': {ex.Message}");
            return false;
        }
    }
}

internal sealed record ProbeOptions(
    string? OutputDirectory,
    string? Technician,
    string? AssetTag,
    int TimeoutSeconds,
    bool DryRun,
    bool ShowHelp)
{
    public static ProbeOptions Parse(string[] args)
    {
        string? output = null;
        string? technician = null;
        string? assetTag = null;
        var timeout = 30;
        var dryRun = false;
        var help = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--out" or "-o" when i + 1 < args.Length:
                    output = args[++i];
                    break;
                case "--technician" when i + 1 < args.Length:
                    technician = args[++i];
                    break;
                case "--asset-tag" when i + 1 < args.Length:
                    assetTag = args[++i];
                    break;
                case "--timeout" when i + 1 < args.Length && int.TryParse(args[i + 1], out var seconds):
                    timeout = seconds;
                    i++;
                    break;
                case "--dry-run":
                    dryRun = true;
                    break;
                case "--help" or "-h" or "/?":
                    help = true;
                    break;
            }
        }

        return new ProbeOptions(output, technician, assetTag, timeout, dryRun, help);
    }

    public static void PrintUsage()
    {
        Console.WriteLine("""
            Usage: LapAudit.Probe [options]

              -o, --out <dir>        Destination root; the report goes to <dir>\Reports\...
                                     Defaults to the executable folder (the USB root).
                                     The folder is created if it does not exist.
                  --technician <id>  Optional technician id recorded in the report.
                  --asset-tag <tag>  Optional asset tag recorded in the report.
                  --timeout <secs>   Per-module timeout in seconds. Default 30.
                  --dry-run          Print the JSON report instead of writing files.
              -h, --help             Show this help.
            """);
    }
}
