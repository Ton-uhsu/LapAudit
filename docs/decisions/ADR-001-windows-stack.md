# ADR-001 · เทคโนโลยีสำหรับ LapAudit บน Windows

**Proposed · 2026-12-14** อิงข้อ 8–9 และ 17 ของต้นฉบับ

> **สถานะ 2026-12-14:** ยังเป็น Proposed แต่ผ่านการพิสูจน์บางส่วนแล้ว — .NET 10 + win-x64 สแกนจริงด้วยสิทธิ์ผู้ใช้ทั่วไปได้โดยไม่ต้องติดตั้ง runtime แยก และเทียบค่าแบตเตอรี่ตรงกับ `powercfg /batteryreport` ดู [test-001](../roadmap/phase-01-read-only-scan/test-001-battery-vs-powercfg/results.md) ส่วนที่ยังไม่พิสูจน์คือ WPF UI, การรันจาก USB จริง และ code signing

## บริบทและข้อเสนอ

RAW-001, RAW-004, RAW-006 และ NFR-001–003 เน้นการเปิดจาก USB บน Windows x64 แบบออฟไลน์ จึงเสนอให้ทดลอง C# กับ WPF และ .NET 10 แบบ self-contained ก่อน การเลือกนี้ผูก UI กับ Windows และต้องแจก runtime ไปพร้อมแอป

## 8. Stack overview

| Layer | Candidate / Recommended | Rationale |
|---|---|---|
| Language | C# | Native Windows API integration ผ่าน .NET / P/Invoke |
| Runtime | .NET 10 LTS | Modern .NET; self-contained publish; ทดสอบ OS support จริง |
| Desktop GUI | WPF + XAML | Windows-first, mature desktop tooling; ไม่ต้องใช้ browser runtime |
| Theme | WPF built-in Fluent + custom design system | Modern light/dark theme; ลด dependency |
| UI pattern | MVVM / CommunityToolkit.Mvvm | แยก view กับ workflow/test logic |
| App architecture | Modular monolith | Single offline process/app with independent test modules; optional elevated helper only when required |
| System inventory | System.Management / WMI/CIM; Win32 APIs | Inventory, device information, compatibility |
| Hardware sensors | LibreHardwareMonitorLib (optional capability-aware provider) | CPU/GPU/fan/temperature/load; driver-dependent fields |
| Storage | Windows Storage reliability counters + smartmontools `smartctl` JSON fallback | Native counters + richer SATA/NVMe SMART when accessible |
| Battery | Win32 battery device API (SetupAPI + battery IOCTL); fallback to Windows power report | Design/full charge capacity and charging status |
| Device status/ports | SetupAPI / CfgMgr32 / device notifications | PnP enumeration, problem codes, device arrival/removal |
| Keyboard | WPF input + Raw Input when needed | Foreground test, scancode/device-aware handling where available |
| Display | WPF fullscreen test patterns + QueryDisplayConfig | Visual test + detected display config |
| Touchpad | WPF input/pointer events | Practical guided test; gestures depend on OEM/OS |
| Audio | NAudio (stable compatible version) / WASAPI | Playback and capture, endpoints, signal levels |
| Webcam | Windows Media Foundation (evaluate WinRT MediaCapture as alternative) | Local video capture/preview with permission checks |
| Network | .NET network APIs, Native WLAN, Bluetooth APIs if needed | Offline-first; user-initiated connection checks |
| Event logs | System.Diagnostics.EventLog / EventLogReader | Relevant hardware/system events; minimal data |
| Persistence | System.Text.Json + file system | No database required for per-session USB reports |
| Report | Self-contained HTML + JSON; PDF/print optional | Offline viewing, machine-readable result |
| Charts | WPF native controls or evaluate LiveCharts2 if needed | Optional; not core to guided inspection |
| Testing | xUnit; FlaUI (evaluate) | Unit test rules and desktop workflow; physical testing mandatory |
| Build / CI | Visual Studio with .NET desktop workload, Git, GitHub Actions Windows runner | Repeatable build, dependency restore, automated tests |
| Packaging | Self-contained portable folder, `win-x64` | Allow run from USB without separately installed .NET Runtime; native files/tools stay together |

Minimum build does not need React, WebView2, Electron, Docker, API server, Redis, external DB or internet connectivity. SQLite may be useful later for an optional report index, but JSON is sufficient as V1 source of truth.

## 9. Why this stack vs alternatives

| Candidate | Strength | Constraint for LapAudit |
|---|---|---|
| WPF + C# | Mature Windows-specific UI and interop; portable folder | Windows-only; XAML styling required |
| Avalonia + C# | Cross-platform GUI | Hardware integration still requires per-OS implementation; not needed for Windows-first V1 |
| WinUI 3 + C# | Modern native Windows UI | Windows App SDK deployment/dependency choices add complexity |
| Tauri + web UI | React-friendly | WebView2 runtime availability and native interop/sidecar complexity |
| Electron + web UI | Familiar web development stack | Bundled Chromium/Node and native access bridge are additional footprint |
| C++ + Qt | Strong native access and UI | Greater implementation/deployment complexity; license review |
| Python + PySide | Rapid exploration/PoC | Packaging, runtime/native dependencies and reliable distribution require validation |

The recommendation favors no separate browser runtime, predictable deployment, direct Windows-native API access, and maintainability. A separate UI route or language can be reconsidered if PoC shows an important limitation.

## สิ่งที่ต้องพิสูจน์ก่อนเลือกใช้

ทดสอบ [ชุดโปรแกรม USB](../guides/portable-release.md) บนเครื่องจริง ตรวจข้อจำกัดของ Windows แต่ละรุ่นและสิทธิ์แจกจ่ายของ dependency ที่เลือกตาม [แนวทางตรวจสอบ](../guides/validation.md) ประเด็นที่ยังเปิดอยู่คือ V1 จะรองรับไดรเวอร์เซนเซอร์เสริมหรือใช้เฉพาะ provider ที่ไม่ต้องเพิ่มไดรเวอร์

[ภาพรวมระบบ](../03-solution-design.md)
