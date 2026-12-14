# การตรวจสอบบนเครื่องจริง

**Draft · ข้อ 14 และ 16** ใช้ประกอบ [แผนงาน](../02-project-roadmap.md) และ [เกณฑ์ตรวจรับข้อ 7](../01-requirements.md) ตารางด้านล่างระบุสิ่งที่ต้องพิสูจน์ ยังไม่มีผลทดสอบจริง

## ข้อมูลที่ควรบันทึกต่อกรณี

- รุ่นเครื่อง รุ่น Windows และ build ชนิด CPU, GPU, storage และระดับสิทธิ์ที่ใช้
- เวอร์ชันแอป กฎ และ provider พร้อมรหัสข้อกำหนดที่ตรวจ
- ค่าจาก LapAudit หน่วย ค่าเทียบจากเครื่องมืออ้างอิง และเหตุผลเมื่อวัดไม่ได้
- ผลที่ผู้ตรวจยืนยันแยกจากค่าที่ระบบอ่าน พร้อมหลักฐานที่ตัดข้อมูลส่วนบุคคลที่ไม่จำเป็นออกแล้ว

## 14. Engineering risks / validation gates

| Risk | Mitigation / Proof required |
|---|---|
| Some sensors depend on kernel driver/admin or OEM support | PoC on real notebooks with normal permissions first; optional advanced mode; no silent driver installation, no weakening Windows security |
| SMART access varies by RAID/VMD controller, USB bridge, NVMe/SATA driver and policy | Use native reliability counters + tested read-only smartctl queries; record unknown/unsupported accurately; interpret smartctl exit bitmask per docs |
| Windows 10 support varies by edition/build and lifecycle | Windows 11 x64 primary; document compatibility-tested Windows 10 editions/builds separately; don't promise universal support |
| Fn/hotkeys, touchpad gestures, USB-C capabilities may not be exposed | Capability detection plus manual checks, not false failures |
| Camera/mic are permission-controlled | Request only in active guided test; preview in memory; handle access denied; no raw recordings by default |
| Sensitive report values: serial/event logs/asset info | Minimize fields and filter log payload; opt-in evidence; controlled retention; no cloud upload |
| Portable USB application can be blocked by security policy | Explicit launch, signed release, approved endpoint policy; no bypass |
| Third-party redistributables have license obligations | Review actual selected releases and driver/module licenses; retain LICENSE and third-party notices; fulfill redistribution obligations |
| Elevated app loading libraries alongside USB-writable files | Do not elevate arbitrary USB contents; isolate and validate trusted helper/dependencies; avoid arbitrary command strings |
| Synthetic tests cannot replace real hardware verification | Compatibility matrix plus physical test devices and comparison against trusted reference tools |

## 16. References for technical validation

Sources researched during architecture discussion (2026-12-14); recheck version-specific behavior and license terms at implementation time.

- Microsoft .NET support policy: https://dotnet.microsoft.com/en-us/platform/support/policy
- Windows supported .NET versions: https://learn.microsoft.com/dotnet/core/install/windows
- .NET deployment: https://learn.microsoft.com/en-us/dotnet/core/deploying/
- .NET single-file deployment / extraction caveats: https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview
- WPF Fluent theme: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net90
- CommunityToolkit.Mvvm: https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/
- Windows App SDK deployment (WinUI alternative): https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/deploy-overview
- Avalonia supported platforms: https://docs.avaloniaui.net/docs/supported-platforms
- Tauri WebView2 distribution: https://v2.tauri.app/distribute/windows-installer/
- LibreHardwareMonitor source / license / driver notes: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
- smartmontools upstream / GPL-2 license: https://github.com/smartmontools/smartmontools/
- smartctl CLI documentation: https://github.com/smartmontools/smartmontools/blob/main/src/smartctl.8.in
- Windows storage reliability counters: https://learn.microsoft.com/en-us/powershell/module/storage/get-storagereliabilitycounter
- Windows battery information: https://learn.microsoft.com/en-us/windows/win32/power/battery-information-str
- Windows Raw Input: https://learn.microsoft.com/en-us/windows/win32/inputdev/about-raw-input
- NAudio: https://github.com/naudio/NAudio
- Media Foundation video capture enumeration: https://learn.microsoft.com/en-us/windows/win32/medfound/enumerating-video-capture-devices
- Windows camera permissions: https://learn.microsoft.com/en-us/windows/apps/develop/camera/camera-privacy-setting
- EventLogQuery: https://learn.microsoft.com/dotnet/api/system.diagnostics.eventing.reader.eventlogquery
- Windows AutoRun limitations: https://learn.microsoft.com/en-us/windows/win32/shell/autoplay-reg
- SmartScreen and signing: https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation

[ภาพรวมระบบ](../03-solution-design.md) · [ข้อเสนอเทคโนโลยี](../decisions/ADR-001-windows-stack.md)
