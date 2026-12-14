using System.Globalization;
using System.Security.Principal;
using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-022: antivirus/firewall presence and state. Read-only by design; anything the current
/// privilege cannot read is reported as unavailable rather than assumed healthy.
/// </summary>
public sealed class SecurityScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:SecurityCenter2 / Win32_Service";

    public SecurityScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.SecurityStatus;

    public override string RequirementId => "FR-022";

    protected override string Title => "Security status";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        AddAntivirus(builder);
        AddFirewall(builder);
        return Completed;
    }

    private static void AddAntivirus(ResultBuilder builder)
    {
        // SecurityCenter2 only exists on client SKUs; the query silently fails elsewhere.
        var products = WmiQuery.Select(
            "SELECT displayName, productState, pathToSignedProductExe FROM AntiVirusProduct",
            @"root\SecurityCenter2");

        if (products.Count == 0)
        {
            builder.Add(Measurement.Missing("AntivirusCount", ReasonCodes.ProviderUnavailable, "SecurityCenter2"));
            builder.Escalate(ResultStatus.Inconclusive);
            return;
        }

        builder.Add(Measurement.Number("AntivirusCount", products.Count, "count", "SecurityCenter2"));

        foreach (var product in products)
        {
            var state = product.UInt("productState");
            var name = product.String("displayName") ?? "unknown antivirus";
            builder.Add(Measurement.Text("Antivirus." + name, DescribeProductState(state), "SecurityCenter2"));

            // 0x10 in the high word means "enabled"; 0x00 means disabled.
            if (state is { } value && ((value >> 16) & 0xFF) != 0x10)
            {
                builder.Escalate(ResultStatus.Warning).Note($"Antivirus '{name}' does not report as enabled.");
            }
        }
    }

    private static void AddFirewall(ResultBuilder builder)
    {
        var services = WmiQuery.Select(
            "SELECT Name, State, StartMode FROM Win32_Service " +
            "WHERE Name = 'MpsSvc' OR Name = 'SharedAccess' OR Name = 'BFE'");

        if (services.Count == 0)
        {
            builder.Add(Measurement.Missing("FirewallService", ReasonCodes.ProviderUnavailable, "WMI:Win32_Service"));
            return;
        }

        foreach (var service in services)
        {
            var name = service.String("Name") ?? "unknown";
            var state = service.String("State");
            builder.Add(Measurement.Text("FirewallService." + name, state, "WMI:Win32_Service"));

            if (string.Equals(name, "MpsSvc", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(state, "Running", StringComparison.OrdinalIgnoreCase))
            {
                builder.Escalate(ResultStatus.Warning).Note("Windows Firewall service is not running.");
            }
        }
    }

    private static string DescribeProductState(uint? state)
    {
        if (state is null)
        {
            return "unknown";
        }

        var value = state.Value;
        var enabled = ((value >> 16) & 0xFF) == 0x10;
        var upToDate = ((value >> 16) & 0xFF) == 0x10 && (value & 0x10) == 0x10;
        return enabled
            ? upToDate ? "Enabled, signatures up to date" : "Enabled"
            : "Disabled";
    }
}

/// <summary>Reports whether the process can read the privileged surfaces.</summary>
public static class ElevationContext
{
    public static bool IsElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return false;
        }
    }

    public static string Describe()
    {
        var user = Environment.UserName;
        var elevated = IsElevated();
        return $"{user} ({CultureInfo.InvariantCulture.TextInfo.ToTitleCase(elevated ? "administrator" : "standard user")})";
    }
}
