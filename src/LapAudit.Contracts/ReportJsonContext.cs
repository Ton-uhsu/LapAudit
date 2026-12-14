using System.Text.Json;
using System.Text.Json.Serialization;

namespace LapAudit.Contracts;

/// <summary>
/// Serialization contract for the report document. Source-generated so the portable
/// build stays trim/AOT friendly and the on-disk shape cannot drift silently.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(InspectionReport))]
[JsonSerializable(typeof(InspectionResult))]
[JsonSerializable(typeof(DeviceIdentity))]
[JsonSerializable(typeof(CapabilityRecord))]
[JsonSerializable(typeof(Measurement))]
public partial class ReportJsonContext : JsonSerializerContext
{
    private static readonly Lazy<JsonSerializerOptions> Cached = new(CreateOptions);

    public static JsonSerializerOptions SerializerOptions => Cached.Value;

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = Default,
        };
        options.Converters.Add(new UpperSnakeCaseEnumConverter<ResultStatus>());
        options.Converters.Add(new UpperSnakeCaseEnumConverter<ResultMode>());
        options.Converters.Add(new UpperSnakeCaseEnumConverter<OverallVerdict>());
        options.Converters.Add(new UpperSnakeCaseEnumConverter<ValueAvailability>());
        options.Converters.Add(new UpperSnakeCaseEnumConverter<CapabilityStatus>());
        options.Converters.Add(new UpperSnakeCaseEnumConverter<RequiredPrivilege>());
        return options;
    }

    public static string SerializeReport(InspectionReport report) =>
        JsonSerializer.Serialize(report, SerializerOptions);

    public static InspectionReport? DeserializeReport(string json) =>
        JsonSerializer.Deserialize<InspectionReport>(json, SerializerOptions);
}
