using LapAudit.Contracts;

namespace LapAudit.Core;

/// <summary>
/// Thresholds and required-coverage list used to derive statuses and the session verdict.
/// Bump <see cref="Version"/> whenever a threshold changes so old reports stay traceable.
/// </summary>
public sealed record InspectionRuleSet
{
    public required string Version { get; init; }

    /// <summary>
    /// Tests that must be attempted before the session may be reported as fully passed.
    /// A required test left as NotTested/NotSupported/Error/Inconclusive makes the verdict
    /// <see cref="OverallVerdict.Incomplete"/> instead of silently passing (FR-073).
    /// </summary>
    public required IReadOnlySet<string> RequiredTestIds { get; init; }

    /// <summary>Battery full-charge / design-capacity ratio below this raises a warning.</summary>
    public double BatteryWearWarnRatio { get; init; } = 0.80;

    /// <summary>Battery ratio below this raises a failure.</summary>
    public double BatteryWearFailRatio { get; init; } = 0.60;

    /// <summary>Free space on the Windows volume below this percent raises a warning.</summary>
    public double FreeSpaceWarnPercent { get; init; } = 10.0;

    public static InspectionRuleSet Default { get; } = new()
    {
        Version = "0.1",
        RequiredTestIds = new HashSet<string>(StringComparer.Ordinal)
        {
            TestIds.SystemInventory,
            TestIds.Cpu,
            TestIds.Gpu,
            TestIds.Memory,
            TestIds.Storage,
            TestIds.Battery,
            TestIds.Display,
            TestIds.DevicesAndDrivers,
            TestIds.AudioEndpoints,
            TestIds.Network,
            TestIds.DisplayPattern,
            TestIds.Keyboard,
            TestIds.Touchpad,
            TestIds.Speaker,
            TestIds.Microphone,
            TestIds.Webcam,
            TestIds.UsbPort,
            TestIds.Charger,
            TestIds.PhysicalChassis,
            TestIds.PhysicalHingeDisplay,
            TestIds.PhysicalInputsPorts,
            TestIds.PhysicalAdapterBattery,
        },
    };
}
