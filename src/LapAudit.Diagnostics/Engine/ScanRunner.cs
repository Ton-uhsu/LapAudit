using LapAudit.Contracts;
using LapAudit.Core;

namespace LapAudit.Diagnostics.Engine;

/// <summary>What one module produced during a scan, plus timing.</summary>
public sealed record ModuleScanOutcome(
    string ModuleId,
    InspectionResult Result,
    CapabilityRecord Capability,
    TimeSpan Duration);

/// <summary>Progress reported while a scan runs, so the UI can stay responsive (NFR-009).</summary>
public sealed record ScanProgress(int Completed, int Total, string ModuleId, string Title);

/// <summary>
/// Runs scan modules in order with per-module isolation: a module that fails, times out or
/// is unsupported never stops the rest of the scan (NFR-004, NFR-009).
/// </summary>
public sealed class ScanRunner
{
    private readonly IReadOnlyList<IScanModule> _modules;
    private readonly InspectionRuleSet _rules;

    public ScanRunner(IEnumerable<IScanModule> modules, InspectionRuleSet rules)
    {
        _modules = modules.ToList();
        _rules = rules;
    }

    public InspectionRuleSet Rules => _rules;

    public IReadOnlyList<IScanModule> Modules => _modules;

    public async Task<IReadOnlyList<ModuleScanOutcome>> RunAsync(
        IProgress<ScanProgress>? progress = null,
        TimeSpan? perModuleTimeout = null,
        CancellationToken cancellationToken = default)
    {
        var timeout = perModuleTimeout ?? TimeSpan.FromSeconds(30);
        var outcomes = new List<ModuleScanOutcome>(_modules.Count);
        var completed = 0;

        foreach (var module in _modules)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new ScanProgress(completed, _modules.Count, module.ModuleId, module.ModuleId));

            var startedAt = DateTimeOffset.UtcNow;
            var capability = await DetectCapabilitySafelyAsync(module, timeout, cancellationToken).ConfigureAwait(false);

            InspectionResult result;
            if (capability.ReasonCode == ReasonCodes.Timeout)
            {
                result = Failure(module, ResultStatus.Error, ReasonCodes.Timeout, "Capability check timed out.");
            }
            else if (capability.Status == CapabilityStatus.Unavailable)
            {
                result = new InspectionResult
                {
                    TestId = module.ModuleId,
                    RequirementId = module.RequirementId,
                    Mode = ResultMode.Automatic,
                    Status = ResultStatus.NotSupported,
                    Source = module.GetType().Name,
                    ReasonCode = capability.ReasonCode ?? ReasonCodes.HardwareAbsent,
                    Notes = capability.Detail,
                    RuleVersion = _rules.Version,
                };
            }
            else
            {
                result = await ScanSafelyAsync(module, timeout, cancellationToken).ConfigureAwait(false);
            }

            outcomes.Add(new ModuleScanOutcome(
                module.ModuleId,
                result,
                capability,
                DateTimeOffset.UtcNow - startedAt));

            completed++;
        }

        progress?.Report(new ScanProgress(completed, _modules.Count, "done", "Scan complete"));
        return outcomes;
    }

    private static async Task<CapabilityRecord> DetectCapabilitySafelyAsync(
        IScanModule module,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(() => module.DetectCapabilityAsync(cancellationToken), cancellationToken)
                .WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return new CapabilityRecord
            {
                ModuleId = module.ModuleId,
                Status = CapabilityStatus.Unavailable,
                RequiredPrivilege = module.RequiredPrivilege,
                ReasonCode = ex is TimeoutException ? ReasonCodes.Timeout : ReasonCodes.UnexpectedFailure,
                Detail = ex.Message,
            };
        }
    }

    private async Task<InspectionResult> ScanSafelyAsync(
        IScanModule module,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        try
        {
            var token = timeoutSource.Token;
            return await Task.Run(() => module.ScanAsync(token), token).WaitAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failure(module, ResultStatus.Error, ReasonCodes.Timeout,
                $"Module did not finish within {timeout.TotalSeconds:F0}s.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return Failure(module, ResultStatus.Error, ReasonCodes.UnexpectedFailure, ex.Message);
        }
    }

    private InspectionResult Failure(IScanModule module, ResultStatus status, string reasonCode, string message) => new()
    {
        TestId = module.ModuleId,
        RequirementId = module.RequirementId,
        Mode = ResultMode.Automatic,
        Status = status,
        Source = module.GetType().Name,
        ReasonCode = reasonCode,
        Notes = message,
        RuleVersion = _rules.Version,
    };
}
