using System.Management;

namespace LapAudit.Windows.Wmi;

/// <summary>
/// Thin, exception-safe wrapper over <see cref="ManagementObjectSearcher"/>.
/// WMI failures are common on locked-down or OEM-stripped machines, so every helper
/// returns an empty result instead of throwing.
/// </summary>
public static class WmiQuery
{
    public static IReadOnlyList<ManagementObject> Select(string query, string? scope = null)
    {
        try
        {
            using var searcher = scope is null
                ? new ManagementObjectSearcher(query)
                : new ManagementObjectSearcher(scope, query);
            using var collection = searcher.Get();

            var items = new List<ManagementObject>();
            foreach (ManagementObject item in collection)
            {
                items.Add(item);
            }

            return items;
        }
        catch (ManagementException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return [];
        }
    }

    public static string? String(this ManagementObject obj, string property)
    {
        try
        {
            var text = obj[property]?.ToString()?.Trim();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch (ManagementException)
        {
            return null;
        }
    }

    public static long? Long(this ManagementObject obj, string property)
    {
        try
        {
            var value = obj[property];
            return value is null ? null : Convert.ToInt64(value);
        }
        catch (ManagementException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
        catch (InvalidCastException)
        {
            return null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    public static uint? UInt(this ManagementObject obj, string property)
    {
        var value = obj.Long(property);
        return value is >= 0 and <= uint.MaxValue ? (uint)value.Value : null;
    }

    public static ushort? UShort(this ManagementObject obj, string property)
    {
        var value = obj.Long(property);
        return value is >= 0 and <= ushort.MaxValue ? (ushort)value.Value : null;
    }

    public static bool? Bool(this ManagementObject obj, string property)
    {
        try
        {
            var value = obj[property];
            return value switch
            {
                null => null,
                bool b => b,
                string s when bool.TryParse(s, out var parsed) => parsed,
                _ => Convert.ToInt64(value) != 0,
            };
        }
        catch (ManagementException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
        catch (InvalidCastException)
        {
            return null;
        }
    }
}
