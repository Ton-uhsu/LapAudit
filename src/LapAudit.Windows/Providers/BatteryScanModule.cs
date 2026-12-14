using System.Globalization;
using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Native;
using LapAudit.Windows.Wmi;
namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-015: battery design/full-charge capacity, charge state and cycle count.
/// Health ratio is only computed when both capacities are valid and comparable; a high
/// ratio is not a battery load test (see docs/contracts/inspection-report.md).
/// </summary>
public sealed class BatteryScanModule : ScanModuleBase
{
    public BatteryScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Battery;

    public override string RequirementId => "FR-015";

    protected override string Title => "Battery";

    protected override string Source => "WindowsBatteryApi";

    public override Task<CapabilityRecord> DetectCapabilityAsync(CancellationToken cancellationToken)
    {
        var wmiBatteries = WmiQuery.Select("SELECT * FROM Win32_Battery");
        var nativeBatteries = BatteryNative.ReadBatteries();

        return Task.FromResult(new CapabilityRecord
        {
            ModuleId = ModuleId,
            Status = nativeBatteries.Count > 0 || wmiBatteries.Count > 0
                ? CapabilityStatus.Available
                : CapabilityStatus.Unavailable,
            RequiredPrivilege = RequiredPrivilege.StandardUser,
            ReasonCode = nativeBatteries.Count == 0 && wmiBatteries.Count == 0 ? ReasonCodes.HardwareAbsent : null,
            Detail = nativeBatteries.Count == 0 && wmiBatteries.Count == 0
                ? "No battery device was enumerated; this machine may be a desktop or use a battery driver that blocks standard-user access."
                : null,
        });
    }

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var native = BatteryNative.ReadBatteries();
        var wmiBatteries = WmiQuery.Select("SELECT * FROM Win32_Battery");

