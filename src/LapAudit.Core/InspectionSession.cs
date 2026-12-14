using LapAudit.Contracts;

namespace LapAudit.Core;

/// <summary>
/// Holds the results of one inspection run. Operators may re-run a test and revise notes
/// up until the session is finalised (FR-074); only the latest result per test id is kept.
/// </summary>
public sealed class InspectionSession
{
    private readonly Dictionary<string, InspectionResult> _results = new(StringComparer.Ordinal);
    private readonly List<CapabilityRecord> _capabilities = [];

    public InspectionSession(string sessionId, DateTimeOffset startedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        SessionId = sessionId;
        StartedAt = startedAt;
    }

    public string SessionId { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset? FinishedAt { get; private set; }

    public bool IsFinalized => FinishedAt.HasValue;

    public OperatorContext Operator { get; set; } = new();

    public IReadOnlyCollection<InspectionResult> Results => _results.Values;

    public IReadOnlyList<CapabilityRecord> Capabilities => _capabilities;

    public void RecordCapability(CapabilityRecord capability)
    {
        var existing = _capabilities.FindIndex(c => c.ModuleId == capability.ModuleId);
        if (existing >= 0)
        {
            _capabilities[existing] = capability;
        }
        else
        {
            _capabilities.Add(capability);
        }
    }

    /// <summary>Stores the latest result for a test id, replacing any earlier attempt.</summary>
    public void Record(InspectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (IsFinalized)
        {
            throw new InvalidOperationException(
                "Session is finalised; create a new inspection before recording further results.");
        }

        _results[result.TestId] = result;
    }

    public InspectionResult? GetResult(string testId) =>
        _results.TryGetValue(testId, out var result) ? result : null;

    public InspectionReport FinalizeReport(
        DeviceIdentity device,
        string appVersion,
        InspectionRuleSet rules,
        DateTimeOffset finishedAt)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(rules);

        if (IsFinalized)
        {
            throw new InvalidOperationException("Session has already been finalised.");
        }

        var (verdict, reasons) = VerdictCalculator.Calculate(_results.Values, rules);
        FinishedAt = finishedAt;

        return new InspectionReport
        {
            AppVersion = appVersion,
            SessionId = SessionId,
            Device = device,
            StartedAt = StartedAt,
            FinishedAt = finishedAt,
            Verdict = verdict,
            VerdictReasons = reasons,
            Capabilities = _capabilities.ToList(),
            Results = _results.Values
                .OrderBy(r => r.TestId, StringComparer.Ordinal)
                .ToList(),
            Operator = Operator,
        };
    }
}
