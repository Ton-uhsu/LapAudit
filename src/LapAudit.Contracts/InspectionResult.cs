namespace LapAudit.Contracts;

/// <summary>
/// One inspection item result. <see cref="TestId"/> is a stable identifier that the
/// ruleset keys off; <see cref="Status"/> plus <see cref="ReasonCode"/> must be
/// consistent (see ResultInvariants).
/// </summary>
public sealed record InspectionResult
{
    public required string TestId { get; init; }

    /// <summary>Display label shown in Review and report.</summary>
    public string? Title { get; init; }

    /// <summary>Requirement traceability, e.g. "FR-015".</summary>
    public string? RequirementId { get; init; }

    public required ResultMode Mode { get; init; }

    public required ResultStatus Status { get; init; }

    /// <summary>Machinery that produced the reading; "Operator" for manual steps.</summary>
    public required string Source { get; init; }

    public IReadOnlyList<Measurement> Measurements { get; init; } = [];

    public string? Notes { get; init; }

    public string? ReasonCode { get; init; }

    /// <summary>Version of the rule/threshold set used to derive <see cref="Status"/>.</summary>
    public string? RuleVersion { get; init; }

    public DateTimeOffset RecordedAt { get; init; } = DateTimeOffset.UtcNow;
}
