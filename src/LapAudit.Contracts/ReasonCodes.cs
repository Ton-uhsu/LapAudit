namespace LapAudit.Contracts;

/// <summary>
/// Reason codes carried alongside a non-happy status so the UI and the report can
/// explain *why* a value is missing instead of showing a bare dash.
/// </summary>
public static class ReasonCodes
{
    public const string AccessDenied = "ACCESS_DENIED";
    public const string ElevationRequired = "ELEVATION_REQUIRED";
    public const string NotSupportedByOs = "NOT_SUPPORTED_BY_OS";
    public const string HardwareAbsent = "HARDWARE_ABSENT";
    public const string ProviderUnavailable = "PROVIDER_UNAVAILABLE";
    public const string SensorNotExposed = "SENSOR_NOT_EXPOSED";
    public const string Timeout = "TIMEOUT";
    public const string PermissionDeniedByPolicy = "PERMISSION_DENIED_BY_POLICY";
    public const string InvalidData = "INVALID_DATA";
    public const string SkippedByOperator = "SKIPPED_BY_OPERATOR";
    public const string NotApplicable = "NOT_APPLICABLE";
    public const string UnexpectedFailure = "UNEXPECTED_FAILURE";
    public const string Cancelled = "CANCELLED";
    public const string InsufficientEvidence = "INSUFFICIENT_EVIDENCE";
    public const string InconsistentProviderData = "INCONSISTENT_PROVIDER_DATA";
}
