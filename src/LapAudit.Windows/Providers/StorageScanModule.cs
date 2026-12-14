using System.Globalization;
using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>
/// FR-014: physical disks, partitions, free space and SMART/reliability counters where
/// Windows exposes them. Failure predictors are read-only; nothing here writes to a disk.
/// </summary>
public sealed class StorageScanModule : ScanModuleBase
{
    private const string SourceName = "WMI:Win32_DiskDrive";

    public StorageScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.Storage;

    public override string RequirementId => "FR-014";

    protected override string Title => "Storage";

    protected override string Source => SourceName;

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var disks = WmiQuery.Select("SELECT * FROM Win32_DiskDrive");
        if (disks.Count == 0)
        {
            builder.Status(ResultStatus.NotSupported).Reason(ReasonCodes.ProviderUnavailable);
            return Completed;
        }

        builder.Add(Measurement.Number("PhysicalDiskCount", disks.Count, "count", SourceName));

        var storage = WmiQuery.Select("SELECT Number, Size, BusType FROM MSFT_Disk",
            @"root\Microsoft\Windows\Storage");
        var index = 0;
        foreach (var disk in disks)
        {
            var prefix = disks.Count > 1 ? $"Disk{index}." : string.Empty;
            var number = disk.UInt("Index");
            var match = number.HasValue ? storage.FirstOrDefault(d => d.UInt("Number") == number) : null;
            var physicalSize = match?.Long("Size");
            var size = physicalSize is > 0 ? physicalSize : disk.Long("Size");
            var bus = match?.UInt("BusType") switch
            {
                7 => "USB", 8 => "RAID", 10 => "SAS", 11 => "SATA", 17 => "NVMe", _ => null
            };
            var status = disk.String("Status");

            builder.Add(
                Measurement.Text($"{prefix}Model", disk.String("Model"), SourceName),
                Measurement.Text($"{prefix}Serial", disk.String("SerialNumber"), SourceName),
                Measurement.Text($"{prefix}InterfaceType", bus ?? disk.String("InterfaceType"),
                    bus != null ? "MSFT_Disk" : SourceName),
                Measurement.Number($"{prefix}Partitions", disk.UInt("Partitions"), "count", SourceName),
                Measurement.Text($"{prefix}MediaType", disk.String("MediaType"), SourceName),
                Measurement.Number($"{prefix}SizeBytes", size, "bytes", physicalSize is > 0 ? "MSFT_Disk" : SourceName),
                Measurement.Text($"{prefix}Status", status, SourceName),
                Measurement.Text($"{prefix}FirmwareRevision", disk.String("FirmwareRevision"), SourceName));

            // Win32_DiskDrive.Status is "OK" or an error string; anything else is a warning.
            if (status is not null && !status.Equals("OK", StringComparison.OrdinalIgnoreCase))
            {
                builder.Escalate(ResultStatus.Warning);
                builder.Note($"Disk {index} reports status '{status}'.");
            }

            index++;
        }

        AddVolumeUsage(builder);
        AddReliabilityCounters(builder);

        return Completed;
    }

    private void AddVolumeUsage(ResultBuilder builder)
    {
        var volumes = WmiQuery.Select("SELECT * FROM Win32_LogicalDisk WHERE DriveType = 3");
        var systemDrive = Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\');

        foreach (var volume in volumes)
        {
            var deviceId = volume.String("DeviceID");
            var size = volume.Long("Size");
            var free = volume.Long("FreeSpace");
            if (deviceId is null || size is null or <= 0)
            {
                continue;
            }

            var prefix = $"Volume{deviceId.Replace(":", string.Empty)}.";
            var freePercent = free.HasValue ? free.Value * 100.0 / size.Value : (double?)null;

            builder.Add(
                Measurement.Text($"{prefix}Name", volume.String("VolumeName"), "WMI:Win32_LogicalDisk"),
                Measurement.Number($"{prefix}SizeBytes", size, "bytes", "WMI:Win32_LogicalDisk"),
                Measurement.Number($"{prefix}FreeBytes", free, "bytes", "WMI:Win32_LogicalDisk"),
                Measurement.Number($"{prefix}FreePercent", freePercent, "%", "WMI:Win32_LogicalDisk"));

            if (freePercent is not null && freePercent < Rules.FreeSpaceWarnPercent &&
                string.Equals(deviceId, systemDrive, StringComparison.OrdinalIgnoreCase))
            {
                builder.Escalate(ResultStatus.Warning);
                builder.Note($"System volume {deviceId} has {freePercent.Value.ToString("F1", CultureInfo.InvariantCulture)}% free.");
            }
        }
    }

    private static void AddReliabilityCounters(ResultBuilder builder)
    {
        // Get-StorageReliabilityCounter equivalent; not present on all controllers, so a
        // failure here must not invalidate the inventory above.
        var counters = WmiQuery.Select(
            "SELECT * FROM MSFT_StorageReliabilityCounter",
            @"root\Microsoft\Windows\Storage");
        if (counters.Count == 0)
        {
            builder.Add(Measurement.Missing("ReliabilityCounters", ReasonCodes.ProviderUnavailable, "MSFT_StorageReliabilityCounter"));
            return;
        }

        var index = 0;
        foreach (var counter in counters)
        {
            var prefix = counters.Count > 1 ? $"Reliability{index}." : "Reliability.";
            builder.Add(
                Measurement.Number($"{prefix}TemperatureC", counter.UInt("Temperature"), "C", "MSFT_StorageReliabilityCounter"),
                Measurement.Number($"{prefix}WearPercent", counter.UInt("Wear"), "%", "MSFT_StorageReliabilityCounter"),
                Measurement.Number($"{prefix}PowerOnHours", counter.Long("PowerOnHours"), "hours", "MSFT_StorageReliabilityCounter"),
                Measurement.Number($"{prefix}ReadErrorsUncorrected", counter.Long("ReadErrorsUncorrected"), "count", "MSFT_StorageReliabilityCounter"),
                Measurement.Number($"{prefix}WriteErrorsUncorrected", counter.Long("WriteErrorsUncorrected"), "count", "MSFT_StorageReliabilityCounter"));
            index++;
        }
    }
}
