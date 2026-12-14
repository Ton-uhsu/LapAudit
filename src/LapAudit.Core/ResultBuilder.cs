using LapAudit.Contracts;

namespace LapAudit.Core;

/// <summary>
/// Helper that keeps every module's result shape identical: a status, a source, the
/// measurements that were actually read, a reason code when something could not be read,
/// and the rule version used to decide the status.
/// </summary>
public sealed class ResultBuilder
{
    private readonly string _testId;
    private readonly ResultMode _mode;
    private readonly string _source;
    private readonly string _ruleVersion;
    private readonly List<Measurement> _measurements = [];
    private readonly List<string> _notes = [];
    private ResultStatus _status = ResultStatus.Pass;
    private string? _reasonCode;
    private string? _requirementId;
    private string? _title;

    public ResultBuilder(string testId, ResultMode mode, string source, string ruleVersion)
    {
        _testId = testId;
        _mode = mode;
        _source = source;
        _ruleVersion = ruleVersion;
    }

    public ResultBuilder Require(string requirementId, string title)
    {
        _requirementId = requirementId;
        _title = title;
        return this;
    }

    public ResultBuilder Add(Measurement measurement)
    {
        _measurements.Add(measurement);
        return this;
    }

    public ResultBuilder Add(params Measurement[] measurements)
    {
        _measurements.AddRange(measurements);
        return this;
    }

    public ResultBuilder Note(string note)
    {
        if (!string.IsNullOrWhiteSpace(note))
        {
            _notes.Add(note);
        }

        return this;
    }

    public ResultBuilder Reason(string reasonCode)
    {
        _reasonCode = reasonCode;
        return this;
    }

    /// <summary>Raise the status, never lower it: the most severe status wins.</summary>
    public ResultBuilder Escalate(ResultStatus status)
    {
        if (Severity(status) > Severity(_status))
        {
            _status = status;
        }

        return this;
    }

    public ResultBuilder Status(ResultStatus status)
    {
        _status = status;
        return this;
    }

    public BuilderOutcome Build() => new(
        new InspectionResult
        {
            TestId = _testId,
            Title = _title,
            RequirementId = _requirementId,
            Mode = _mode,
            Status = _status,
            Source = _source,
            Measurements = _measurements,
            Notes = _notes.Count == 0 ? null : string.Join(" ", _notes),
            ReasonCode = _reasonCode,
            RuleVersion = _ruleVersion,
            RecordedAt = DateTimeOffset.UtcNow,
        },
        _measurements.Count(m => m.Availability == ValueAvailability.Unavailable));

    private static int Severity(ResultStatus status) => status switch
    {
        ResultStatus.NotSupported => 1,
        ResultStatus.NotTested => 2,
        ResultStatus.Inconclusive => 3,
        ResultStatus.Warning => 4,
        ResultStatus.Error => 5,
        ResultStatus.Fail => 6,
        _ => 0,
    };
}

/// <summary>Result plus the count of measurements that could not be read.</summary>
public readonly record struct BuilderOutcome(InspectionResult Result, int UnavailableMeasurements);
