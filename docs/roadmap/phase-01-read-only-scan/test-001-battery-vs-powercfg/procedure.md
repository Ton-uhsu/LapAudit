# Procedure

ต้องมี .NET 10 SDK และเครื่องโน้ตบุ๊กที่รันสแกนได้

```powershell
# 1. ค่าอ้างอิงจาก Windows
powercfg /batteryreport /output "C:\LapAudit-verify\battery-report.html"

# 2. ค่าจาก LapAudit
dotnet run --project tools\LapAudit.Probe -- --out "C:\LapAudit-verify\probe"

# 3. อ่านค่าที่ได้
Get-ChildItem C:\LapAudit-verify\probe\Reports -Recurse -Filter report.json |
  Select-Object -Last 1 |
  ForEach-Object { Get-Content $_.FullName -Raw | ConvertFrom-Json } |
  Select-Object -ExpandProperty results |
  Where-Object testId -eq 'BATTERY'
```

## สิ่งที่ต้องบันทึก

- รุ่นเครื่องและ Windows build
- สิทธิ์ที่ใช้ (standard user หรือ administrator)
- ค่า design/full-charge capacity ทั้งสองแหล่ง
- ค่าใดอ่านไม่ได้และรหัสเหตุผลที่ระบบรายงาน
- ความขัดแย้งระหว่างผู้ให้ข้อมูล ถ้ามี
