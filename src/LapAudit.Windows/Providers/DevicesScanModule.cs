using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-018: PnP enumeration and devices with a problem code. Config manager error codes are
/// translated to a short meaning so the report explains *why* a device is degraded.
/// </summary>
public sealed class DevicesScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:Win32_PnPEntity";

    public DevicesScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.DevicesAndDrivers;

    public override string RequirementId => "FR-018";

    protected override string Title => "Devices & drivers";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var devices = WmiQuery.Select("SELECT * FROM Win32_PnPEntity");
        if (devices.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported).Reason(ReasonCodes.ProviderUnavailable);
            return Completed;
        }

        builder.Add(Measurement.Number("PnpDeviceCount", devices.Count, "count", SourceName));

        var problemDevices = devices
            .Where(d => d.UShort("ConfigManagerErrorCode") is { } code && code != 0)
            .ToList();

        builder.Add(Measurement.Number("ProblemDeviceCount", problemDevices.Count, "count", SourceName));

        foreach (var device in problemDevices)
        {
            var code = device.UShort("ConfigManagerErrorCode")!.Value;
            var name = device.String("Name") ?? device.String("DeviceID") ?? "unknown device";

            // Code 22 = disabled by user, 28 = no driver installed, 10 = cannot start.
            builder.Add(Measurement.Text($"Problem.{name}", $"Code {code}: {DescribeCode(code)}", SourceName));

            if (code is 22 or 28 or 10)
            {
                builder.Escalate(ResultStatus.Warning);
            }
            else
            {
                builder.Escalate(ResultStatus.Warning);
            }
        }

        if (problemDevices.Count > 0)
        {
            builder.Note($"{problemDevices.Count} device(s) reported a config manager error code.");
        }

        return Completed;
    }

    private static string DescribeCode(ushort code) => code switch
    {
        1 => "device not configured correctly",
        3 => "driver corrupted or out of memory",
        10 => "device cannot start",
        12 => "not enough free resources",
        14 => "device needs to be restarted",
        18 => "drivers need to be reinstalled",
        19 => "registry configuration is corrupt",
        21 => "Windows is removing the device",
        22 => "device is disabled",
        24 => "device is not present or has a problem",
        28 => "drivers for this device are not installed",
        31 => "device is not working properly",
        32 => "driver for this device was disabled",
        37 => "driver failed to initialise",
        43 => "device reported a failure",
        45 => "device is not currently connected",
        _ => "device reported a problem",
    };
}
