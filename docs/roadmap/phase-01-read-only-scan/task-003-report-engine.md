# Task 003 · Report engine

**เสร็จ · 2026-12-14** ตอบ FR-073 ถึง FR-076 และ NFR-010, NFR-013

## สิ่งที่ทำ

- `VerdictCalculator` ตัดสิน overall verdict ตาม FR-073: มี FAIL/ERROR → `FAILED`; รายการที่ต้องตรวจยังไม่มีผลสรุป → `INCOMPLETE`; มีแต่ WARNING → `PASS_WITH_ISSUES`; ครบและผ่านทั้งหมด → `PASSED`
- `ReportExporter` เขียน `<root>/Reports/<device>/<timestamp>-<session>/report.json` และ `report.html`
- เขียนไฟล์ชั่วคราวแล้ว rename เพื่อไม่ให้ไฟล์ที่เขียนค้างถูกอ่านเป็นรายงานสมบูรณ์
- ปฏิเสธการเขียนทับโฟลเดอร์ session ที่มีไฟล์อยู่แล้ว
- `HtmlReportRenderer` ฝัง CSS ในไฟล์ ไม่มี external resource, ไม่มี script จึงเปิดจาก USB แบบออฟไลน์ได้

## กติกาการตัดสินผล

รายการที่อยู่ใน `InspectionRuleSet.RequiredTestIds` และมีสถานะ `NOT_TESTED`, `NOT_SUPPORTED` หรือ `INCONCLUSIVE` จะทำให้ทั้ง session เป็น `INCOMPLETE` ไม่ใช่ `PASSED` — ตรงกับข้อความใน FR-073 ที่ห้ามตีความข้อมูลที่ขาดว่า Pass

## หลักฐาน

- `tests/LapAudit.UnitTests/VerdictCalculatorTests.cs` ครอบคลุม FAIL/ERROR/required-missing/warning-only/empty
- `tests/LapAudit.UnitTests/ReportExporterTests.cs` ตรวจการไม่เขียนทับ, การอยู่ร่วมกันของหลาย session, และการไม่มี external resource ใน HTML
- `tests/LapAudit.UnitTests/ReportPathBuilderTests.cs` ตรวจชื่อโฟลเดอร์ที่ปลอดภัยและการไม่ใช้ serial placeholder ของ OEM
