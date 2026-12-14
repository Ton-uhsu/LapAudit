using LapAudit.Contracts;
using LapAudit.Core;
using LapAudit.Windows.Wmi;

namespace LapAudit.Windows.Providers;

/// <summary>FR-019: audio endpoints, camera devices, keyboards and pointing devices.</summary>
public sealed class InputAudioScanModule : ScanModuleBase
{
    public InputAudioScanModule(InspectionRuleSet rules) : base(rules)
    {
    }

    public override string ModuleId => TestIds.AudioEndpoints;

    public override string RequirementId => "FR-019";

    protected override string Title => "Audio, camera & input devices";

    protected override string Source => "WMI:Win32_SoundDevice / Win32_PnPEntity";

    protected override Task PopulateAsync(ResultBuilder builder, CancellationToken cancellationToken)
    {
        var sound = WmiQuery.Select("SELECT * FROM Win32_SoundDevice");
        var cameras = WmiQuery.Select(
            "SELECT Name, Status, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPClass = 'Camera' OR PNPClass = 'Image' OR Name LIKE '%Camera%'");
        var keyboards = WmiQuery.Select("SELECT * FROM Win32_Keyboard");
        var pointing = WmiQuery.Select("SELECT * FROM Win32_PointingDevice");

        builder.Add(
            Measurement.Number("SoundDeviceCount", sound.Count, "count", "WMI:Win32_SoundDevice"),
            Measurement.Number("CameraDeviceCount", cameras.Count, "count", "WMI:Win32_PnPEntity"),
            Measurement.Number("KeyboardCount", keyboards.Count, "count", "WMI:Win32_Keyboard"),
            Measurement.Number("PointingDeviceCount", pointing.Count, "count", "WMI:Win32_PointingDevice"));

        foreach (var device in sound)
        {
            builder.Add(Measurement.Text("Audio." + (device.String("Name") ?? "unknown"), device.String("Status"), "WMI:Win32_SoundDevice"));
        }

        foreach (var camera in cameras)
        {
            builder.Add(Measurement.Text("Camera." + (camera.String("Name") ?? "unknown"), camera.String("Status"), "WMI:Win32_PnPEntity"));
        }

        foreach (var keyboard in keyboards)
        {
            builder.Add(Measurement.Text("Keyboard." + (keyboard.String("Description") ?? "unknown"), keyboard.String("Status"), "WMI:Win32_Keyboard"));
        }

        foreach (var device in pointing)
        {
            builder.Add(Measurement.Text("Pointing." + (device.String("Description") ?? "unknown"), device.String("Status"), "WMI:Win32_PointingDevice"));
        }

        if (sound.Count == 0)
        {
            builder.Add(Measurement.Missing("SoundDeviceCount", ReasonCodes.SensorNotExposed, "WMI:Win32_SoundDevice"));
            builder.Escalate(ResultStatus.Warning).Note("No audio device was enumerated by WMI.");
        }

        if (cameras.Count == 0)
        {
            builder.Note("No camera device was enumerated; the guided webcam test remains available if Windows exposes one.");
        }

        return Completed;
    }
}
