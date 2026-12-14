using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-021: OS activation plus the hardware/BSOD/unexpected-shutdown events that matter to a
/// used-machine inspection. Only a bounded window and a small set of event ids are read.
/// </summary>
public sealed class WindowsHealthScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:SoftwareLicensingProduct / EventLog:System";

    private static readonly TimeSpan Lookback = TimeSpan.FromDays(90);

    public WindowsHealthScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.WindowsHealth;

    public override string RequirementId => "FR-021";

    protected override string Title => "Windows health";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        AddActivation(builder);
        AddCrashEvents(builder);
        return Completed;
    }

    private static void AddActivation(ResultBuilder builder)
    {
        var products = WmiQuery.Select(
            "SELECT Name, LicenseStatus, GracePeriodRemaining FROM SoftwareLicensingProduct " +
            "WHERE PartialProductKey IS NOT NULL AND Name LIKE 'Windows%'");

        if (products.Count == 0)
        {
            builder.Add(Measurement.Missing("ActivationStatus", ReasonCodes.ProviderUnavailable, "SoftwareLicensingProduct"));
            return;
        }

        foreach (var product in products)
        {
            var status = product.UInt("LicenseStatus");
            var text = status switch
            {
                0 => "Unlicensed",
                1 => "Licensed",
                2 => "Out-of-box grace",
                3 => "Out-of-tolerance grace",
                4 => "Non-genuine grace",
                5 => "Notification",
                6 => "Extended grace",
                _ => null,
            };

            builder.Add(Measurement.Text("Activation." + (product.String("Name") ?? "Windows"), text, "SoftwareLicensingProduct"));

            if (status is not null and not 1)
            {
                builder.Escalate(ResultStatus.Warning);
            }
        }
    }

    private static void AddCrashEvents(ResultBuilder builder)
    {
        try
        {
            using var log = new System.Diagnostics.Eventing.Reader.EventLogReader(
                new System.Diagnostics.Eventing.Reader.EventLogQuery(
                    "System",
                    System.Diagnostics.Eventing.Reader.PathType.LogName,
                    "*[System[(EventID=41 or EventID=1001 or EventID=6008 or EventID=1000) " +
                    $"and TimeCreated[timediff(@SystemTime) <= {Lookback.TotalMilliseconds:F0}]]]"));

            var counts = new Dictionary<int, int>();
            System.Diagnostics.Eventing.Reader.EventRecord? record;
            while ((record = log.ReadEvent()) is not null)
            {
                using (record)
                {
                    if (record.Id is 41 or 1001 or 6008 or 1000)
                    {
                        counts[record.Id] = counts.GetValueOrDefault(record.Id) + 1;
                    }
                }
            }

            builder.Add(
                Measurement.Number("KernelPower41Count", counts.GetValueOrDefault(41), "count", "EventLog:System"),
                Measurement.Number("BugCheck1001Count", counts.GetValueOrDefault(1001), "count", "EventLog:System"),
                Measurement.Number("UnexpectedShutdown6008Count", counts.GetValueOrDefault(6008), "count", "EventLog:System"),
                Measurement.Number("AppCrash1000Count", counts.GetValueOrDefault(1000), "count", "EventLog:System"));

            if (counts.GetValueOrDefault(41) > 0 || counts.GetValueOrDefault(1001) > 0)
            {
                builder.Escalate(ResultStatus.Warning)
                    .Note("Unexpected shutdown or bugcheck events were found in the last 90 days.");
            }
        }
        catch (UnauthorizedAccessException)
        {
            builder.Add(Measurement.Missing("KernelPower41Count", ReasonCodes.AccessDenied, "EventLog:System"));
            builder.Escalate(ResultStatus.Inconclusive);
        }
        catch (System.Diagnostics.Eventing.Reader.EventLogNotFoundException)
        {
            builder.Add(Measurement.Missing("KernelPower41Count", ReasonCodes.ProviderUnavailable, "EventLog:System"));
        }
        catch (System.Diagnostics.Eventing.Reader.EventLogException)
        {
            builder.Add(Measurement.Missing("KernelPower41Count", ReasonCodes.InvalidData, "EventLog:System"));
        }
    }
}
