namespace LapAudit.Contracts;

/// <summary>
/// A single observed value. <see cref="NumericValue"/> stays null unless
/// <see cref="Availability"/> is <see cref="ValueAvailability.Measured"/>.
/// </summary>
public sealed record Measurement
{
    public required string Name { get; init; }

    /// <summary>Human-readable rendering, e.g. "Samsung SSD 980 PRO 1TB".</summary>
    public string? DisplayValue { get; init; }

    public double? NumericValue { get; init; }

    public string? Unit { get; init; }

    /// <summary>Named provider that produced the reading, e.g. "WMI:Win32_Battery".</summary>
    public string? Source { get; init; }

    public ValueAvailability Availability { get; init; } = ValueAvailability.Measured;

    public string? ReasonCode { get; init; }

    public static Measurement Text(string name, string? value, string? source = null) => new()
    {
        Name = name,
        DisplayValue = value,
        Availability = string.IsNullOrWhiteSpace(value) ? ValueAvailability.Unknown : ValueAvailability.Measured,
        Source = source,
    };

    public static Measurement Number(string name, double? value, string? unit = null, string? source = null) => new()
    {
        Name = name,
        NumericValue = value,
        Unit = unit,
        Availability = value.HasValue ? ValueAvailability.Measured : ValueAvailability.Unknown,
        Source = source,
    };

    public static Measurement Missing(string name, string reasonCode, string? source = null) => new()
    {
        Name = name,
        Availability = ValueAvailability.Unavailable,
        ReasonCode = reasonCode,
        Source = source,
    };
}
