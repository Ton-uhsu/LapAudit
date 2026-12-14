using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace LapAudit.Windows.Native;

/// <summary>
/// Battery device information via the Windows battery class driver
/// (docs/decisions/ADR-001-windows-stack.md: SetupAPI + battery IOCTL, with the
/// <c>powercfg /batteryreport</c> output as a documented comparison reference).
/// </summary>
public static partial class BatteryNative
{
    private static readonly Guid BatteryInterfaceClass = new("72631E54-78A4-11D0-BCF7-00AA00B7B32A");

    private const uint DigcfPresent = 0x02;
    private const uint DigcfDeviceInterface = 0x10;

    private const uint GenericRead = 0x80000000;
    private const uint FileShareReadWrite = 0x00000003;
    private const uint OpenExisting = 3;

    // CTL_CODE(FILE_DEVICE_BATTERY = 0x29, function, METHOD_BUFFERED = 0, FILE_READ_ACCESS = 1)
    private const uint IoctlBatteryQueryTag = 0x294040;
    private const uint IoctlBatteryQueryInformation = 0x294044;
    private const uint IoctlBatteryQueryStatus = 0x29404C;

    private const uint BatteryInformationLevel = 0;
    private const uint BatteryStatusWaitTimeoutMs = 1000;

    // BATTERY_STATUS.PowerState bits, per the Windows battery-information reference.
    private const uint BatteryDischarging = 0x00000001;
    private const uint BatteryCharging = 0x00000002;
    private const uint BatteryPowerOnLine = 0x00000004;
    private const uint BatteryCritical = 0x00000008;

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDeviceInterfaceData
    {
        public uint Size;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public nint Reserved;
    }

    /// <summary>Mirrors BATTERY_INFORMATION; Chemistry is 4 bytes, not a counted string.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryInformation
    {
        public uint Capabilities;
        public byte Technology;
        public byte Reserved1;
        public byte Reserved2;
        public byte Reserved3;
        public uint Chemistry0;
        public uint DesignedCapacity;
        public uint FullChargedCapacity;
        public uint DefaultAlert1;
        public uint DefaultAlert2;
        public uint CriticalBias;
        public uint CycleCount;
    }

    /// <summary>Mirrors BATTERY_QUERY_INFORMATION.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryQueryInformation
    {
        public uint BatteryTag;
        public uint InformationLevel;
        public int AtRate;
    }

    /// <summary>Mirrors BATTERY_WAIT_STATUS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryWaitStatus
    {
        public uint BatteryTag;
        public uint Timeout;
        public uint PowerState;
        public uint LowCapacity;
        public uint HighCapacity;
    }

    /// <summary>Mirrors BATTERY_STATUS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BatteryStatus
    {
        public uint PowerState;
        public uint Capacity;
        public uint Voltage;
        public int Rate;
    }

