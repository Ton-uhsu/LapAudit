# การจัดชุดโปรแกรมและรายงานบน USB

**ชุดทดลอง 0.2.1** · รันจากรากโครงการบน Windows ที่มี .NET 10 SDK

```powershell
.\tools\publish-portable.ps1
```

สคริปต์สร้างชุดใหม่ที่ `out/release/<timestamp>/` พร้อม ZIP และไฟล์ .sha256 ตรวจด้วย `Get-FileHash -Algorithm SHA256` แล้วแตกทั้งชุด อ่าน [คู่มือ USB](usb-field-check.md) ก่อนเริ่ม

```text
LapAudit-0.2.1-win-x64/
├── LapAudit.exe
├── [app libraries and runtime]
├── START-HERE.txt
├── LICENSES/
└── Reports/                  (สร้างเมื่อส่งออก)
    └── <device>/<timestamp>-<session>/
        ├── report.json
        └── report.html
```

Use `AppContext.BaseDirectory` or a verified user-selected destination, never a hard-coded drive letter. Do not infer device identity from a blank or OEM-placeholder serial; fall back to a stable/sanitized label plus unique session ID. If USB is read-only/removed/full, inform the user and preserve the in-memory report for a new destination if possible.

Prefer portable folder initially. .NET single-file distribution can extract native binaries to disk, and some external tools need accompanying files. It does not eliminate all traces or guarantee that device policies permit execution. Do not depend on bypassing Windows SmartScreen/Smart App Control or UAC. Sign release binaries before wider distribution and validate the packaged release on clean test systems.

## ตรวจหลังคัดลอก

ลองเปิดจาก USB แบบออฟไลน์ด้วยบัญชีทั่วไป บันทึก [รายงาน](../contracts/inspection-report.md) สองรอบและเปิดดูทั้งสองชุด ตรวจกรณีพื้นที่เต็มหรือเขียนไม่ได้ตาม [แนวทางตรวจสอบ](validation.md)
