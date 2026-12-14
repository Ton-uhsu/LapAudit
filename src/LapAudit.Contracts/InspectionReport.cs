namespace LapAudit.Contracts;

/// <summary>
/// Root document written to <c>Reports/&lt;device&gt;/&lt;timestamp-session&gt;/report.json</c>.
/// </summary>
public sealed record InspectionReport
{
    public string SchemaVersion { get; init; } = "0.1";

    public required string AppVersion { get; init; }

    public required string SessionId { get; init; }

    public required DeviceIdentity Device { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }

    public required OverallVerdict Verdict { get; init; }

    /// <summary>Why the verdict came out this way; shown above the result table.</summary>
    public IReadOnlyList<string> VerdictReasons { get; init; } = [];

    public IReadOnlyList<CapabilityRecord> Capabilities { get; init; } = [];

    public IReadOnlyList<InspectionResult> Results { get; init; } = [];

    /// <summary>Operator-entered fields that are not themselves results.</summary>
    public OperatorContext Operator { get; init; } = new();
}

/// <summary>Optional session metadata the technician may fill in (FR-004).</summary>
public sealed record OperatorContext
{
    public string? TechnicianId { get; init; }

    public string? AssetTag { get; init; }

    public string? Location { get; init; }

    public string? Notes { get; init; }
}

/// <summary>What a module could actually do on this machine, and why not when it could not.</summary>
public sealed record CapabilityRecord
{
    public required string ModuleId { get; init; }

    public required CapabilityStatus Status { get; init; }

    public RequiredPrivilege RequiredPrivilege { get; init; } = RequiredPrivilege.StandardUser;

    public string? ReasonCode { get; init; }

    public string? Detail { get; init; }
}
