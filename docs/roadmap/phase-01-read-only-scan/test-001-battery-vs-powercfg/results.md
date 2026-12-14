# Results · 2026-12-14

**ผ่านบางส่วน** · ความจุตรงกันและ CycleCount ที่อ่านไม่ได้ไม่มีค่าตัวเลข การเขียนรายงานซ้ำทดสอบในโฟลเดอร์บนเครื่องเท่านั้น การทบทวนโค้ดที่ `985c72b` ด้านล่างใช้หลักฐานรอบเดิม ดูผลรอบใหม่แยกด้านล่าง

## ทดสอบซ้ำหลังแก้ · 0.2.0 / 14 ธันวาคม 2026

เครื่องเดิม บัญชีทั่วไป ตรวจผ่าน Probe และ UI ได้ PowerStateFlags = 1 และ AC connected ตรงกับ GetSystemPowerStatus ค่าความจุยังเท่าเดิม คำเตือนความจุ 78.4% ยังคงอยู่ตามกฎทดลอง 80% ยังไม่ได้ถอดอะแดปเตอร์หรือทดสอบ USB จริง ชุดทดสอบหน่วยครอบคลุมค่า 1, 2, 4, 5 และ 10

## สภาพแวดล้อม

| รายการ | ค่า |
|---|---|
| เครื่อง | HP Victus by HP Gaming Laptop 16-s1xxx |
| Windows | Windows 11 Home Single Language, build 10.0.26300 |
| สถาปัตยกรรม | x64 |
| สิทธิ์ | ผู้ใช้ทั่วไป (ไม่ยกระดับ) |
| .NET | SDK 10.0.405 |
| LapAudit | 0.1.0, rule version 0.1 |

## ค่าแบตเตอรี่

| ค่า | LapAudit | `powercfg /batteryreport` | ผล |
|---|---|---|---|
| Design capacity | 70,070 mWh | 70,070 mWh | ตรง |
| Full-charge capacity | 54,940 mWh | 54,940 mWh | ตรง |
| Health | 78.4 % | คำนวณได้ 78.4 % | ตรง |
| Cycle count | อ่านไม่ได้ | `-` | ตรง (ทั้งคู่ไม่มีข้อมูล) |

## ทบทวนการแปลสถานะไฟ · 2026-12-14

[รายงานเดิม](evidence/report.json) แสดง `PowerSource = Discharging` และ `AcLineStatus = AC connected` พร้อมรหัส `INCONSISTENT_PROVIDER_DATA` บันทึกรอบเดิมระบุค่า IOCTL ดิบ `0x1` และ `Win32_Battery.BatteryStatus = 2` โดย JSON เก็บเฉพาะผลที่แปลแล้วสำหรับสถานะไฟ

เทียบ [BatteryNative.cs](../../../../src/LapAudit.Windows/Native/BatteryNative.cs) บรรทัด 31–33 กับ Windows SDK 10.0.26100.0 ที่ `shared/poclass.h` บรรทัด 392–394 ได้ดังนี้

| ความหมาย | ค่าในโค้ด | ค่าใน SDK |
| --- | --- | --- |
| เชื่อมต่อไฟภายนอก | `0x4` | `0x1` |
| คายประจุ | `0x1` | `0x2` |
| กำลังชาร์จ | `0x2` | `0x4` |

เมื่อแปลตาม SDK ค่า `0x1` หมายถึงเสียบไฟ ตรงกับสถานะ AC ที่ Windows รายงาน จึงถอนข้อสรุปเดิมที่ระบุว่าไดรเวอร์ HP ให้ข้อมูลผิด แก้โค้ดแล้ว ต้อง [ทดสอบซ้ำ](procedure.md) ส่วนคำเตือนเรื่องความจุคงเหลือ 78.4% เป็นอีกเหตุผลหนึ่งในรายงานเดิมที่ต้องพิจารณาแยกกัน

## ข้อบกพร่องที่พบและแก้ระหว่างทดสอบ

| อาการ | สาเหตุ | การแก้ |
|---|---|---|
| อ่าน capacity ไม่ได้เลย (ได้ `INCONCLUSIVE` ทั้งที่เครื่องมีแบตเตอรี่) | ใช้ IOCTL code ผิด (`0x294040`/`0x294044`) และ struct `BATTERY_INFORMATION` ผิด (วาง `Chemistry` เป็น counted string 4 ไบต์) | ใช้ `IOCTL_BATTERY_QUERY_TAG = 0x294040`, `QUERY_INFORMATION = 0x294044`, `QUERY_STATUS = 0x29404C` และจัด struct ตาม `BATTERY_INFORMATION` จริง |
| Windows Defender ถูกอ่านเป็น `Disabled` ทั้งที่เปิดอยู่ | เดา `productState` ผิด: เทียบ middle byte ทั้งไบต์กับ `0x10` ค่าจริงคือ `0x061100` | อ่าน bit `0x10` ของ middle byte (`(state >> 8) & 0x10`) และอ่าน low byte สำหรับสถานะ signature เพิ่ม regression test |

