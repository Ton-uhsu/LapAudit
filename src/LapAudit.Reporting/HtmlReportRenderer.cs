using System.Net;
using System.Text;
using LapAudit.Contracts;

namespace LapAudit.Reporting;

/// <summary>
/// Self-contained HTML report. No external CSS, fonts, scripts or images, so the file opens
/// correctly from a USB stick with no network access (FR-075, RAW-006).
/// </summary>
public sealed class HtmlReportRenderer : IReportRenderer
{
    public string Render(InspectionReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var builder = new StringBuilder(16 * 1024);
        builder.Append("""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>
""");
        builder.Append(H(report.SessionId));
        builder.Append("""
 — LapAudit report</title>
<style>
:root { color-scheme: light dark; --bg:#f6f7f9; --card:#fff; --text:#1a1d21; --muted:#5b6470; --border:#dfe3e8;
        --pass:#1c7c4a; --fail:#b3261e; --warn:#8a6100; --skip:#5b6470; --error:#7f1d1d; }
@media (prefers-color-scheme: dark) {
  :root { --bg:#14171a; --card:#1c2024; --text:#e8eaed; --muted:#9aa4b0; --border:#2c3238;
          --pass:#4ade80; --fail:#f87171; --warn:#fbbf24; --skip:#9aa4b0; --error:#fca5a5; }
}
* { box-sizing: border-box; }
body { margin:0; padding:24px; background:var(--bg); color:var(--text);
       font:14px/1.5 "Segoe UI", system-ui, sans-serif; }
h1 { font-size:22px; margin:0 0 4px; }
h2 { font-size:16px; margin:28px 0 8px; }
.card { background:var(--card); border:1px solid var(--border); border-radius:10px; padding:16px 18px; margin-bottom:16px; }
.grid { display:grid; grid-template-columns:repeat(auto-fit,minmax(210px,1fr)); gap:10px 24px; }
.label { color:var(--muted); font-size:12px; text-transform:uppercase; letter-spacing:.04em; }
.value { font-weight:600; word-break:break-word; }
.verdict { display:inline-block; padding:4px 12px; border-radius:999px; font-weight:700; font-size:13px; border:1px solid; }
.v-PASSED { color:var(--pass); border-color:var(--pass); }
.v-PASS_WITH_ISSUES { color:var(--warn); border-color:var(--warn); }
.v-INCOMPLETE { color:var(--skip); border-color:var(--skip); }
.v-FAILED { color:var(--fail); border-color:var(--fail); }
table { width:100%; border-collapse:collapse; font-size:13px; }
th, td { text-align:left; padding:8px 10px; border-bottom:1px solid var(--border); vertical-align:top; }
th { color:var(--muted); font-weight:600; font-size:12px; text-transform:uppercase; letter-spacing:.04em; }
tr:last-child td { border-bottom:none; }
.status { font-weight:700; font-size:12px; white-space:nowrap; }
.s-PASS { color:var(--pass); } .s-FAIL { color:var(--fail); } .s-WARNING { color:var(--warn); }
.s-ERROR { color:var(--error); } .s-NOT_TESTED, .s-NOT_SUPPORTED, .s-INCONCLUSIVE { color:var(--skip); }
.mono { font-family:Consolas, "Cascadia Mono", monospace; font-size:12px; }
.measure { color:var(--muted); font-size:12px; }
ul.reasons { margin:8px 0 0; padding-left:20px; }
footer { color:var(--muted); font-size:12px; margin-top:24px; }
@media print { body { background:#fff; padding:0; } .card { break-inside:avoid; } }
</style>
</head>
<body>
""");

        builder.Append("<h1>LapAudit inspection report</h1>");
        builder.Append("<div class=\"measure\">Session <span class=\"mono\">").Append(H(report.SessionId)).Append("</span> &middot; generated ")
               .Append(H(report.FinishedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "—"))
               .Append("</div>");

        AppendSummary(builder, report);
        AppendDevice(builder, report);
        AppendCapabilities(builder, report);
        AppendResults(builder, report);

        builder.Append("<footer>LapAudit ")
               .Append(H(report.AppVersion))
               .Append(" &middot; schema ")
               .Append(H(report.SchemaVersion))
               .Append(" &middot; this report was produced offline and contains no telemetry.</footer>")
               .Append("</body></html>");

        return builder.ToString();
    }

