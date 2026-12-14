# Phase 01 · Read-only scan (roadmap step 1)

**ผ่านบางส่วน · 2026-12-14** พิสูจน์[ลำดับที่ 1 ของแผนงาน](../../02-project-roadmap.md) คืออ่านข้อมูลเครื่อง แบตเตอรี่ และดิสก์แบบอ่านอย่างเดียว แล้วเทียบกับเครื่องมืออ้างอิงของ Windows บนโน้ตบุ๊กจริง

[Roadmap](../../02-project-roadmap.md) · RAW-002, FR-010 ถึง FR-022, FR-070 ถึง FR-076, NFR-004, NFR-005

**ก่อนปิดระยะ** ทวนการเปลี่ยนสถานะไฟตาม TEST-001 รวมถึงการเขียนลง USB จริง เก็บผลเทียบระบบและดิสก์ตาม TASK-004 สามารถเริ่ม [Phase 02](../phase-02-portable-usb/README.md) ด้วย Probe ระหว่างนี้ได้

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
| 002 Scan module ฝั่ง Windows | แก้ FR-015 แล้ว รอทดสอบเปลี่ยนสาย | [task-002-windows-scan-modules.md](task-002-windows-scan-modules.md) |
| 003 Report engine | เสร็จ | [task-003-report-engine.md](task-003-report-engine.md) |
| 004 เทียบข้อมูลระบบและดิสก์ | เทียบหนึ่งเครื่องแล้ว | [task-004-scan-coverage.md](task-004-scan-coverage.md) |

## Test

| Test | สถานะ | ไฟล์ |
|---|---|---|
| 001 เทียบค่าแบตเตอรี่กับ Windows battery report | ผ่านบางส่วน | [test-001-battery-vs-powercfg](test-001-battery-vs-powercfg/README.md) |

## ชุดทดลอง 0.2.0 · 14 ธันวาคม 2026

Release build ผ่าน ไม่มี warning หรือ error ทดสอบหน่วย 51/51 ข้อ รวมบิตสถานะไฟ การขาดรายการบังคับ และการลองส่งออกใหม่ ดู [ผลทดสอบหน้าจอและแพ็กเกจ](../phase-06-release-validation/test-006-release-candidate/results.md)

## ผลตรวจโค้ดเดิมที่ 985c72b · 2026-12-14

- `dotnet build LapAudit.slnx --no-restore` ผ่านโดยไม่มี warning หรือ error
- `dotnet test tests/LapAudit.UnitTests --no-build` ผ่าน 43 จาก 43 ข้อ ไม่มีข้อที่ข้าม
- ยังต้องทดสอบการแปลบิตสถานะไฟและตรวจซ้ำบนเครื่องจริงหลังแก้โค้ด

## ผลจากเครื่องจริง

สแกนอัตโนมัติ 12 โมดูลบน HP Victus 16-s1xxx ทำงานครบด้วยสิทธิ์ผู้ใช้ทั่วไป และเขียน `report.json` กับ `report.html` แยกตาม session โดยไม่เขียนทับรายงานเดิม

หลักฐานและข้อจำกัดที่ยังเปิดอยู่ดู [test-001 results](test-001-battery-vs-powercfg/results.md)
