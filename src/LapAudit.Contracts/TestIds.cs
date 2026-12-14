namespace LapAudit.Contracts;

/// <summary>
/// Stable test identifiers. Rules, reports and the UI key off these strings, so they must
/// never be renamed once a release has shipped reports.
/// </summary>
public static class TestIds
{
    // System & device identity (FR-002, FR-010)
    public const string SystemInventory = "SYSTEM_INVENTORY";

    // Automatic scan modules (FR-011 .. FR-023)
    public const string Cpu = "CPU";
    public const string Gpu = "GPU";
    public const string Memory = "MEMORY";
    public const string Storage = "STORAGE";
    public const string Battery = "BATTERY";
    public const string BatteryCapacity = "BATTERY_CAPACITY";
    public const string Cooling = "COOLING";
    public const string Display = "DISPLAY";
    public const string DevicesAndDrivers = "DEVICES_AND_DRIVERS";
    public const string AudioEndpoints = "AUDIO_ENDPOINTS";
    public const string NetworkCheck = "NETWORK_CHECK";
    public const string Network = "NETWORK";
    public const string WindowsHealth = "WINDOWS_HEALTH";
    public const string SecurityStatus = "SECURITY_STATUS";

    // Guided hardware tests (FR-030 .. FR-041)
    public const string DisplayPattern = "DISPLAY_PATTERN";
    public const string Keyboard = "KEYBOARD";
    public const string Touchpad = "TOUCHPAD";
    public const string Speaker = "SPEAKER_LEFT_RIGHT";
    public const string Microphone = "MICROPHONE";
    public const string Webcam = "WEBCAM";
    public const string UsbPort = "USB_PORT";
    public const string Charger = "CHARGER";
    public const string ExternalDisplay = "EXTERNAL_DISPLAY";
    public const string AudioJack = "AUDIO_JACK";
    public const string BluetoothWifi = "BLUETOOTH_WIFI";
    public const string EthernetSdReader = "ETHERNET_SD_READER";

    // Physical inspection (FR-050 .. FR-054)
    public const string PhysicalChassis = "PHYSICAL_CHASSIS";
    public const string PhysicalHingeDisplay = "PHYSICAL_HINGE_DISPLAY";
    public const string PhysicalInputsPorts = "PHYSICAL_INPUTS_PORTS";
    public const string PhysicalAdapterBattery = "PHYSICAL_ADAPTER_BATTERY";

    // Ordered module list used for report layout and scan ordering.
    public static readonly IReadOnlyList<string> AutomaticScanOrder =
    [
        SystemInventory,
        Cpu,
        Gpu,
        Memory,
        Storage,
        Battery,
        Cooling,
        Display,
        DevicesAndDrivers,
        AudioEndpoints,
        Network,
        WindowsHealth,
        SecurityStatus,
    ];
}