    private static void AppendSummary(StringBuilder builder, InspectionReport report)
    {
        var counts = report.Results
            .GroupBy(r => r.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        builder.Append("<div class=\"card\"><div class=\"label\">Overall verdict</div><div style=\"margin:6px 0 12px\">");
        builder.Append("<span class=\"verdict v-").Append(report.Verdict).Append("\">").Append(report.Verdict switch
        {
            OverallVerdict.Passed => "PASSED",
            OverallVerdict.PassWithIssues => "PASS WITH ISSUES",
            OverallVerdict.Failed => "FAILED",
            _ => "INCOMPLETE",
        }).Append("</span></div>");

        if (report.VerdictReasons.Count > 0)
        {
            builder.Append("<ul class=\"reasons\">");
            foreach (var reason in report.VerdictReasons)
            {
                builder.Append("<li>").Append(H(reason)).Append("</li>");
            }

            builder.Append("</ul>");
        }

        builder.Append("</div>");

        builder.Append("<div class=\"card\"><div class=\"label\">Result counts</div><div class=\"grid\" style=\"margin-top:10px\">");
        foreach (var status in Enum.GetValues<ResultStatus>())
        {
            var count = counts.GetValueOrDefault(status);
            builder.Append("<div><div class=\"label\">").Append(status.ToString().Replace('_', ' '))
                   .Append("</div><div class=\"value s-").Append(status).Append("\">").Append(count).Append("</div></div>");
        }

        builder.Append("</div></div>");
    }

    private static void AppendDevice(StringBuilder builder, InspectionReport report)
    {
        var device = report.Device;
        builder.Append("<h2>Device</h2><div class=\"card\"><div class=\"grid\">");
        AppendField(builder, "Manufacturer", device.Manufacturer);
        AppendField(builder, "Model", device.Model);
        AppendField(builder, "Serial number", device.SerialNumber);
        AppendField(builder, "BIOS", device.BiosVersion);
        AppendField(builder, "OS", device.OsCaption);
        AppendField(builder, "OS build", device.OsBuild);
        AppendField(builder, "Architecture", device.Architecture);
        AppendField(builder, "Technician", report.Operator.TechnicianId);
        AppendField(builder, "Asset tag", report.Operator.AssetTag);
        AppendField(builder, "Location", report.Operator.Location);
        AppendField(builder, "Notes", report.Operator.Notes);
        AppendField(builder, "Started", report.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
        AppendField(builder, "Finished", report.FinishedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
        builder.Append("</div></div>");
    }

    private static void AppendCapabilities(StringBuilder builder, InspectionReport report)
    {
        if (report.Capabilities.Count == 0)
        {
            return;
        }

        builder.Append("<h2>Capabilities</h2><div class=\"card\"><table><thead><tr>")
               .Append("<th>Module</th><th>Status</th><th>Privilege</th><th>Detail</th>")
               .Append("</tr></thead><tbody>");

        foreach (var capability in report.Capabilities)
        {
            builder.Append("<tr><td class=\"mono\">").Append(H(capability.ModuleId))
                   .Append("</td><td>").Append(H(capability.Status.ToString()))
                   .Append("</td><td>").Append(H(capability.RequiredPrivilege.ToString()))
                   .Append("</td><td class=\"measure\">").Append(H(capability.Detail ?? capability.ReasonCode ?? string.Empty))
                   .Append("</td></tr>");
        }

        builder.Append("</tbody></table></div>");
    }

    private static void AppendResults(StringBuilder builder, InspectionReport report)
    {
        builder.Append("<h2>Results</h2><div class=\"card\"><table><thead><tr>")
               .Append("<th style=\"width:9em\">Status</th><th>Test</th><th>Readings</th><th>Notes</th>")
               .Append("</tr></thead><tbody>");

        foreach (var result in report.Results)
        {
            builder.Append("<tr><td class=\"status s-").Append(result.Status).Append("\">")
                   .Append(result.Status.ToString().Replace('_', ' '))
                   .Append(result.Mode == ResultMode.Manual ? "<div class=\"measure\">manual</div>" : "<div class=\"measure\">automatic</div>")
                   .Append("</td><td>");

            builder.Append("<div class=\"value\">").Append(H(result.Title ?? result.TestId)).Append("</div>");
            builder.Append("<div class=\"measure mono\">").Append(H(result.TestId));
            if (result.RequirementId is not null)
            {
                builder.Append(" &middot; ").Append(H(result.RequirementId));
            }

            if (result.RuleVersion is not null)
            {
                builder.Append(" &middot; rules ").Append(H(result.RuleVersion));
            }

            builder.Append("<br>").Append(H(result.Source)).Append(" &middot; ")
                .Append(H(result.RecordedAt.ToString("yyyy-MM-dd HH:mm:ss zzz")));
            builder.Append("</div></td><td>");

            foreach (var measurement in result.Measurements)
            {
                builder.Append("<div class=\"measure\">");
                builder.Append("<span class=\"label\" style=\"display:inline;font-size:11px\">").Append(H(measurement.Name)).Append("</span>");
                builder.Append(": ").Append(H(FormatMeasurement(measurement)));
                if (!string.IsNullOrEmpty(measurement.Source))
                    builder.Append(" · ").Append(H(measurement.Source));
                builder.Append("</div>");
            }

            builder.Append("</td><td>");
            if (result.ReasonCode is not null)
            {
                builder.Append("<div class=\"measure mono\">").Append(H(result.ReasonCode)).Append("</div>");
            }

            if (result.Notes is not null)
            {
                builder.Append("<div class=\"measure\">").Append(H(result.Notes)).Append("</div>");
            }

            builder.Append("</td></tr>");
        }

        builder.Append("</tbody></table></div>");
    }

    private static string FormatMeasurement(Measurement measurement) => measurement.Availability switch
    {
        ValueAvailability.Measured when measurement.NumericValue is not null =>
            measurement.Unit is null
                ? measurement.NumericValue.Value.ToString("0.##")
                : $"{measurement.NumericValue.Value:0.##} {measurement.Unit}",
        ValueAvailability.Measured => measurement.DisplayValue ?? "—",
        _ => $"unavailable ({measurement.ReasonCode ?? "unknown"})",
    };

    private static void AppendField(StringBuilder builder, string label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        builder.Append("<div><div class=\"label\">").Append(H(label))
               .Append("</div><div class=\"value\">").Append(H(value)).Append("</div></div>");
    }

    private static string H(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
