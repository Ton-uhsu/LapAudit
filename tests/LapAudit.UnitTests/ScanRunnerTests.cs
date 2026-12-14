using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Diagnostics.Engine;

namespace LapAudit.UnitTests;

public class ScanRunnerTests
{
    private sealed class StubModule(
        string id,
        CapabilityStatus capability,
        Func<InspectionResult> scan,
        TimeSpan? delay = null) : IScanModule
    {
        public string ModuleId => id;

        public string RequirementId => "FR-999";

        public RequiredPrivilege RequiredPrivilege => RequiredPrivilege.StandardUser;

        public Task<CapabilityRecord> DetectCapabilityAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CapabilityRecord
            {
                ModuleId = id,
                Status = capability,
                ReasonCode = capability == CapabilityStatus.Unavailable ? ReasonCodes.HardwareAbsent : null,
            });

        public async Task<InspectionResult> ScanAsync(CancellationToken cancellationToken)
        {
            if (delay is { } d)
            {
                await Task.Delay(d, cancellationToken);
            }

            return scan();
        }
    }

    private static InspectionResult Ok(string id) => new()
    {
        TestId = id,
        Mode = ResultMode.Automatic,
        Status = ResultStatus.Pass,
        Source = "stub",
    };

    [Fact]
    public async Task UnavailableModule_BecomesNotSupported_WithoutScanning()
    {
        var scanned = false;
        var runner = new ScanRunner(
            [
                new StubModule(TestIds.Cooling, CapabilityStatus.Unavailable, () =>
                {
                    scanned = true;
                    return Ok(TestIds.Cooling);
                }),
            ],
            InspectionRuleSet.Default);

        var outcomes = await runner.RunAsync();

        Assert.False(scanned);
        Assert.Equal(ResultStatus.NotSupported, outcomes[0].Result.Status);
        Assert.Equal(ReasonCodes.HardwareAbsent, outcomes[0].Result.ReasonCode);
    }

    [Fact]
    public async Task ThrowingModule_DoesNotStopTheRestOfTheScan()
    {
        var runner = new ScanRunner(
            [
                new StubModule(TestIds.Cpu, CapabilityStatus.Available, () => throw new InvalidOperationException("boom")),
                new StubModule(TestIds.Memory, CapabilityStatus.Available, () => Ok(TestIds.Memory)),
            ],
            InspectionRuleSet.Default);

        var outcomes = await runner.RunAsync();

        Assert.Equal(2, outcomes.Count);
        Assert.Equal(ResultStatus.Error, outcomes[0].Result.Status);
        Assert.Equal(ReasonCodes.UnexpectedFailure, outcomes[0].Result.ReasonCode);
        Assert.Equal(ResultStatus.Pass, outcomes[1].Result.Status);
    }

    [Fact]
    public async Task SlowModule_IsReportedAsTimeout_AndTheScanContinues()
    {
        var runner = new ScanRunner(
            [
                new StubModule(TestIds.Storage, CapabilityStatus.Available, () => Ok(TestIds.Storage), TimeSpan.FromSeconds(5)),
                new StubModule(TestIds.Network, CapabilityStatus.Available, () => Ok(TestIds.Network)),
            ],
            InspectionRuleSet.Default);

        var outcomes = await runner.RunAsync(perModuleTimeout: TimeSpan.FromMilliseconds(50));

        Assert.Equal(ResultStatus.Error, outcomes[0].Result.Status);
        Assert.Equal(ReasonCodes.Timeout, outcomes[0].Result.ReasonCode);
        Assert.Equal(ResultStatus.Pass, outcomes[1].Result.Status);
    }

    [Fact]
    public async Task Cancellation_IsPropagatedToTheCaller()
    {
        var runner = new ScanRunner(
            [new StubModule(TestIds.Cpu, CapabilityStatus.Available, () => Ok(TestIds.Cpu))],
            InspectionRuleSet.Default);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runner.RunAsync(cancellationToken: cts.Token));
    }
}
