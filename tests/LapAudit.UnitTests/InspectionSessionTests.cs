using LapAudit.Contracts;
using LapAudit.Core;

namespace LapAudit.UnitTests;

public class InspectionSessionTests
{
    private static InspectionResult Pass(string testId) => new()
    {
        TestId = testId,
        Mode = ResultMode.Automatic,
        Status = ResultStatus.Pass,
        Source = "test",
    };

    private static DeviceIdentity Device => new()
    {
        Manufacturer = "HP",
        Model = "Victus",
        ReportFolderName = "hp-victus",
    };

    [Fact]
    public void ReRecordingTheSameTest_KeepsOnlyTheLatestResult()
    {
        var session = new InspectionSession("sid", DateTimeOffset.UtcNow);
        session.Record(Pass(TestIds.Keyboard));

        session.Record(new InspectionResult
        {
            TestId = TestIds.Keyboard,
            Mode = ResultMode.Manual,
            Status = ResultStatus.Fail,
            Source = "Operator",
            Notes = "key 7 does not register",
        });

        Assert.Single(session.Results);
        Assert.Equal(ResultStatus.Fail, session.GetResult(TestIds.Keyboard)!.Status);
    }

    [Fact]
    public void RecordingAfterFinalize_Throws_BecauseTheReportIsFrozen()
    {
        var session = new InspectionSession("sid", DateTimeOffset.UtcNow);
        session.Record(Pass(TestIds.Cpu));
        session.FinalizeReport(Device, "0.1.0", InspectionRuleSet.Default, DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() => session.Record(Pass(TestIds.Memory)));
    }

    [Fact]
    public void FinalizeTwice_Throws()
    {
        var session = new InspectionSession("sid", DateTimeOffset.UtcNow);
        session.Record(Pass(TestIds.Cpu));
        session.FinalizeReport(Device, "0.1.0", InspectionRuleSet.Default, DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() =>
            session.FinalizeReport(Device, "0.1.0", InspectionRuleSet.Default, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void FinalizeReport_OrdersResultsAndCopiesCapabilities()
    {
        var session = new InspectionSession("sid", DateTimeOffset.UtcNow);
        session.Record(Pass("ZZZ_TEST"));
        session.Record(Pass("AAA"));
        session.RecordCapability(new CapabilityRecord
        {
            ModuleId = TestIds.Cpu,
            Status = CapabilityStatus.Available,
        });

        var report = session.FinalizeReport(Device, "0.1.0", new InspectionRuleSet
        {
            Version = "test",
            RequiredTestIds = new HashSet<string>(StringComparer.Ordinal),
        }, DateTimeOffset.UtcNow);

        Assert.Equal(["AAA", "ZZZ_TEST"], report.Results.Select(r => r.TestId));
        Assert.Single(report.Capabilities);
        Assert.NotNull(report.FinishedAt);
    }

    [Fact]
    public void RecordCapability_ReplacesTheEntryForTheSameModule()
    {
        var session = new InspectionSession("sid", DateTimeOffset.UtcNow);
        session.RecordCapability(new CapabilityRecord { ModuleId = TestIds.Gpu, Status = CapabilityStatus.Unavailable });
        session.RecordCapability(new CapabilityRecord { ModuleId = TestIds.Gpu, Status = CapabilityStatus.Available });

        Assert.Single(session.Capabilities);
        Assert.Equal(CapabilityStatus.Available, session.Capabilities[0].Status);
    }
}
