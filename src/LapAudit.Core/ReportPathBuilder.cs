using System.Globalization;
using System.Text;

namespace LapAudit.Core;

/// <summary>
/// Builds folder names for <c>Reports/&lt;device&gt;/</c>. OEM placeholders and blank
/// serials must not become the device identity, so the fallback uses the model string and
/// a stable hash instead (see docs/guides/portable-release.md).
/// </summary>
public static class ReportPathBuilder
{
    private static readonly string[] PlaceholderSerials =
    [
        "to be filled by o.e.m.",
        "default string",
        "system serial number",
        "none",
        "n/a",
        "not specified",
        "not applicable",
        "unknown",
        "0",
        "123456789",
        "abcdef",
    ];

    public static bool IsUsableSerial(string? serial) => !IsPlaceholder(serial);

    /// <summary>
    /// True for blank values and the placeholder strings OEMs ship in SMBIOS. These must
    /// never become part of the device identity, or every such machine would share one
    /// report folder and silently overwrite the previous inspection.
    /// </summary>
    public static bool IsPlaceholder(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var trimmed = value.Trim();
        return PlaceholderSerials.Any(p =>
            string.Equals(trimmed, p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Folder-safe device identifier: <c>{manufacturer}-{model}[-{serial}]</c>, lowercased,
    /// with unsafe characters collapsed to a single dash. Never empty.
    /// </summary>
    public static string BuildDeviceFolderName(string? manufacturer, string? model, string? serial)
    {
        var parts = new List<string>(3);
        Add(parts, manufacturer);
        Add(parts, model);

        if (IsUsableSerial(serial))
        {
            Add(parts, serial!.Trim());
        }

        var name = string.Join('-', parts);
        if (name.Length == 0)
        {
            name = "unknown-device";
        }

        return name.Length > 96 ? name[..96].TrimEnd('-') : name;

        static void Add(List<string> parts, string? value)
        {
            if (ReportPathBuilder.IsPlaceholder(value))
            {
                return;
            }

            var cleaned = Sanitize(value);
            if (cleaned.Length > 0)
            {
                parts.Add(cleaned);
            }
        }
    }

    /// <summary>
    /// Folder name for one session. Timestamp is local time, sortable, and paired with the
    /// session id so two runs in the same second cannot collide (FR-003, FR-076).
    /// </summary>
    public static string BuildSessionFolderName(DateTimeOffset startedAt, string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var stamp = startedAt.ToLocalTime().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var shortId = sessionId.Length > 8 ? sessionId[..8] : sessionId;
        return $"{stamp}-{Sanitize(shortId)}";
    }

    private static string Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(value.Length);
        var lastWasDash = false;

        foreach (var c in value.Trim())
        {
            var isSafe = !invalid.Contains(c) && c is not '/' and not '\\' and not ':' and not '*' and not '?'
                and not '"' and not '<' and not '>' and not '|';
            if (!isSafe)
            {
                if (!lastWasDash)
                {
                    builder.Append('-');
                    lastWasDash = true;
                }
            }
            else if (char.IsWhiteSpace(c))
            {
                if (!lastWasDash)
                {
                    builder.Append('-');
                    lastWasDash = true;
                }
            }
            else
            {
                builder.Append(char.ToLowerInvariant(c));
                lastWasDash = false;
            }
        }

        return builder.ToString().Trim('-');
    }
}
