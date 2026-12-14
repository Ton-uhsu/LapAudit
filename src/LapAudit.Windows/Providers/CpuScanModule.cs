using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>FR-011: CPU model, cores, clock and current load.</summary>
public sealed class CpuScanModule : ScanModuleBase
{
    public CpuScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Cpu;

    public override string RequirementId => "FR-011";

    protected override string Title => "CPU";

    protected override string Source => "WMI:Win32_Processor";

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var processors = WmiQuery.Select("SELECT * FROM Win32_Processor");
        if (processors.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported).Reason(ReasonCodes.ProviderUnavailable);
            return Completed;
        }

        var index = 0;
        foreach (var cpu in processors)
        {
            var prefix = processors.Count > 1 ? $"Cpu{index}." : string.Empty;
            builder.Add(
                Measurement.Text($"{prefix}Name", cpu.String("Name"), Source),
                Measurement.Number($"{prefix}Cores", cpu.UInt("NumberOfCores"), "count", Source),
                Measurement.Number($"{prefix}LogicalProcessors", cpu.UInt("NumberOfLogicalProcessors"), "count", Source),
                Measurement.Number($"{prefix}MaxClockMhz", cpu.UInt("MaxClockSpeed"), "MHz", Source),
                Measurement.Number($"{prefix}CurrentClockMhz", cpu.UInt("CurrentClockSpeed"), "MHz", Source),
                Measurement.Number($"{prefix}LoadPercent", cpu.UShort("LoadPercentage"), "%", Source),
                Measurement.Text($"{prefix}Status", cpu.String("Status"), Source));
            index++;
        }

        return Completed;
    }
}
