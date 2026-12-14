# รายงานผลตรวจต่อ session

**Draft · ข้อ 12** เชื่อมกับ [FR-070 ถึง FR-076](../01-requirements.md) ผู้ตรวจอ่าน HTML แบบออฟไลน์ ส่วน JSON เก็บข้อมูลสำหรับประมวลผลต่อ ดู [โครงสร้างโฟลเดอร์รายงาน](../guides/portable-release.md)

## ชุดทดสอบ 0.2.0

ข้อมูลที่ส่งออกจริงใช้ [InspectionReport](../../src/LapAudit.Contracts/InspectionReport.cs) และ [Measurement](../../src/LapAudit.Contracts/Measurement.cs) โดย measurements เป็นรายการของชื่อ ค่า หน่วย แหล่งข้อมูลและสถานะการอ่าน ตัวอย่างข้อ 12 ด้านล่างเป็นร่างเริ่มต้น กฎ 0.2 ตรวจทั้งรายการบังคับที่หายไปและรายการที่ไม่มีผลสรุป ผลที่ยังไม่ครบเป็น INCOMPLETE เว้นแต่พบ FAIL หรือ ERROR ซึ่งให้ FAILED ก่อน

## การตีความผล

| กรณี | สถานะ |
| --- | --- |
| ตรวจแล้วผ่านหรือไม่ผ่านตามเกณฑ์ | `PASS` หรือ `FAIL` |
| พบประเด็นที่ต้องทบทวน | `WARNING` |
| ยังไม่ได้ตรวจหรือผู้ตรวจข้าม | `NOT_TESTED` |
| อุปกรณ์หรือวิธีตรวจไม่รองรับ | `NOT_SUPPORTED` |
| เกิดข้อผิดพลาดขณะตรวจ | `ERROR` พร้อมเหตุผล |
| หลักฐานไม่พอให้สรุป | `INCONCLUSIVE` พร้อมเหตุผล |

ตัวอย่างด้านล่างยังแสดงฟิลด์ไม่ครบ เช่น เวลาและเวอร์ชันกฎ ค่า 80% ใช้สาธิตการคำนวณเท่านั้น เกณฑ์เตือนยังรอยืนยัน

## 12. Draft result model

Example JSON — illustrative schema, not real measurement:

```json
{
  "schemaVersion": "0.1",
  "appVersion": "0.1.0-draft",
  "sessionId": "example-unique-session-id",
  "device": {
    "manufacturer": "Example OEM",
    "model": "Example Notebook",
    "serialNumber": null,
    "os": "Windows 11 x64"
  },
  "results": [
    {
      "testId": "BATTERY_CAPACITY",
      "mode": "automatic",
      "status": "WARNING",
      "source": "WindowsBatteryApi",
      "measurements": {
        "designCapacityMWh": 60000,
        "fullChargeCapacityMWh": 48000,
        "estimatedRemainingCapacityPercent": 80
      },
      "notes": "Illustrative only; threshold depends on inspection policy"
    },
    {
      "testId": "SPEAKER_LEFT_RIGHT",
      "mode": "manual",
      "status": "NOT_TESTED",
      "source": "Operator",
      "measurements": {},
      "notes": "Awaiting guided test"
    }
  ]
}
```

Canonical result must explicitly distinguish unavailable, unknown, not tested, unsupported, failure and measured zero. Use `null`/reason code for missing numeric values; include unit, provider, recorded time, rule version and manual/automatic origin where relevant. Battery health estimate = full-charge capacity / design capacity × 100 only when both valid/comparable; it is not a full battery load test.

[ภาพรวมระบบ](../03-solution-design.md)
