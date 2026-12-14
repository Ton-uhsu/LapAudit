# Phase 01 · Read-only scan (roadmap step 1)

**Draft · 2026-12-14** พิสูจน์[ลำดับที่ 1 ของแผนงาน](../../02-project-roadmap.md) คืออ่านข้อมูลเครื่อง แบตเตอรี่ และดิสก์แบบอ่านอย่างเดียว แล้วเทียบกับเครื่องมืออ้างอิงของ Windows บนโน้ตบุ๊กจริง

## ขอบเขต

| อยู่ในเฟสนี้ | ไม่อยู่ในเฟสนี้ |
|---|---|
| อ่านข้อมูลระบบ CPU/GPU/RAM/Storage/Battery/Display/Devices/Audio/Network | Guided hardware test และ Physical checklist |
| Capability detection, cancellation, per-module timeout | หน้าจอ WPF (ใช้ console harness แทน) |
| Export JSON + HTML แบบออฟไลน์ | PDF, ดัชนีรายงานหลายเครื่อง, health score |

## งาน

| Task | สถานะ | ไฟล์ |
|---|---|---|
| 001 Contracts และรูปแบบผลตรวจ | เสร็จ | [task-001-result-contracts.md](task-001-result-contracts.md) |
| 002 Scan module ฝั่ง Windows | เสร็จ | [task-002-windows-scan-modules.md](task-002-windows-scan-modules.md) |
| 003 Report engine | เสร็จ | [task-003-report-engine.md](task-003-report-engine.md) |

## Test

| Test | สถานะ | ไฟล์ |
|---|---|---|
| 001 เทียบค่าแบตเตอรี่กับ Windows battery report | ผ่าน | [test-001-battery-vs-powercfg](test-001-battery-vs-powercfg/README.md) |

## ผลที่ได้

สแกนอัตโนมัติ 12 โมดูลบน HP Victus 16-s1xxx ทำงานครบด้วยสิทธิ์ผู้ใช้ทั่วไป และเขียน `report.json` กับ `report.html` แยกตาม session โดยไม่เขียนทับรายงานเดิม

หลักฐานและข้อจำกัดที่ยังเปิดอยู่ดู [test-001 results](test-001-battery-vs-powercfg/results.md)
