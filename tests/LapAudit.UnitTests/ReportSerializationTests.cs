using LapAudit.Contracts;

namespace LapAudit.UnitTests;

public class ReportSerializationTests
{
    private static InspectionReport CreateReport() => new()
    {
        AppVersion = "0.1.0",
        SessionId = "session-abc",
        StartedAt = new DateTimeOffset(2026, 12, 14, 6, 54, 9, TimeSpan.Zero),
        FinishedAt = new DateTimeOffset(2026, 12, 14, 6, 55, 0, TimeSpan.Zero),
        Verdict = OverallVerdict.PassWithIssues,
        VerdictReasons = ["1 item(s) need attention: Battery"],
        Device = new DeviceIdentity
        {
            Manufacturer = "HP",
            Model = "Victus",
            ReportFolderName = "hp-victus-serial",
        },
        Results =
        [
            new InspectionResult
            {
                TestId = TestIds.Battery,
                Title = "Battery",
                Mode = ResultMode.Automatic,
                Status = ResultStatus.Warning,
                Source = "WindowsBatteryApi",
                Measurements =
                [
                    Measurement.Number("DesignCapacityMWh", 70070, "mWh"),
                    Measurement.Number("HealthPercent", 78.4, "%"),
                    Measurement.Number("MeasuredZero", 0, "count"),
                    Measurement.Missing("CycleCount", ReasonCodes.SensorNotExposed),
                ],
            },
        ],
        Capabilities =
        [
            new CapabilityRecord
            {
                ModuleId = TestIds.Battery,
                Status = CapabilityStatus.Available,
                RequiredPrivilege = RequiredPrivilege.StandardUser,
            },
        ],
    };

    [Fact]
    public void Enums_AreWrittenInUpperSnakeCase_AsTheContractRequires()
    {
        var json = ReportJsonContext.SerializeReport(CreateReport());

        Assert.Contains("\"status\": \"WARNING\"", json, StringComparison.Ordinal);
        Assert.Contains("\"mode\": \"AUTOMATIC\"", json, StringComparison.Ordinal);
        Assert.Contains("\"verdict\": \"PASS_WITH_ISSUES\"", json, StringComparison.Ordinal);
        Assert.Contains("\"availability\": \"MEASURED\"", json, StringComparison.Ordinal);
        Assert.Contains(ReasonCodes.SensorNotExposed, json, StringComparison.Ordinal);
    }

    [Fact]
    public void MeasuredZero_IsDistinguishableFromMissingValue()
    {
        var json = ReportJsonContext.SerializeReport(CreateReport());

        Assert.Contains("\"numericValue\": 0", json, StringComparison.Ordinal);

        // A missing reading must carry no numeric value at all, so nobody can read it as 0.
        var report = ReportJsonContext.DeserializeReport(json);
        var missing = Assert.Single(report!.Results[0].Measurements,
            m => m.Name == "CycleCount");

        Assert.Equal(ValueAvailability.Unavailable, missing.Availability);
        Assert.Null(missing.NumericValue);
        Assert.Equal(ReasonCodes.SensorNotExposed, missing.ReasonCode);
    }

    [Fact]
    public void SerializeAndDeserialize_RoundTripsTheWholeDocument()
    {
        var original = CreateReport();

        var round = ReportJsonContext.DeserializeReport(ReportJsonContext.SerializeReport(original));

        Assert.NotNull(round);
        Assert.Equal(original.SessionId, round.SessionId);
        Assert.Equal(original.Verdict, round.Verdict);
        Assert.Equal(original.Results.Count, round.Results.Count);
        Assert.Equal(original.Results[0].Measurements.Count, round.Results[0].Measurements.Count);
        Assert.Equal(original.Capabilities[0].ModuleId, round.Capabilities[0].ModuleId);
    }

    [Fact]
    public void NullMeasurements_AreOmitted_RatherThanSerializedAsNull()
    {
        var json = ReportJsonContext.SerializeReport(CreateReport());

        Assert.DoesNotContain("\"notes\": null", json, StringComparison.Ordinal);
    }
}
