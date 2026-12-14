using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>FR-020: Wi-Fi, Ethernet and Bluetooth adapters with link state.</summary>
public sealed class NetworkScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:Win32_NetworkAdapter";

    public NetworkScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Network;

    public override string RequirementId => "FR-020";

    protected override string Title => "Network adapters";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        // PhysicalAdapter filters out VPN/tunnel adapters that confuse the count.
        var adapters = WmiQuery.Select(
            "SELECT * FROM Win32_NetworkAdapter WHERE PhysicalAdapter = TRUE");

        if (adapters.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported).Reason(ReasonCodes.ProviderUnavailable);
            return Completed;
        }

        var wifi = adapters.Where(a => a.UShort("AdapterTypeID") == 9 ||
                                       (a.String("Name")?.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase) ?? false) ||
                                       (a.String("Name")?.Contains("Wireless", StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        var ethernet = adapters.Where(a => a.UShort("AdapterTypeID") == 0 &&
                                           !(a.String("Name")?.Contains("Wi-Fi", StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        var bluetooth = adapters.Where(a => a.String("Name")?.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) ?? false).ToList();
        var connected = adapters.Where(a => a.Bool("NetConnectionStatus") == true ||
                                            a.UShort("NetConnectionStatus") == 2).ToList();

        builder.Add(
            Measurement.Number("PhysicalAdapterCount", adapters.Count, "count", SourceName),
            Measurement.Number("WifiAdapterCount", wifi.Count, "count", SourceName),
            Measurement.Number("EthernetAdapterCount", ethernet.Count, "count", SourceName),
            Measurement.Number("BluetoothAdapterCount", bluetooth.Count, "count", SourceName),
            Measurement.Number("ConnectedAdapterCount", connected.Count, "count", SourceName));

        foreach (var adapter in adapters)
        {
            var name = adapter.String("Name") ?? "unknown";
            var status = adapter.UShort("NetConnectionStatus") is { } code ? DescribeConnection(code) : null;
            builder.Add(Measurement.Text("Adapter." + name, status ?? adapter.String("Status"), SourceName));
        }

        if (wifi.Count == 0 && ethernet.Count == 0)
        {
            builder.Escalate(ResultStatus.Warning).Note("No Wi-Fi or Ethernet adapter was enumerated.");
        }

        return Completed;
    }

    private static string DescribeConnection(ushort code) => code switch
    {
        0 => "Disconnected",
        1 => "Connecting",
        2 => "Connected",
        3 => "Disconnecting",
        4 => "Hardware not present",
        5 => "Hardware disabled",
        6 => "Hardware malfunction",
        7 => "Media disconnected",
        8 => "Authenticating",
        9 => "Authentication succeeded",
        10 => "Authentication failed",
        11 => "Invalid address",
        12 => "Credentials required",
        _ => "Unknown",
    };
}
