using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>FR-013: total/available RAM plus per-module slot details where reported.</summary>
public sealed class MemoryScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:Win32_PhysicalMemory";

    public MemoryScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Memory;

    public override string RequirementId => "FR-013";

    protected override string Title => "Memory";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var computer = WmiQuery.Select("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem").FirstOrDefault();
        var os = WmiQuery.Select("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem").FirstOrDefault();
        var modules = WmiQuery.Select("SELECT * FROM Win32_PhysicalMemory");

        if (computer is null && os is null && modules.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported).Reason(ReasonCodes.ProviderUnavailable);
            return Completed;
        }

        if (computer?.Long("TotalPhysicalMemory") is { } total)
        {
            builder.Add(Measurement.Number("TotalPhysicalMemoryBytes", total, "bytes", "WMI:Win32_ComputerSystem"));
        }

        if (os?.Long("FreePhysicalMemory") is { } freeKb)
        {
            builder.Add(Measurement.Number("FreePhysicalMemoryBytes", freeKb * 1024.0, "bytes", "WMI:Win32_OperatingSystem"));
        }

        if (os?.Long("TotalVisibleMemorySize") is { } visibleKb)
        {
            builder.Add(Measurement.Number("TotalVisibleMemoryBytes", visibleKb * 1024.0, "bytes", "WMI:Win32_OperatingSystem"));
        }

        if (modules.Count == 0)
        {
            builder.Add(Measurement.Missing("ModuleCount", ReasonCodes.SensorNotExposed, SourceName));
            return Completed;
        }

        builder.Add(Measurement.Number("ModuleCount", modules.Count, "count", SourceName));

        var index = 0;
        foreach (var module in modules)
        {
            var prefix = modules.Count > 1 ? $"Module{index}." : string.Empty;
            builder.Add(
                Measurement.Text($"{prefix}BankLabel", module.String("BankLabel"), SourceName),
                Measurement.Text($"{prefix}DeviceLocator", module.String("DeviceLocator"), SourceName),
                Measurement.Text($"{prefix}Manufacturer", module.String("Manufacturer"), SourceName),
                Measurement.Text($"{prefix}PartNumber", module.String("PartNumber"), SourceName),
                Measurement.Number($"{prefix}CapacityBytes", module.Long("Capacity"), "bytes", SourceName),
                Measurement.Number($"{prefix}SpeedMhz", module.UInt("Speed"), "MHz", SourceName),
                Measurement.Number($"{prefix}ConfiguredClockSpeedMhz", module.UInt("ConfiguredClockSpeed"), "MHz", SourceName),
                Measurement.Number($"{prefix}FormFactor", module.UShort("FormFactor"), null, SourceName));
            index++;
        }

        return Completed;
    }
}
