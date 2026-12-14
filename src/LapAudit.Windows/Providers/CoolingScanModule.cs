using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-016: thermal/fan readings. WMI exposes very little on consumer notebooks, so this
/// module reports what is available and marks the rest NotSupported instead of inventing
/// numbers (FR-016: "never fabricate missing sensors").
/// </summary>
public sealed class CoolingScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:Win32_TemperatureProbe";

    public CoolingScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Cooling;

    public override string RequirementId => "FR-016";

    protected override string Title => "Cooling";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var probes = WmiQuery.Select("SELECT * FROM Win32_TemperatureProbe");
        var fans = WmiQuery.Select("SELECT * FROM Win32_Fan");

        builder.Add(Measurement.Number("TemperatureProbeCount", probes.Count, "count", SourceName));
        builder.Add(Measurement.Number("FanCount", fans.Count, "count", "WMI:Win32_Fan"));

        var probeIndex = 0;
        foreach (var probe in probes)
        {
            var prefix = probes.Count > 1 ? $"Probe{probeIndex}." : string.Empty;

            // Win32_TemperatureProbe.CurrentReading is almost always null on consumer hardware.
            if (probe.Long("CurrentReading") is { } reading)
            {
                builder.Add(Measurement.Number($"{prefix}CurrentReadingC", reading / 10.0, "C", SourceName));
            }

            builder.Add(
                Measurement.Text($"{prefix}Name", probe.String("Name"), SourceName),
                Measurement.Text($"{prefix}Status", probe.String("Status"), SourceName));
            probeIndex++;
        }

        var fanIndex = 0;
        foreach (var fan in fans)
        {
            var prefix = fans.Count > 1 ? $"Fan{fanIndex}." : string.Empty;
            builder.Add(
                Measurement.Text($"{prefix}Name", fan.String("Name"), "WMI:Win32_Fan"),
                fan.Long("DesiredSpeed") is { } speed
                    ? Measurement.Number($"{prefix}DesiredSpeedRpm", speed, "rpm", "WMI:Win32_Fan")
                    : Measurement.Missing($"{prefix}DesiredSpeedRpm", ReasonCodes.SensorNotExposed, "WMI:Win32_Fan"),
                Measurement.Text($"{prefix}Status", fan.String("Status"), "WMI:Win32_Fan"));
            fanIndex++;
        }

        if (probes.Count == 0 && fans.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported)
                .Reason(ReasonCodes.SensorNotExposed)
                .Note("Windows did not expose any temperature probe or fan sensor for this machine.");
        }

        return Completed;
    }
}
