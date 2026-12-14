using System.Runtime.InteropServices;

namespace LapAudit.Windows.Native;

/// <summary>
/// <c>GetSystemPowerStatus</c>: the cheapest cross-check for AC line state. OEM battery
/// drivers sometimes set <c>BATTERY_DISCHARGING</c> while the machine is on AC, so the
/// report needs a second opinion before it claims the charger is disconnected.
/// </summary>
public static partial class PowerStatusNative
{
    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte AcLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemPowerStatus(out SystemPowerStatus status);

    /// <summary>Null when the call fails; otherwise true when AC is connected.</summary>
    public static bool? IsAcOnline()
    {
        try
        {
            return GetSystemPowerStatus(out var status) && status.AcLineStatus != 255
                ? status.AcLineStatus == 1
                : null;
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
    }

    public static byte? BatteryLifePercent()
    {
        try
        {
            if (GetSystemPowerStatus(out var status) && status.BatteryFlag != 128 && status.BatteryLifePercent != 255)
            {
                return status.BatteryLifePercent;
            }

            return null;
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
    }
}
