using LapAudit.Contracts;
using LapAudit.Core;

namespace LapAudit.UnitTests;

public class VerdictCalculatorTests
{
    private static readonly InspectionRuleSet Rules = InspectionRuleSet.Default;

    private static InspectionResult Result(string testId, ResultStatus status) => new()
    {
        TestId = testId,
        Mode = ResultMode.Automatic,
        Status = status,
        Source = "test",
    };

    [Fact]
    public void AnyFail_IsFailed_EvenWhenOtherRequiredItemsAreMissing()
    {
        var (verdict, _) = VerdictCalculator.Calculate(
            [Result(TestIds.Keyboard, ResultStatus.Fail), Result(TestIds.Cpu, ResultStatus.Pass)],
            Rules);

        Assert.Equal(OverallVerdict.Failed, verdict);
    }

    [Fact]
    public void Error_IsFailed_BecauseTheInspectionCouldNotComplete()
    {
        var (verdict, _) = VerdictCalculator.Calculate(
            [Result(TestIds.Storage, ResultStatus.Error)],
            Rules);

        Assert.Equal(OverallVerdict.Failed, verdict);
    }

    [Fact]
    public void MissingRequiredTest_IsIncomplete_NotPassed()
    {
        // A machine where most things pass but the webcam was never tested must not be
        // reported as a clean pass; that is the core FR-073 rule.
        var results = Rules.RequiredTestIds
            .Select(id => Result(id, id == TestIds.Webcam ? ResultStatus.NotTested : ResultStatus.Pass))
            .ToList();

        var (verdict, reasons) = VerdictCalculator.Calculate(results, Rules);

        Assert.Equal(OverallVerdict.Incomplete, verdict);
        Assert.Contains(reasons, r => r.Contains(TestIds.Webcam, StringComparison.Ordinal));
    }

    [Fact]
    public void OptionalTestNotRun_DoesNotBlockAPass()
    {
        // FR-016 cooling is Should-level; an unreadable sensor must not fail the inspection.
        var results = Rules.RequiredTestIds
            .Select(id => Result(id, ResultStatus.Pass))
            .Append(Result(TestIds.Cooling, ResultStatus.NotSupported))
            .ToList();

        var (verdict, _) = VerdictCalculator.Calculate(results, Rules);

        Assert.Equal(OverallVerdict.Passed, verdict);
    }

    [Fact]
    public void WarningOnly_IsPassWithIssues()
    {
        var results = Rules.RequiredTestIds
            .Select(id => Result(id, ResultStatus.Pass))
            .Append(Result(TestIds.Battery, ResultStatus.Warning))
            .ToList();

        var (verdict, reasons) = VerdictCalculator.Calculate(results, Rules);

        Assert.Equal(OverallVerdict.PassWithIssues, verdict);
        Assert.Contains(reasons, r => r.Contains(TestIds.Battery, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AbsentRequiredResultBlocksPass()
    {
        var (verdict, _) = VerdictCalculator.Calculate([Result(TestIds.Cpu, ResultStatus.Pass)], Rules);
        Assert.Equal(OverallVerdict.Incomplete, verdict);
    }

    [Fact]
    public void EmptySession_IsIncomplete()
    {
        var (verdict, _) = VerdictCalculator.Calculate([], Rules);

        Assert.Equal(OverallVerdict.Incomplete, verdict);
    }
}
