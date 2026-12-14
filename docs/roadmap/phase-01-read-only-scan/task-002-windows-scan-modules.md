# Task 002 · Scan module ฝั่ง Windows

**เสร็จ · 2026-12-14** ตอบ FR-010 ถึง FR-023

## โมดูลที่ทำ

| โมดูล | Test ID | แหล่งข้อมูล | สถานะบนเครื่องทดสอบ |
|---|---|---|---|
| System inventory | `SYSTEM_INVENTORY` | WMI `Win32_ComputerSystem` / `Win32_BIOS` + SMBIOS UUID | ผ่าน |
| CPU | `CPU` | WMI `Win32_Processor` | ผ่าน |
| GPU | `GPU` | WMI `Win32_VideoController` | ผ่าน |
| Memory | `MEMORY` | WMI `Win32_PhysicalMemory` / `Win32_OperatingSystem` | ผ่าน |
| Storage | `STORAGE` | WMI `Win32_DiskDrive` / `Win32_LogicalDisk` / `MSFT_StorageReliabilityCounter` | ผ่าน (reliability counter ไม่พร้อมใช้งาน) |
| Battery | `BATTERY` | Battery class IOCTL + `GetSystemPowerStatus` + WMI fallback | เตือน (ผู้ให้ข้อมูลขัดกัน) |
| Cooling | `COOLING` | WMI `Win32_TemperatureProbe` / `Win32_Fan` | ผ่าน แต่เซนเซอร์มีจำกัด |
| Display | `DISPLAY` | WMI `Win32_DesktopMonitor` / `Win32_VideoController` | ผ่าน |
| Devices & drivers | `DEVICES_AND_DRIVERS` | WMI `Win32_PnPEntity` + config manager error code | เตือน (1 อุปกรณ์ถูกปิด) |
| Audio / camera / input | `AUDIO_ENDPOINTS` | WMI `Win32_SoundDevice` / `PnPEntity` / `Win32_Keyboard` | ผ่าน |
| Network | `NETWORK` | WMI `Win32_NetworkAdapter` | ผ่าน |
| Windows health | `WINDOWS_HEALTH` | `SoftwareLicensingProduct` + System event log | เตือน |
| Security status | `SECURITY_STATUS` | `root\SecurityCenter2` + `Win32_Service` | เตือน |

## กติกาที่บังคับใช้ในโค้ด

- ทุกโมดูลสืบทอด `ScanModuleBase` ซึ่งดัก exception และแปลงเป็น `ERROR` พร้อมรหัสเหตุผล ไม่ปล่อยให้ทั้งการสแกนล้ม
- ค่าที่อ่านไม่ได้ใส่ `Measurement.Missing(...)` ไม่ใช่ `0`
- โมดูลที่ไม่รองรับคืน `NOT_SUPPORTED` พร้อม `ReasonCodes` ไม่ใช่ `PASS`
- **ไม่แตะ registry, ไม่ติดตั้งไดรเวอร์, ไม่แก้ค่าเครื่อง** ตาม NFR-005

## ข้อจำกัดที่พบจริง

- `MSFT_StorageReliabilityCounter` ไม่คืนข้อมูลบน NVMe เครื่องทดสอบ → รายงานเป็น `UNAVAILABLE` ไม่เดาค่า
- `Win32_TemperatureProbe.CurrentReading` เป็น null บนฮาร์ดแวร์ consumer เกือบทั้งหมด → `COOLING` รายงานจำนวนเซนเซอร์ที่เห็น แต่ไม่สร้างตัวเลข
- ไดรเวอร์แบตเตอรี่ของ HP ตั้ง `BATTERY_DISCHARGING` ขณะเสียบอะแดปเตอร์ ซึ่งขัดกับ `GetSystemPowerStatus` และ `Win32_Battery` → ระบบรายงาน `INCONSISTENT_PROVIDER_DATA` แทนที่จะเลือกค่าใดค่าหนึ่ง ดู [test-001](test-001-battery-vs-powercfg/results.md)