    [LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW", SetLastError = true)]
    private static partial nint SetupDiGetClassDevs(ref Guid classGuid, nint enumerator, nint parent, uint flags);

    [LibraryImport("setupapi.dll", SetLastError = true)]
    private static partial int SetupDiEnumDeviceInterfaces(
        nint deviceInfoSet,
        nint deviceInfoData,
        ref Guid interfaceClassGuid,
        uint memberIndex,
        ref SpDeviceInterfaceData deviceInterfaceData);

    [LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW", SetLastError = true)]
    private static partial int SetupDiGetDeviceInterfaceDetail(
        nint deviceInfoSet,
        ref SpDeviceInterfaceData deviceInterfaceData,
        nint deviceInterfaceDetailData,
        uint deviceInterfaceDetailDataSize,
        out uint requiredSize,
        nint deviceInfoData);

    [LibraryImport("setupapi.dll", SetLastError = true)]
    private static partial int SetupDiDestroyDeviceInfoList(nint deviceInfoSet);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial SafeFileHandle CreateFile(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        nint securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        nint templateFile);

    [LibraryImport("kernel32.dll", EntryPoint = "DeviceIoControl", SetLastError = true)]
    private static partial int DeviceIoControl(
        SafeFileHandle device,
        uint ioControlCode,
        nint inBuffer,
        uint inBufferSize,
        nint outBuffer,
        uint outBufferSize,
        out uint bytesReturned,
        nint overlapped);

    /// <summary>Raw reading of one battery device.</summary>
    public sealed record BatteryReading
    {
        public required string DevicePath { get; init; }

        public uint DesignedCapacityMWh { get; init; }

        public uint FullChargedCapacityMWh { get; init; }

        public uint CycleCount { get; init; }

        public uint VoltageMv { get; init; }

        public int RateMw { get; init; }

        public uint RemainingCapacityMWh { get; init; }

        public bool Discharging { get; init; }

        public bool Charging { get; init; }

        public bool AcOnline { get; init; }

        public bool Critical { get; init; }

        /// <summary>Battery health estimate, only when both capacities were reported.</summary>
        public double? HealthRatio =>
            DesignedCapacityMWh > 0 && FullChargedCapacityMWh > 0
                ? (double)FullChargedCapacityMWh / DesignedCapacityMWh
                : null;

        public double? ChargePercent =>
            FullChargedCapacityMWh > 0
                ? Math.Min(100.0, RemainingCapacityMWh * 100.0 / FullChargedCapacityMWh)
                : null;
    }

    /// <summary>
    /// Enumerates every battery device the battery class driver exposes. Returns an empty
    /// list when the machine has no battery or the driver refuses access.
    /// </summary>
    public static IReadOnlyList<BatteryReading> ReadBatteries()
    {
        var readings = new List<BatteryReading>();
        var guid = BatteryInterfaceClass;
        var infoSet = SetupDiGetClassDevs(ref guid, nint.Zero, nint.Zero, DigcfPresent | DigcfDeviceInterface);
        if (infoSet == nint.Zero || infoSet == -1)
        {
            return readings;
        }

        try
        {
            for (uint index = 0; ; index++)
            {
                var interfaceData = new SpDeviceInterfaceData { Size = (uint)Marshal.SizeOf<SpDeviceInterfaceData>() };
                if (SetupDiEnumDeviceInterfaces(infoSet, nint.Zero, ref guid, index, ref interfaceData) == 0)
                {
                    break;
                }

                var path = GetDevicePath(infoSet, ref interfaceData);
                if (path is null)
                {
                    continue;
                }

                using var handle = CreateFile(path, GenericRead, FileShareReadWrite, nint.Zero, OpenExisting, 0, nint.Zero);
                if (handle.IsInvalid)
                {
                    continue;
                }

                var reading = ReadOne(handle, path);
                if (reading is not null)
                {
                    readings.Add(reading);
                }
            }
        }
        finally
        {
            _ = SetupDiDestroyDeviceInfoList(infoSet);
        }

        return readings;
    }

    private static string? GetDevicePath(nint infoSet, ref SpDeviceInterfaceData interfaceData)
    {
        _ = SetupDiGetDeviceInterfaceDetail(infoSet, ref interfaceData, nint.Zero, 0, out var required, nint.Zero);
        if (required == 0)
        {
            return null;
        }

        var buffer = Marshal.AllocHGlobal((int)required);
        try
        {
            // SP_DEVICE_INTERFACE_DETAIL_DATA_W.cbSize is 8 on x64 and 6 on x86.
            Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
            if (SetupDiGetDeviceInterfaceDetail(infoSet, ref interfaceData, buffer, required, out _, nint.Zero) == 0)
            {
                return null;
            }

            return Marshal.PtrToStringUni(buffer + 4);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static BatteryReading? ReadOne(SafeFileHandle handle, string path)
    {
        if (!TryQueryTag(handle, out var tag))
        {
            return null;
        }

        if (!TryQueryInformation(handle, tag, out var information))
        {
            return null;
        }

        var hasStatus = TryQueryStatus(handle, tag, out var status);

        return new BatteryReading
        {
            DevicePath = path,
            DesignedCapacityMWh = information.DesignedCapacity,
            FullChargedCapacityMWh = information.FullChargedCapacity,
            CycleCount = information.CycleCount,
            VoltageMv = hasStatus ? status.Voltage : 0,
            RateMw = hasStatus ? status.Rate : 0,
            RemainingCapacityMWh = hasStatus ? status.Capacity : 0,
            Discharging = hasStatus && (status.PowerState & BatteryDischarging) != 0,
            AcOnline = hasStatus && (status.PowerState & BatteryPowerOnLine) != 0,
            Charging = hasStatus && (status.PowerState & BatteryCharging) != 0,
            Critical = hasStatus && (status.PowerState & BatteryCritical) != 0,
        };
    }

    private static bool TryQueryTag(SafeFileHandle handle, out uint tag)
    {
        tag = 0;
        var timeout = (uint)BatteryStatusWaitTimeoutMs;
        var input = Marshal.AllocHGlobal(sizeof(uint));
        var output = Marshal.AllocHGlobal(sizeof(uint));
        try
        {
            Marshal.WriteInt32(input, (int)timeout);
            if (DeviceIoControl(handle, IoctlBatteryQueryTag, input, sizeof(uint), output, sizeof(uint), out var returned, nint.Zero) == 0 ||
                returned < sizeof(uint))
            {
                return false;
            }

            tag = (uint)Marshal.ReadInt32(output);
            return tag != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(input);
            Marshal.FreeHGlobal(output);
        }
    }

    private static bool TryQueryInformation(SafeFileHandle handle, uint tag, out BatteryInformation information)
    {
        information = default;
        var size = Marshal.SizeOf<BatteryInformation>();
        var input = Marshal.AllocHGlobal(Marshal.SizeOf<BatteryQueryInformation>());
        var output = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(
                new BatteryQueryInformation
                {
                    BatteryTag = tag,
                    InformationLevel = BatteryInformationLevel,
                    AtRate = 0,
                },
                input,
                false);

            if (DeviceIoControl(
                    handle,
                    IoctlBatteryQueryInformation,
                    input,
                    (uint)Marshal.SizeOf<BatteryQueryInformation>(),
                    output,
                    (uint)size,
                    out var returned,
                    nint.Zero) == 0 ||
                returned < size)
            {
                return false;
            }

            information = Marshal.PtrToStructure<BatteryInformation>(output);
            return true;
        }
        finally
        {
            Marshal.FreeHGlobal(input);
            Marshal.FreeHGlobal(output);
        }
    }

    private static bool TryQueryStatus(SafeFileHandle handle, uint tag, out BatteryStatus status)
    {
        status = default;
        var size = Marshal.SizeOf<BatteryStatus>();
        var input = Marshal.AllocHGlobal(Marshal.SizeOf<BatteryWaitStatus>());
        var output = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(
                new BatteryWaitStatus
                {
                    BatteryTag = tag,
                    Timeout = BatteryStatusWaitTimeoutMs,
                    PowerState = 0,
                    LowCapacity = 0,
                    HighCapacity = 0,
                },
                input,
                false);

            if (DeviceIoControl(
                    handle,
                    IoctlBatteryQueryStatus,
                    input,
                    (uint)Marshal.SizeOf<BatteryWaitStatus>(),
                    output,
                    (uint)size,
                    out var returned,
                    nint.Zero) == 0 ||
                returned < size)
            {
                return false;
            }

            status = Marshal.PtrToStructure<BatteryStatus>(output);
            return true;
        }
        finally
        {
            Marshal.FreeHGlobal(input);
            Marshal.FreeHGlobal(output);
        }
    }
}
