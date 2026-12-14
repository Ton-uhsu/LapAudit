namespace LapAudit.Contracts;

/// <summary>
/// Outcome of a single inspection item. Mirrors the vocabulary fixed in
/// docs/contracts/inspection-report.md; do not add members without updating that contract.
/// </summary>
public enum ResultStatus
{
    Pass,
    Fail,
    Warning,
    NotTested,
    NotSupported,
    Error,
    Inconclusive,
}

/// <summary>Who produced the result.</summary>
public enum ResultMode
{
    Automatic,
    Manual,
}

/// <summary>Aggregate verdict for a whole session.</summary>
public enum OverallVerdict
{
    Passed,
    PassWithIssues,
    Failed,
    Incomplete,
}

/// <summary>
/// Whether a measurement actually carries a reading. A measured zero must never be
/// confused with a missing value: <see cref="Measured"/> with <c>NumericValue = 0</c>
/// is a real reading, while <see cref="Unavailable"/> keeps the value null.
/// </summary>
public enum ValueAvailability
{
    Measured,
    Unavailable,
    Unknown,
}

/// <summary>How well a scan module can run on the current machine.</summary>
public enum CapabilityStatus
{
    Available,
    PartiallyAvailable,
    Unavailable,
}

/// <summary>Privilege a module needs before it can produce trustworthy readings.</summary>
public enum RequiredPrivilege
{
    StandardUser,
    Administrator,
    OemDriver,
}
