# Task 001 · Contracts และรูปแบบผลตรวจ

**เสร็จ · 2026-12-14** ตอบ FR-070 ถึง FR-072 และ NFR-014

## สิ่งที่ทำ

- `ResultStatus` ครบ `PASS`, `FAIL`, `WARNING`, `NOT_TESTED`, `NOT_SUPPORTED`, `ERROR`, `INCONCLUSIVE` ตาม [สัญญาผลตรวจ](../../contracts/inspection-report.md)
- `ValueAvailability` แยก `MEASURED` / `UNAVAILABLE` / `UNKNOWN` เพื่อไม่ให้ค่าที่ขาดกลายเป็นศูนย์
- `ReasonCodes` รวมรหัสเหตุผลที่ UI และรายงานใช้ร่วมกัน
- `TestIds` เก็บรหัสผลตรวจแบบคงที่ ป้องกันการเปลี่ยนชื่อที่ทำให้รายงานเก่าอ่านไม่ได้
- `ReportJsonContext` เขียน enum เป็น `UPPER_SNAKE_CASE` และไม่เขียนฟิลด์ที่เป็น null

## การตัดสินใจ

- เก็บ `Measurements` เป็นรายการเดียว ไม่แยก typed field ต่อโมดูล เพราะแต่ละเครื่องคืนฟิลด์ไม่เท่ากันและต้อง trace `Source` ต่อค่าได้
- `RuleVersion` อยู่ใน `InspectionResult` ไม่ใช่แค่ในรายงาน เพื่อให้เทียบผลข้ามรอบได้เมื่อเกณฑ์เปลี่ยน

## หลักฐาน

`tests/LapAudit.UnitTests/ReportSerializationTests.cs` ตรวจว่า enum ออกเป็น upper snake case, ค่าศูนย์ที่วัดได้แยกจากค่าที่ขาด, และ round-trip ได้ครบ
