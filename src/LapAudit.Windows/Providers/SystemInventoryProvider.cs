using LapAudit.Contracts;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>FR-002 / FR-010: machine identity from SMBIOS-backed WMI classes.</summary>
public sealed class SystemInventoryProvider : ISystemInventoryProvider
{
    public DeviceIdentity ReadIdentity()
    {
        var system = WmiQuery.Select("SELECT * FROM Win32_ComputerSystem").FirstOrDefault();
        var bios = WmiQuery.Select("SELECT * FROM Win32_BIOS").FirstOrDefault();
        var os = WmiQuery.Select("SELECT * FROM Win32_OperatingSystem").FirstOrDefault();
        var enclosure = WmiQuery.Select("SELECT * FROM Win32_SystemEnclosure").FirstOrDefault();

        var manufacturer = system?.String("Manufacturer") ?? bios?.String("Manufacturer");
        var model = system?.String("Model");
        var serial = bios?.String("SerialNumber") ?? enclosure?.String("SerialNumber");
        var uuid = Native.NativeMethods.TryReadSystemUuid();

        var fields = new List<Measurement>
        {
            Measurement.Text("Manufacturer", manufacturer, "WMI:Win32_ComputerSystem"),
            Measurement.Text("Model", model, "WMI:Win32_ComputerSystem"),
            serial is null
                ? Measurement.Missing("SerialNumber", ReasonCodes.ProviderUnavailable, "WMI:Win32_BIOS")
                : Measurement.Text("SerialNumber", serial, "WMI:Win32_BIOS"),
            Measurement.Text("SystemUuid", uuid, "SMBIOS"),
            Measurement.Text("BiosVersion", bios?.String("SMBIOSBIOSVersion"), "WMI:Win32_BIOS"),
            Measurement.Text("BiosReleaseDate", bios?.String("ReleaseDate"), "WMI:Win32_BIOS"),
            Measurement.Text("MachineName", Environment.MachineName, "Environment"),
        };

        return new DeviceIdentity
        {
            Manufacturer = manufacturer,
            Model = model,
            SerialNumber = serial,
            ReportFolderName = Core.ReportPathBuilder.BuildDeviceFolderName(manufacturer, model, serial),
            OsCaption = os?.String("Caption"),
            OsVersion = os?.String("Version"),
            OsBuild = os?.String("BuildNumber"),
            Architecture = os?.String("OSArchitecture"),
            BiosVersion = bios?.String("SMBIOSBIOSVersion"),
            Fields = fields,
        };
    }
}

public interface ISystemInventoryProvider
{
    DeviceIdentity ReadIdentity();
}
