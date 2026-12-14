namespace LapAudit.Contracts;

/// <summary>
/// Identity of the machine under inspection. Any field may be null when the OEM leaves
/// it blank or the provider cannot read it; a placeholder serial must never be trusted.
/// </summary>
public sealed record DeviceIdentity
{
    public string? Manufacturer { get; init; }

    public string? Model { get; init; }

    public string? SerialNumber { get; init; }

    /// <summary>Sanitised folder-safe identifier used for the report path.</summary>
    public required string ReportFolderName { get; init; }

    public string? OsCaption { get; init; }

    public string? OsVersion { get; init; }

    public string? OsBuild { get; init; }

    public string? Architecture { get; init; }

    public string? BiosVersion { get; init; }

    public IReadOnlyList<Measurement> Fields { get; init; } = [];
}