ทั้งสามกรณีตรวจพบเพราะเทียบกับเครื่องมืออ้างอิง ไม่ใช่เพราะเทสต์หน่วย — จึงเป็นเหตุผลที่เกณฑ์ข้อ 1 ของแผนงานกำหนดให้ทดสอบบนเครื่องจริง

## ผลรอบสแกน

| โมดูล | สถานะ | เวลา |
|---|---|---|
| CPU | PASS | 1,055 ms |
| GPU | PASS | 27 ms |
| MEMORY | PASS | 24 ms |
| STORAGE | PASS | 51 ms |
| BATTERY | WARNING (`INCONSISTENT_PROVIDER_DATA`) | 30 ms |
| COOLING | PASS | 14 ms |
| DISPLAY | PASS | 52 ms |
| DEVICES_AND_DRIVERS | WARNING (1 อุปกรณ์ถูกปิด) | 362 ms |
| AUDIO_ENDPOINTS | PASS | 233 ms |
| NETWORK | PASS | 234 ms |
| WINDOWS_HEALTH | WARNING | 906 ms |
| SECURITY_STATUS | PASS | 357 ms |

เมื่อรวม `SYSTEM_INVENTORY` ที่ผ่านด้วย มีผล 13 รายการ ผ่าน 10 เตือน 3 สรุปรอบเดิมเป็น `PASS_WITH_ISSUES`

## ข้อสังเกต: Parsec Virtual Display Adapter

`DEVICES_AND_DRIVERS` รายงาน `Code 22: device is disabled` จาก `Parsec Virtual Display Adapter` (`ROOT\DISPLAY\0000`) ซึ่งเป็น virtual display adapter ที่ติดตั้งจากซอฟต์แวร์ Parsec ไม่ใช่อุปกรณ์จริงของเครื่อง

ผลลัพธ์นี้ถูกต้องตามข้อมูลที่ Windows รายงาน แต่ชี้ช่องว่างที่ต้องตัดสินก่อน V1: **จะนับ virtual/software device เป็น defect หรือไม่** ถ้าไม่ ต้องมีรายการยกเว้นตาม `PNPClass` และ `InstanceId` prefix (`ROOT\`) ก่อนนำไปใช้ตรวจรับจริง

## เกณฑ์ข้อ 3: ไม่เขียนทับ

รันสามรอบในโฟลเดอร์ทดสอบ ได้สามโฟลเดอร์ session และยังเปิดไฟล์รอบก่อนได้ ต้องทดสอบซ้ำบน USB จริงเพื่อยืนยันเกณฑ์ข้อนี้ให้ครบ

## ค่าที่อ่านไม่ได้และค่าที่ตั้งใจไม่รายงาน

| ค่า | สถานะ | เหตุผล |
|---|---|---|
| `CycleCount` | `SENSOR_NOT_EXPOSED` | ไดรเวอร์ไม่คืนค่า และ `powercfg` ก็รายงาน `-` |
| `ReliabilityCounters` | `PROVIDER_UNAVAILABLE` | NVMe ผ่าน WMI ไม่คืน counters |
| `TemperatureProbe.CurrentReading` | ไม่รายงานตัวเลข | WMI คืน null บนฮาร์ดแวร์ consumer |

## สิ่งที่ยังไม่ได้ทดสอบ

- Windows 10 ทุก edition/build
- เครื่อง Intel, SATA storage และจอภายนอก รอบเดิมพบ AMD Ryzen 7 8845HS, Radeon Graphics และ NVIDIA GeForce RTX 4060 Laptop GPU แต่ยังไม่ได้ตรวจสมรรถนะ GPU แยกแต่ละตัว
- ผู้ใช้ที่ปฏิเสธ elevation ในฟีเจอร์ที่ต้องใช้สิทธิ์สูง (ยังไม่มีฟีเจอร์เหล่านั้น)
- USB จริงที่มีพื้นที่จำกัดหรือเขียนไม่ได้
- ยังไม่ได้ยืนยันคุณภาพอุปกรณ์ด้วยผู้ตรวจจริง

## หลักฐาน

- `evidence/battery-report.html` — ผลจาก `powercfg /batteryreport`
- `evidence/report.json` — ผลจาก LapAudit รอบที่ใช้เปรียบเทียบ
- `evidence/report.html` — รายงานที่ผู้ตรวจเปิดอ่าน
