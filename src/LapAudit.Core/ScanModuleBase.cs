using LapAudit.Contracts;

namespace LapAudit.Core;

/// <summary>Base class that gives modules consistent error handling.</summary>
public abstract class ScanModuleBase : IScanModule
{
    protected ScanModuleBase(InspectionRuleSet rules)
    {
        Rules = rules;
    }

    protected InspectionRuleSet Rules { get; }

    public abstract string ModuleId { get; }

    public abstract string RequirementId { get; }

    public virtual RequiredPrivilege RequiredPrivilege => RequiredPrivilege.StandardUser;

    protected abstract string Title { get; }

    protected virtual string Source => GetType().Name;

    public virtual Task<CapabilityRecord> DetectCapabilityAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new CapabilityRecord
        {
            ModuleId = ModuleId,
            Status = CapabilityStatus.Available,
            RequiredPrivilege = RequiredPrivilege,
        });

    public Task<InspectionResult> ScanAsync(CancellationToken cancellationToken) =>
        RunGuardedAsync(cancellationToken);

    private async Task<InspectionResult> RunGuardedAsync(CancellationToken cancellationToken)
    {
        var builder = new ResultBuilder(ModuleId, ResultMode.Automatic, Source, Rules.Version)
            .Require(RequirementId, Title);

        try
        {
            await PopulateAsync(builder, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            builder.Status(ResultStatus.NotTested).Reason(ReasonCodes.Cancelled);
        }
        catch (UnauthorizedAccessException ex)
        {
            builder.Status(ResultStatus.Error).Reason(ReasonCodes.AccessDenied).Note(ex.Message);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            builder.Status(ResultStatus.Error).Reason(ReasonCodes.UnexpectedFailure).Note(ex.Message);
        }

        return builder.Build().Result;
    }

    /// <summary>
    /// Reads the values for this module. Implementations must call
    /// <see cref="ResultBuilder.Add(Measurement)"/> for every value, and
    /// <see cref="ResultBuilder.Status"/> when nothing could be read.
    /// </summary>
    protected abstract Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken);

    /// <summary>Convenience for modules that read synchronously but must return a Task.</summary>
    protected static Task Completed => Task.CompletedTask;
}
