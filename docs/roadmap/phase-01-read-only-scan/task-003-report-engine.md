# Task 003 · Report engine

**เสร็จเฉพาะส่วนประมวลผลและส่งออก · 2026-12-14** เกี่ยวข้องกับ FR-073, FR-075, FR-076, NFR-010 และ NFR-013 ยังต้องตรวจ USB จริง หน้า Review และการตรวจซ้ำตาม FR-074 อยู่ใน [Phase 05](../phase-05-inspection-report/README.md)

## สิ่งที่ทำ

- `VerdictCalculator` ตัดสิน overall verdict ตาม FR-073: มี FAIL/ERROR → `FAILED`; รายการที่ต้องตรวจยังไม่มีผลสรุป → `INCOMPLETE`; มีแต่ WARNING → `PASS_WITH_ISSUES`; ครบและผ่านทั้งหมด → `PASSED`
- `ReportExporter` เขียน `<root>/Reports/<device>/<timestamp>-<session>/report.json` และ `report.html`
- เขียนทั้งสองไฟล์ลงโฟลเดอร์ชั่วคราวแล้วเปลี่ยนชื่อโฟลเดอร์ เพื่อไม่ให้ไฟล์ที่เขียนค้างถูกอ่านเป็นรายงานสมบูรณ์
- ปฏิเสธการเขียนทับโฟลเดอร์ session ที่มีไฟล์อยู่แล้ว
- `HtmlReportRenderer` ฝัง CSS ในไฟล์ ไม่มี external resource, ไม่มี script จึงเปิดจาก USB แบบออฟไลน์ได้

## กติกาการตัดสินผล

รายการที่อยู่ใน `InspectionRuleSet.RequiredTestIds` และมีสถานะ `NOT_TESTED`, `NOT_SUPPORTED` หรือ `INCONCLUSIVE` จะทำให้ทั้ง session เป็น `INCOMPLETE` ไม่ใช่ `PASSED` — ตรงกับข้อความใน FR-073 ที่ห้ามตีความข้อมูลที่ขาดว่า Pass

## หลักฐาน

- `tests/LapAudit.UnitTests/VerdictCalculatorTests.cs` ครอบคลุม FAIL/ERROR/required-missing/warning-only/empty
- `tests/LapAudit.UnitTests/ReportExporterTests.cs` ตรวจการไม่เขียนทับ, การอยู่ร่วมกันของหลาย session, และการไม่มี external resource ใน HTML
- `tests/LapAudit.UnitTests/ReportPathBuilderTests.cs` ตรวจชื่อโฟลเดอร์ที่ปลอดภัยและการไม่ใช้ serial placeholder ของ OEM
