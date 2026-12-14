# Results · 2026-12-14

**สถานะ: ผ่านเกณฑ์ 1 และ 3 แต่มีข้อสังเกตจากเกณฑ์ 2 ในทางกลับกัน** — ระบบรายงานความขัดแย้งของผู้ให้ข้อมูลได้ถูกต้อง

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

## ข้อสังเกต: ผู้ให้ข้อมูลขัดกันเรื่องสถานะไฟ

ค่าจาก API สามตัวบนเครื่องเดียวกัน ณ เวลาเดียวกัน:

| แหล่ง | ผล |
|---|---|
| Battery class IOCTL (`BATTERY_STATUS.PowerState`) | `0x1` = discharging |
| `GetSystemPowerStatus` | `ACLineStatus = 1` = AC connected |
| `Win32_Battery.BatteryStatus` | `2` = AC connected |

ไดรเวอร์แบตเตอรี่ของ HP ไม่ได้ตั้ง bit `BATTERY_POWER_ON_LINE` ตามที่เอกสาร Microsoft กำหนด ทั้งที่เครื่องเสียบอะแดปเตอร์อยู่

**การจัดการ:** `BatteryScanModule` อ่านทั้งสองแหล่ง เทียบค่า และรายงาน `INCONSISTENT_PROVIDER_DATA` พร้อมบอกให้ผู้ตรวจยืนยันด้วย guided charger test แทนที่จะเลือกค่าใดค่าหนึ่งแล้วสรุปผิด

## ข้อบกพร่องที่พบและแก้ระหว่างทดสอบ

| อาการ | สาเหตุ | การแก้ |
|---|---|---|
| อ่าน capacity ไม่ได้เลย (ได้ `INCONCLUSIVE` ทั้งที่เครื่องมีแบตเตอรี่) | ใช้ IOCTL code ผิด (`0x294040`/`0x294044`) และ struct `BATTERY_INFORMATION` ผิด (วาง `Chemistry` เป็น counted string 4 ไบต์) | ใช้ `IOCTL_BATTERY_QUERY_TAG = 0x294040`, `QUERY_INFORMATION = 0x294044`, `QUERY_STATUS = 0x29404C` และจัด struct ตาม `BATTERY_INFORMATION` จริง |
| รายงานสถานะไฟกลับด้าน (charging ↔ AC) | สลับ bit `BATTERY_CHARGING (0x2)` กับ `BATTERY_POWER_ON_LINE (0x4)` | แยกค่าคงที่พร้อมชื่อและคอมเมนต์อ้างเอกสาร |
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

Overall: `PASS_WITH_ISSUES` · 13 results · 12 capability records

## ข้อสังเกต: Parsec Virtual Display Adapter

`DEVICES_AND_DRIVERS` รายงาน `Code 22: device is disabled` จาก `Parsec Virtual Display Adapter` (`ROOT\DISPLAY\0000`) ซึ่งเป็น virtual display adapter ที่ติดตั้งจากซอฟต์แวร์ Parsec ไม่ใช่อุปกรณ์จริงของเครื่อง

ผลลัพธ์นี้ถูกต้องตามข้อมูลที่ Windows รายงาน แต่ชี้ช่องว่างที่ต้องตัดสินก่อน V1: **จะนับ virtual/software device เป็น defect หรือไม่** ถ้าไม่ ต้องมีรายการยกเว้นตาม `PNPClass` และ `InstanceId` prefix (`ROOT\`) ก่อนนำไปใช้ตรวจรับจริง

## เกณฑ์ข้อ 3: ไม่เขียนทับ

รันสามรอบติดกันได้โฟลเดอร์แยกกันครบสามโฟลเดอร์ภายใต้ `Reports/hp-victus-by-hp-gaming-laptop-16-s1xxx-cnd51103m7/` และไฟล์ของรอบก่อนยังเปิดได้

## ค่าที่อ่านไม่ได้และค่าที่ตั้งใจไม่รายงาน

| ค่า | สถานะ | เหตุผล |
|---|---|---|
| `CycleCount` | `SENSOR_NOT_EXPOSED` | ไดรเวอร์ไม่คืนค่า และ `powercfg` ก็รายงาน `-` |
| `ReliabilityCounters` | `PROVIDER_UNAVAILABLE` | NVMe ผ่าน WMI ไม่คืน counters |
| `TemperatureProbe.CurrentReading` | ไม่รายงานตัวเลข | WMI คืน null บนฮาร์ดแวร์ consumer |

## สิ่งที่ยังไม่ได้ทดสอบ

- Windows 10 ทุก edition/build
- เครื่อง AMD, dGPU แยก, SATA storage, จอภายนอก
- ผู้ใช้ที่ปฏิเสธ elevation ในฟีเจอร์ที่ต้องใช้สิทธิ์สูง (ยังไม่มีฟีเจอร์เหล่านั้น)
- USB จริงที่มีพื้นที่จำกัดหรือเขียนไม่ได้
- ยังไม่ได้ทดสอบ guided hardware test เพราะยังไม่ implement

## หลักฐาน

- `evidence/battery-report.html` — ผลจาก `powercfg /batteryreport`
- `evidence/report.json` — ผลจาก LapAudit รอบที่ใช้เปรียบเทียบ
- `evidence/report.html` — รายงานที่ผู้ตรวจเปิดอ่าน
