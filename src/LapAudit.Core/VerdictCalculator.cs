using LapAudit.Contracts;

namespace LapAudit.Core;

/// <summary>
/// Derives the session verdict from individual results. Implements the guidance in
/// FR-073 / the contract doc: never present a fully-passed inspection when required
/// coverage is missing.
/// </summary>
public static class VerdictCalculator
{
    public static (OverallVerdict Verdict, IReadOnlyList<string> Reasons) Calculate(
        IEnumerable<InspectionResult> results,
        InspectionRuleSet rules)
    {
        var list = results.ToList();
        var reasons = new List<string>();

        var failed = list.Where(r => r.Status == ResultStatus.Fail).ToList();
        var errored = list.Where(r => r.Status == ResultStatus.Error).ToList();
        var warned = list.Where(r => r.Status == ResultStatus.Warning).ToList();
        var notCovered = list.Where(r => r.Status is ResultStatus.NotTested
                                              or ResultStatus.NotSupported
                                              or ResultStatus.Inconclusive).ToList();

        if (failed.Count > 0)
        {
            reasons.Add($"{failed.Count} item(s) failed: {Join(failed)}");
        }

        if (errored.Count > 0)
        {
            reasons.Add($"{errored.Count} item(s) could not be completed: {Join(errored)}");
        }

        if (failed.Count > 0 || errored.Count > 0)
        {
            return (OverallVerdict.Failed, reasons);
        }

        var missingRequired = rules.RequiredTestIds
            .Except(list.Select(r => r.TestId))
            .Union(notCovered.Select(r => r.TestId).Where(rules.RequiredTestIds.Contains))
            .ToList();

        if (missingRequired.Count > 0)
        {
            reasons.Add($"Required items had no conclusive result: {string.Join(", ", missingRequired)}");
            return (OverallVerdict.Incomplete, reasons);
        }

        if (warned.Count > 0)
        {
            reasons.Add($"{warned.Count} item(s) need attention: {Join(warned)}");
            return (OverallVerdict.PassWithIssues, reasons);
        }

        if (list.Count == 0)
        {
            reasons.Add("No inspection results were recorded.");
            return (OverallVerdict.Incomplete, reasons);
        }

        reasons.Add("All required inspections completed without failures.");
        return (OverallVerdict.Passed, reasons);

        static string Join(IReadOnlyCollection<InspectionResult> items) =>
            string.Join(", ", items.Select(r => r.Title ?? r.TestId).Distinct());
    }
}
