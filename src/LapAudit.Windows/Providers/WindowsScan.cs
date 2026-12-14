using LapAudit.Core;

namespace LapAudit.Windows.Providers;

public static class WindowsScan
{
    public static IScanModule[] CreateModules(InspectionRuleSet rules) =>
        [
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
        ];
}
