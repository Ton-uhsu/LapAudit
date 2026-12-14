# การจัดชุดโปรแกรมและรายงานบน USB

**Draft · ข้อ 13** คำสั่งนี้เป็นตัวอย่างสำหรับโครงสร้างโปรเจกต์ที่เสนอใน [ภาพรวมระบบ](../03-solution-design.md) ยังไม่มีไฟล์โครงการให้ build ในชุดเอกสารนี้

## การสร้างชุดทดสอบ

```powershell
dotnet publish src/LapAudit.App/LapAudit.App.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true
```

Draft release folder layout:

```text
LapAudit-USB/
├── LapAudit.exe
├── [runtime / application libraries]
├── Assets/
├── Tools/
│   └── smartmontools/
├── LICENSES/
└── Reports/
    └── <sanitized-device-id>/
        └── <timestamp>-<unique-session-id>/
            ├── report.json
            └── report.html
```

Use `AppContext.BaseDirectory` or a verified user-selected destination, never a hard-coded drive letter. Do not infer device identity from a blank or OEM-placeholder serial; fall back to a stable/sanitized label plus unique session ID. If USB is read-only/removed/full, inform the user and preserve the in-memory report for a new destination if possible.

Prefer portable folder initially. .NET single-file distribution can extract native binaries to disk, and some external tools need accompanying files. It does not eliminate all traces or guarantee that device policies permit execution. Do not depend on bypassing Windows SmartScreen/Smart App Control or UAC. Sign release binaries before wider distribution and validate the packaged release on clean test systems.

## ตรวจหลังคัดลอก

ลองเปิดจาก USB แบบออฟไลน์ด้วยบัญชีทั่วไป บันทึก [รายงาน](../contracts/inspection-report.md) สองรอบและเปิดดูทั้งสองชุด ตรวจกรณีพื้นที่เต็มหรือเขียนไม่ได้ตาม [แนวทางตรวจสอบ](validation.md)
