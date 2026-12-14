using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-012: GPU model, driver and VRAM. Values Windows does not expose (utilisation,
/// temperature) are intentionally left out instead of being guessed.
/// </summary>
public sealed class GpuScanModule : ScanModuleBase
{
    public GpuScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Gpu;

    public override string RequirementId => "FR-012";

    protected override string Title => "GPU";

    protected override string Source => "WMI:Win32_VideoController";

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var controllers = WmiQuery.Select("SELECT * FROM Win32_VideoController");
        if (controllers.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported).Reason(ReasonCodes.ProviderUnavailable);
            return Completed;
        }

        var index = 0;
        foreach (var gpu in controllers)
        {
            var prefix = controllers.Count > 1 ? $"Gpu{index}." : string.Empty;
            var vram = gpu.Long("AdapterRAM");
            builder.Add(
                Measurement.Text($"{prefix}Name", gpu.String("Name"), Source),
                Measurement.Text($"{prefix}DriverVersion", gpu.String("DriverVersion"), Source),
                Measurement.Text($"{prefix}DriverDate", gpu.String("DriverDate"), Source),
                vram is > 0
                    ? Measurement.Number($"{prefix}AdapterRamBytes", vram, "bytes", Source)
                    : Measurement.Missing($"{prefix}AdapterRamBytes", ReasonCodes.SensorNotExposed, Source),
                Measurement.Text($"{prefix}Status", gpu.String("Status"), Source));
            index++;
        }

        return Completed;
    }
}
