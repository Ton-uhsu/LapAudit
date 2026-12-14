# Test 001 · เทียบค่าแบตเตอรี่กับ Windows battery report

**สถานะ: ผ่าน (มีข้อสังเกต)** · 2026-12-14 · FR-015 · [ลำดับที่ 1 ของแผนงาน](../../../02-project-roadmap.md)

## เกณฑ์ผ่าน

1. ค่า design capacity และ full-charge capacity ต้องตรงกับ `powercfg /batteryreport` บนเครื่องเดียวกัน
2. ค่าที่อ่านไม่ได้ต้องไม่มีตัวเลข ไม่ใช่ `0`
3. รายงานต้องเขียนลง USB โดยไม่เขียนทับรอบก่อน

## วิธีทำ

1. รัน `powercfg /batteryreport /output out\reference\battery-report.html`
2. รัน `dotnet run --project tools\LapAudit.Probe -- --out out\probe`
3. เทียบค่าจาก `report.json` กับตารางใน battery report
4. รันซ้ำเพื่อตรวจว่าโฟลเดอร์ session ใหม่ถูกสร้างเพิ่มโดยไม่ทับของเดิม

รายละเอียดคำสั่งอยู่ใน [procedure.md](procedure.md) ผลจริงอยู่ใน [results.md](results.md)