        if (native.Count == 0 && wmiBatteries.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported)
                .Reason(ReasonCodes.HardwareAbsent)
                .Note("No battery device enumerated (desktop, or the battery class driver is not accessible).");
            return Completed;
        }

        if (native.Count == 0)
        {
            AddWmiFallback(builder, wmiBatteries);
            return Completed;
        }

        builder.Add(Measurement.Number("BatteryCount", native.Count, "count", Source));

        var index = 0;
        foreach (var battery in native)
        {
            var prefix = native.Count > 1 ? $"Battery{index}." : string.Empty;
            var healthPercent = battery.HealthRatio is { } ratio ? ratio * 100.0 : (double?)null;

            builder.Add(
                Measurement.Number($"{prefix}DesignCapacityMWh", PositiveOrNull(battery.DesignedCapacityMWh), "mWh", Source),
                Measurement.Number($"{prefix}FullChargeCapacityMWh", PositiveOrNull(battery.FullChargedCapacityMWh), "mWh", Source),
                Measurement.Number($"{prefix}RemainingCapacityMWh", battery.PowerState.HasValue && battery.RemainingCapacityMWh != uint.MaxValue ? battery.RemainingCapacityMWh : null, "mWh", Source),
                healthPercent is null
                    ? Measurement.Missing($"{prefix}HealthPercent", ReasonCodes.SensorNotExposed, Source)
                    : Measurement.Number($"{prefix}HealthPercent", healthPercent, "%", Source),
                battery.ChargePercent is null
                    ? Measurement.Missing($"{prefix}ChargePercent", ReasonCodes.SensorNotExposed, Source)
                    : Measurement.Number($"{prefix}ChargePercent", battery.ChargePercent, "%", Source),
                battery.CycleCount > 0
                    ? Measurement.Number($"{prefix}CycleCount", battery.CycleCount, "count", Source)
                    : Measurement.Missing($"{prefix}CycleCount", ReasonCodes.SensorNotExposed, Source),
                Measurement.Text($"{prefix}PowerSource", DescribePower(battery), Source),
                Measurement.Number($"{prefix}PowerStateFlags", (uint?)battery.PowerState, "flags", Source),
                Measurement.Number($"{prefix}VoltageMv", PositiveOrNull(battery.VoltageMv), "mV", Source),
                Measurement.Number($"{prefix}RateMw", battery.PowerState.HasValue && battery.RateMw != int.MinValue ? battery.RateMw : null, "mW", Source));

            if (!battery.PowerState.HasValue)
                builder.Escalate(ResultStatus.Inconclusive).Reason(ReasonCodes.ProviderUnavailable)
                    .Note("Battery status could not be read.");
            AddAcCrossCheck(builder, battery);

            if (healthPercent is { } health)
            {
                if (health < Rules.BatteryWearFailRatio * 100.0)
                {
                    builder.Escalate(ResultStatus.Fail)
                        .Note($"Battery health {health.ToString("F1", CultureInfo.InvariantCulture)}% is below the failure threshold.");
                }
                else if (health < Rules.BatteryWearWarnRatio * 100.0)
                {
                    builder.Escalate(ResultStatus.Warning)
                        .Note($"Battery health {health.ToString("F1", CultureInfo.InvariantCulture)}% is below the warning threshold.");
                }
            }
            else
            {
                builder.Escalate(ResultStatus.Inconclusive)
                    .Reason(ReasonCodes.InsufficientEvidence)
                    .Note("Capacity values were not both reported, so battery health cannot be estimated.");
            }

            index++;
        }

        return Completed;
    }

    private static void AddAcCrossCheck(ResultBuilder builder, BatteryNative.BatteryReading battery)
    {
        var acOnline = PowerStatusNative.IsAcOnline();
        if (acOnline is null)
        {
            return;
        }

        builder.Add(Measurement.Text("AcLineStatus", acOnline.Value ? "AC connected" : "On battery", "GetSystemPowerStatus"));

        // OEM battery drivers are known to misreport the power-state bits. Rather than
        // silently pick one source, record the disagreement and leave the result open.
        if (battery.PowerState.HasValue && battery.AcOnline != acOnline.Value)
        {
            builder.Escalate(ResultStatus.Inconclusive)
                .Reason(ReasonCodes.InconsistentProviderData)
                .Note(
                    $"The battery driver reports AC {(battery.AcOnline ? "connected" : "disconnected")} " +
                    $"while Windows reports {(acOnline.Value ? "AC connected" : "on battery")}. " +
                    "Confirm the charger state with the guided charger test.");
        }
    }

    private static void AddWmiFallback(ResultBuilder builder, IReadOnlyList<System.Management.ManagementObject> wmiBatteries)
    {
        builder.Add(Measurement.Number("BatteryCount", wmiBatteries.Count, "count", "WMI:Win32_Battery"));

        var index = 0;
        foreach (var battery in wmiBatteries)
        {
            var prefix = wmiBatteries.Count > 1 ? $"Battery{index}." : string.Empty;
            builder.Add(
                Measurement.Text($"{prefix}Name", battery.String("Name"), "WMI:Win32_Battery"),
                Measurement.Text($"{prefix}DeviceId", battery.String("DeviceID"), "WMI:Win32_Battery"),
                Measurement.Text($"{prefix}Chemistry", battery.UShort("Chemistry")?.ToString(CultureInfo.InvariantCulture), "WMI:Win32_Battery"),
                Measurement.Number($"{prefix}EstimatedChargeRemainingPercent", battery.UShort("EstimatedChargeRemaining"), "%", "WMI:Win32_Battery"),
                Measurement.Number($"{prefix}DesignVoltageMv", battery.UInt("DesignVoltage"), "mV", "WMI:Win32_Battery"),
                Measurement.Text($"{prefix}BatteryStatus", DescribeWmiStatus(battery.UShort("BatteryStatus")), "WMI:Win32_Battery"));
            index++;
        }

        // WMI alone never reports design/full-charge capacity, so health must not be guessed.
        builder.Escalate(ResultStatus.Inconclusive)
            .Reason(ReasonCodes.InsufficientEvidence)
            .Note("Only the WMI battery class was readable; design and full-charge capacity were unavailable.");
    }

    private static string DescribePower(BatteryNative.BatteryReading battery)
    {
        if (battery.Charging)
        {
            return "Charging";
        }

        if (battery.Discharging)
        {
            return "Discharging";
        }

        return battery.AcOnline ? "AC connected" : "Unknown";
    }

    private static string? DescribeWmiStatus(ushort? status) => status switch
    {
        1 => "Discharging",
        2 => "AC connected",
        3 => "Fully charged",
        4 => "Low",
        5 => "Critical",
        6 => "Charging",
        7 => "Charging (high)",
        8 => "Charging (low)",
        9 => "Charging (critical)",
        _ => null,
    };

    private static double? PositiveOrNull(uint value) => value is > 0 and < uint.MaxValue ? value : null;
}
