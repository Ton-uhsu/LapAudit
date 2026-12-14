# LapAudit · ภาพรวมการออกแบบ

**Draft** อิงข้อ 10–11 ของต้นฉบับ แบบนี้เสนอให้แอป Windows ทำงานในเครื่องและส่งออกรายงานลง USB ได้โดยไม่ต้องติดต่อเซิร์ฟเวอร์ ดู [ข้อกำหนด](01-requirements.md) และ [เหตุผลที่เสนอ WPF กับ .NET](decisions/ADR-001-windows-stack.md)

## เส้นทางที่รันได้ในปัจจุบัน

`LapAudit.App` (WPF) และ `LapAudit.Probe` ใช้ WindowsScan ชุดเดียวกัน ตัว Probe เริ่ม session อ่านข้อมูลเครื่องและเรียก `ScanRunner` เพื่อสแกนผ่านโมดูล Windows จากนั้นสรุปผลและส่งออก HTML กับ JSON หรือแสดง JSON ทาง console เมื่อใช้ `--dry-run` ดู [คำสั่งใช้งาน](../README.md)

## เส้นทาง WPF ในชุดทดลอง 0.2.0

ผู้ตรวจเปิดแอปเอง ตัวควบคุมเริ่ม session และสั่งสแกน จากนั้นรวมค่าที่อ่านได้กับผลที่ผู้ตรวจยืนยัน โดยเก็บที่มาของแต่ละผลแยกกัน ผู้ตรวจย้อนทดสอบซ้ำได้ก่อนบันทึก

```mermaid
flowchart TD
    A[WPF UI / Test Wizard] --> B[MVVM Session Controller]
    B --> C[Diagnostic Engine]
    C --> D[Automatic Scan Modules]
    C --> E[Guided Test Modules]
    C --> F[Physical Checklist]
    D --> G[Windows / Hardware Providers]
    E --> G
    G --> H[Windows API / Optional Hardware Tools]
    C --> I[Result Model]
    I --> J[HTML and JSON Report Engine]
    J --> K[Flash Drive Reports]
```

### Module boundaries

- **App:** windows/pages, navigation, user interactions, test progress, theme.
- **Core / Contracts:** inspection session, device identity, result/status model, configurable rule metadata, test interfaces; no dependency on presentation.
- **Diagnostics:** orchestrates scan and guided steps, handles timeout/cancellation, capability checks, state transitions and result aggregation.
- **Windows:** Win32/COM/WMI/CIM/device-specific adapters.
- **Hardware:** sensor and storage providers, wrappers for optional external tools, permission and capability detection.
- **Reporting:** HTML template, JSON schema and export validation, output paths and report finalization.
- **Optional advanced helper:** only if a provider needs elevation; minimal read-only interface; user consent, code-signing and trusted executable validation; no arbitrary command execution exposed to UI.

Each module should expose capability detection, required permissions, cancellation/timeout, typed output and a reason code when results cannot be obtained. UI must never directly read arbitrary process output or treat missing values as zero.

## จุดเชื่อมต่อที่ต้องตรวจสอบ

- เมื่ออ่านค่าไม่ได้ ให้ส่งเหตุผลไปถึงหน้า Review และรายงาน ดู [รูปแบบผลตรวจ](contracts/inspection-report.md)
- เมื่อปลายทางเขียนไม่ได้ ให้แจ้งผู้ตรวจและรักษาผลไว้ในหน่วยความจำหากทำได้ ดู [การจัดชุดและปลายทางรายงาน](guides/portable-release.md)
- ก่อนใช้ provider ที่ต้องเพิ่มสิทธิ์ ให้ตรวจการทำงานด้วยบัญชีปกติและกรณีผู้ใช้ปฏิเสธ ดู [ความเสี่ยงและการทดสอบ](guides/validation.md)

## 11. โครงสร้างปัจจุบัน

```text
LapAudit/
├── LapAudit.slnx
├── src/
│   ├── LapAudit.App/
│   ├── LapAudit.Core/
│   ├── LapAudit.Contracts/
│   ├── LapAudit.Diagnostics/
│   ├── LapAudit.Windows/
│   ├── LapAudit.Hardware/
│   └── LapAudit.Reporting/
├── tests/LapAudit.UnitTests/
├── tests/LapAudit.UITests/
└── tools/LapAudit.Probe/
```

`LapAudit.Hardware` ยังเป็นโครงสำหรับ provider เพิ่มเติม ส่วน UITests เป็นโปรแกรมทดสอบหน้าจอที่ต้องสั่งรันแยก ดู [README](../README.md)

[สารบัญ](00-documentation-index.md) · [ลำดับงาน](02-project-roadmap.md)
