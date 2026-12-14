using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>FR-017: connected displays, native/current resolution and refresh rate.</summary>
public sealed class DisplayScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:Win32_VideoController";

    public DisplayScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Display;

    public override string RequirementId => "FR-017";

    protected override string Title => "Display";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        // WMI reports one "controller" per monitor path on most notebooks, including the
        // internal panel, so it doubles as the display inventory here.
        var monitors = WmiQuery.Select("SELECT * FROM Win32_DesktopMonitor");
        var controllers = WmiQuery.Select("SELECT * FROM Win32_VideoController");

        builder.Add(Measurement.Number("DesktopMonitorCount", monitors.Count, "count", "WMI:Win32_DesktopMonitor"));

        foreach (var monitor in monitors)
        {
            builder.Add(
                Measurement.Text("Monitor.Name", monitor.String("Name"), "WMI:Win32_DesktopMonitor"),
                Measurement.Text("Monitor.DeviceId", monitor.String("DeviceID"), "WMI:Win32_DesktopMonitor"));
        }

        var index = 0;
        var anyMode = false;
        foreach (var controller in controllers)
        {
            var prefix = controllers.Count > 1 ? $"Display{index}." : string.Empty;
            var width = controller.UInt("CurrentHorizontalResolution");
            var height = controller.UInt("CurrentVerticalResolution");
            var refresh = controller.UInt("CurrentRefreshRate");

            if (width is > 0 && height is > 0)
            {
                anyMode = true;
                builder.Add(Measurement.Text($"{prefix}CurrentMode", $"{width}x{height}", SourceName));
            }

            if (refresh is > 0)
            {
                builder.Add(Measurement.Number($"{prefix}CurrentRefreshHz", refresh, "Hz", SourceName));
            }

            builder.Add(Measurement.Text($"{prefix}Adapter", controller.String("Name"), SourceName));
            index++;
        }

        if (!anyMode)
        {
            builder.Escalate(ResultStatus.Inconclusive)
                .Reason(ReasonCodes.SensorNotExposed)
                .Note("WMI did not report a current display mode; the guided display test covers this visually.");
        }

        return Completed;
    }
}
