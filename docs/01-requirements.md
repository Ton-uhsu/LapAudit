# LapAudit · ความต้องการของผลิตภัณฑ์

**Draft v0.1 · 2026-12-14** อ้างอิง [ต้นฉบับ Part A](archive/product-brief/LapAudit_Raw_Requirements_and_Draft_Tech_Stack.md) คงรหัส RAW, FR, NFR และระดับความสำคัญเดิม เกณฑ์ข้อ 7 ยังรอยืนยัน

[สารบัญ](00-documentation-index.md) · [แผนงาน](02-project-roadmap.md) · [การออกแบบ](03-solution-design.md)

## 1. Product vision

สร้างโปรแกรมตรวจสภาพ Notebook แบบ All-in-One สำหรับนำติดตัวไปใช้ตรวจเครื่องทีละเครื่อง เช่น เครื่องในบริษัท ร้านคอมพิวเตอร์ เครื่องมือสอง หรือเครื่องที่กำลังตรวจรับ โดยไม่ต้องติดตั้งโปรแกรมตามแต่ละเครื่อง

ผู้ตรวจเสียบ USB Flash Drive เปิด LapAudit แล้วโปรแกรมจะเริ่มตรวจข้อมูลระบบโดยอัตโนมัติ จากนั้นแนะนำให้ผู้ตรวจทดสอบอุปกรณ์ที่ต้องอาศัยการกด สังเกต ฟังเสียง หรือเชื่อมต่ออุปกรณ์จริง เมื่อเสร็จสิ้นให้สรุปผลและบันทึกรายงานลง Flash Drive ก่อนนำไปใช้กับ Notebook เครื่องถัดไป

จุดสำคัญ: โปรแกรมนี้คือ **inspection and diagnostics tool** ไม่ใช่เพียง hardware monitoring / benchmark dashboard และไม่ใช่โปรแกรมซ่อม Windows อัตโนมัติ

## 2. Core product expectations

| ID | Raw requirement |
|---|---|
| RAW-001 | ใช้โปรแกรมจาก USB Flash Drive แบบ portable ได้ |
| RAW-002 | เมื่อเปิดโปรแกรมแล้ว ให้เริ่มสแกนข้อมูลของเครื่องอัตโนมัติ โดยไม่ต้องเปิดโปรแกรมย่อยด้วยมือทีละตัว |
| RAW-003 | มีขั้นตอน Guided Hardware Test สำหรับตรวจจอ ลำโพง คีย์บอร์ด และอุปกรณ์อื่นของ Notebook |
| RAW-004 | Target หลักคือ Notebook ที่ใช้ Windows และควรออกแบบเพื่อรองรับหลายยี่ห้อ/รุ่น |
| RAW-005 | สรุปผลการตรวจและเก็บหลักฐานเป็นรายงานของแต่ละเครื่องลง Flash Drive |
| RAW-006 | เปิดและใช้งานแบบ offline ได้ โดยไม่ต้องมี cloud หรือ server |
| RAW-007 | ใช้งานซ้ำกับเครื่องถัดไปได้ ไม่ต้องตั้งค่าใหม่ทั้งระบบ |

RAW-001 ถึง RAW-004 เป็นเจตนาหลักของผู้ใช้ ส่วน RAW-005 ถึง RAW-007 เป็นขอบเขตที่ได้จากการหารือร่วมกัน รายละเอียดด้านล่างเป็นการแตก requirement สำหรับใช้พัฒนาต่อและยังแก้ไขได้

## 3. Expected workflow

```mermaid
flowchart TD
    A[เสียบ Flash Drive] --> B[เปิด LapAudit.exe]
    B --> C[Automatic Scan]
    C --> D[Guided Hardware Test]
    D --> E[Physical Inspection]
    E --> F[Review Results]
    F --> G[Export Report to USB]
    G --> H[ตรวจ Notebook เครื่องถัดไป]
```

หมายเหตุ: Windows จำกัดการรันโปรแกรมจาก removable USB โดยอัตโนมัติด้วยเหตุผลด้านความปลอดภัย ให้ผู้ใช้เปิด executable ด้วยตนเองหนึ่งครั้ง แล้วเริ่มสแกนอัตโนมัติ ไม่พยายาม bypass AutoRun / AutoPlay policy

## 4. Functional requirements

Priority legend: **Must** = V1 ที่จำเป็นต่อ workflow; **Should** = ควรมีหาก API และเครื่องทดสอบรองรับ; **Later** = เลื่อนหลัง V1 ได้

### 4.1 Session & device identity

| ID | Requirement | Priority |
|---|---|---|
| FR-001 | เริ่ม Inspection Session ใหม่เมื่อเปิดโปรแกรมหรือกด New Inspection | Must |
| FR-002 | อ่าน Manufacturer, Model, Device Serial Number (ถ้ามี), BIOS Version และ OS Version | Must |
| FR-003 | สร้าง unique session ID และเวลาเริ่ม/สิ้นสุด เพื่อป้องกันรายงานเครื่องเดิมถูกเขียนทับ | Must |
| FR-004 | ให้กรอก Asset Tag, Technician ID หรือหมายเหตุได้โดยไม่จำเป็นต้องกรอกทุกช่อง | Should |
| FR-005 | แสดงความคืบหน้า ยกเลิกงานได้ และแจ้งหากบางโมดูลใช้สิทธิ์ไม่พอหรือไม่รองรับ | Must |

### 4.2 Automatic system scan

| ID | Module | Expected data / check | Priority |
|---|---|---|---|
| FR-010 | System inventory | Manufacturer, model, serial, BIOS, Windows version/architecture | Must |
| FR-011 | CPU | Model, cores/threads, current utilization, clock, temperature/power if exposed | Must |
| FR-012 | GPU | Integrated/discrete GPU model, driver, utilization/VRAM/temperature if exposed | Must |
| FR-013 | RAM | Total/available memory, module capacities, slot and configured speed when reported | Must |
| FR-014 | Storage | Physical disks, type, capacity, partitions/free space, SMART/NVMe health when accessible | Must |
| FR-015 | Battery | Design capacity, full-charge capacity, charge state, AC status, cycle count if available | Must |
| FR-016 | Cooling | Fan/rpm, sensor readings and available thermal indicators; never fabricate missing sensors | Should |
| FR-017 | Display | Connected displays, current resolution, refresh rate, internal panel identification when available | Must |
| FR-018 | Devices & drivers | Enumerate PnP devices; identify devices with problem codes, missing/disabled drivers | Must |
| FR-019 | Audio / camera / input | Enumerate available input/output endpoints and devices where supported | Must |
| FR-020 | Network | Wi-Fi, Ethernet, Bluetooth adapters, basic device/link state | Must |
| FR-021 | Windows health | OS activation status when available, relevant system/hardware/BSOD/unexpected shutdown events | Should |
| FR-022 | Security status | Read antivirus/firewall status when accessible; no automatic remediation | Should |
| FR-023 | Optional network check | User-triggered DNS, local gateway, ping/packet loss; internet tests are optional and not required | Should |

หมายเหตุ: Inventory / Load / Temperature ไม่ได้ยืนยันความเสถียรหรือสุขภาพฮาร์ดแวร์ทั้งหมด การสแกนไม่ต้องสร้างภาระโหลดหนักโดยอัตโนมัติ

### 4.3 Guided hardware tests

แต่ละ test ต้องระบุวัตถุประสงค์ วิธีทดสอบ สิ่งที่ผู้ตรวจต้องทำ ผลอัตโนมัติ (ถ้ามี) และปุ่ม Pass / Fail / Skip พร้อมหมายเหตุ โดยแสดงรายการที่ยังไม่ได้ทดสอบ

| ID | Test | Expected test behavior | Priority |
|---|---|---|---|
| FR-030 | Display | Fullscreen color patterns: black/white/red/green/blue; แนะนำให้ตรวจ dead/stuck pixel, สีผิดปกติ, แสงรั่ว, flicker; ออกจาก fullscreen ได้ตลอด | Must |
| FR-031 | Keyboard | แสดง layout ปุ่มและ highlight เมื่อรับ key-down/key-up; ตรวจปุ่มที่ยังไม่ได้กด ปุ่มค้าง และกดซ้ำ; รองรับ layout ที่ต่างกัน | Must |
| FR-032 | Touchpad | ให้ทดสอบ cursor, left/right click, scroll และ gesture ที่ระบบส่ง event ให้ได้ | Must |
| FR-033 | Speaker | เล่น test tone แยก left/right แบบปรับระดับเสียงได้ โดยผู้ตรวจยืนยันเสียงออกและไม่แตก | Must |
| FR-034 | Microphone | เลือก input, แสดงระดับสัญญาณ, ให้พูดและฟังผลกลับ; ไม่บันทึกเสียงถาวรโดย default | Must |
| FR-035 | Webcam | ให้ผู้ตรวจเปิดกล้องโดยสมัครใจ แสดง live preview และยืนยันภาพ; ตรวจ privacy shutter/permission | Must |
| FR-036 | USB-A / USB-C | แนะนำให้เสียบอุปกรณ์ทดสอบทีละพอร์ต ตรวจ arrival/removal หรืออ่านอุปกรณ์ที่พบ ผู้ตรวจระบุพอร์ตจริง | Must |
| FR-037 | Charger | แสดง AC connected/disconnected และ charging state ระหว่างที่ผู้ตรวจสลับ Adapter อย่างปลอดภัย | Must |
| FR-038 | External display | ให้เชื่อมต่อ HDMI/DisplayPort/USB-C display ถ้ามีพอร์ต; ตรวจ enumeration และให้ยืนยันภาพ | Should |
| FR-039 | Audio jack | ตรวจ headset/headphone เมื่อเชื่อมต่อ หาก driver/endpoint แสดงข้อมูล และให้ผู้ตรวจยืนยันเสียง | Should |
| FR-040 | Bluetooth / Wi-Fi | ทดสอบ adapter หรือเชื่อมต่อ test device/network โดยผู้ตรวจอนุญาต | Should |
| FR-041 | Ethernet / SD reader | ทดสอบเชื่อมต่ออุปกรณ์หรือ test media หากเครื่องมี hardware นั้น | Should |
| FR-042 | Extra notebook devices | Touchscreen, fingerprint reader, keyboard backlight, privacy controls, lid sensor; brand/model dependent | Later |

**ข้อจำกัด:** ปุ่ม Fn บางปุ่ม/gesture บางชนิดไม่ถูกส่งเป็น key event ปกติ; เสียงแตกหรือแสงรั่วไม่สามารถตรวจผ่าน API อย่างเดียว; USB-C ไม่ได้แปลว่ารองรับ charging/video/data ทุกโหมด ข้อมูลดังกล่าวต้องใช้การยืนยันจากผู้ตรวจ หรือระบุ Not Supported / Inconclusive ไม่ควรขึ้น Pass โดยเดา

ในการทดสอบ USB ให้ใช้ Flash Drive หรือ test device ตัวที่สอง ห้ามถอด USB ที่กำลังรัน LapAudit และบันทึกรายงานอยู่

### 4.4 Physical inspection

| ID | Check | Priority |
|---|---|---|
| FR-050 | ฝาเครื่อง ฐานเครื่อง รอยบุบ รอยแตก รอยขีดข่วน | Must |
| FR-051 | บานพับ จอ กรอบจอ และการกาง/พับ | Must |
| FR-052 | ปุ่มคีย์บอร์ด Touchpad ฝาปิด พอร์ต และน็อต | Must |
| FR-053 | Adapter/สายไฟ สภาพภายนอกแบตเตอรี่ (เมื่อเห็นได้โดยไม่ต้องแกะเครื่อง) และเสียงพัดลม | Must |
| FR-054 | ให้บันทึกหมายเหตุและ defect ต่อรายการได้ รูปหลักฐานเป็น optional โดยผู้ตรวจอนุญาต | Should |

หากพบแบตเตอรี่บวม สายชาร์จเสียหาย หรือสัญญาณด้านความปลอดภัย ให้หยุดการทดสอบที่เกี่ยวข้อง ไม่บังคับเปิดเครื่อง/ชาร์จ/Stress Test ต่อ

### 4.5 Optional deep diagnostic mode (post-V1)

| ID | Requirement | Priority |
|---|---|---|
| FR-060 | CPU/RAM stability test with controlled duration | Later |
| FR-061 | GPU/VRAM stability test | Later |
| FR-062 | Storage read-only self-test / scan when supported | Later |
| FR-063 | Show warning, require explicit start, monitor thermal/error state, allow cancellation and safe stop | Must if deep tests are implemented |
| FR-064 | Reboot-based memory diagnostics or pre-boot mode only as an explicit separate workflow | Later |

ไม่ใช่ข้อบังคับของ V1; ห้ามใช้ destructive disk write test, auto repair, benchmark หนัก หรือ reboot โดยไม่แจ้งและได้รับอนุญาต โปรแกรมบน Windows ไม่สามารถยืนยัน RAM ทั้งหมดหรือ PSU/electrical health ได้สมบูรณ์

### 4.6 Diagnostics results & report

| ID | Requirement | Priority |
|---|---|---|
| FR-070 | รองรับ PASS, FAIL, WARNING, NOT_TESTED และ NOT_SUPPORTED พร้อมสถานะ ERROR/INCONCLUSIVE และเหตุผลเมื่อจำเป็น | Must |
| FR-071 | แยกผลที่ระบบตรวจอัตโนมัติ (Automatic) จากผลที่ผู้ตรวจยืนยัน (Manual) | Must |
| FR-072 | แสดงผลรายโมดูล ค่าอ้างอิงที่อ่านได้ หน่วย แหล่งข้อมูล เวลา และข้อความอธิบาย | Must |
| FR-073 | หน้า Review สรุปรายการผ่าน ไม่ผ่าน เตือน ข้าม และไม่รองรับ โดยไม่ตีความข้อมูลที่ขาดว่า Pass | Must |
| FR-074 | รองรับการย้อนตรวจซ้ำและแก้หมายเหตุ ก่อน finalizing inspection; เก็บผลครั้งล่าสุดและเวลาตรวจ | Must |
| FR-075 | Export JSON (machine-readable) และ HTML (human-readable) ที่เปิด offline ได้ | Must |
| FR-076 | เก็บรายงานใน Reports ของ USB โดยแยกตามเครื่องและ session; ห้ามเขียนทับรายงานเดิม | Must |
| FR-077 | Export PDF/printable report และ index รายงานหลายเครื่องใน USB | Should |
| FR-078 | Optional health score / overall verdict พร้อมเหตุผล กฎและ coverage; ไม่ใช้คะแนนลอย ๆ | Later |

ตัวอย่างแนวทางสรุป overall: มีรายการ FAIL → Failed inspection; ไม่มี FAIL แต่มี Warning → Pass with issues; มีรายการสำคัญยังไม่ตรวจ/ไม่รองรับ → Incomplete หรือ Inconclusive ไม่ควรแสดงว่า Fully Passed โดยไม่บอก coverage

## 5. Non-functional requirements

| ID | Requirement | Priority |
|---|---|---|
| NFR-001 | Portable: ไม่ต้องติดตั้งตัวแอปหรือ runtime แยกบนเครื่องเป้าหมายสำหรับ standard mode | Must |
| NFR-002 | Offline-first: การสแกน ตรวจอุปกรณ์ และออกรายงานหลักไม่ต้องใช้อินเทอร์เน็ต | Must |
| NFR-003 | Target Windows x64 เป็นอันดับแรก; รองรับ Windows 11 และทดสอบ Windows 10 compatibility แยกตาม build/edition | Must |
| NFR-004 | Hardware-agnostic: detect capabilities; ระบบทำงานต่อได้หาก OEM ไม่เปิดเผย sensor หรือ API ไม่รองรับ | Must |
| NFR-005 | Safe and read-only by default; ไม่แก้ registry/system settings, ไม่ install driver เงียบ ๆ, ไม่ปิด security feature, ไม่ reboot อัตโนมัติ | Must |
| NFR-006 | Least privilege: ขอ elevation เฉพาะ advanced operation ที่จำเป็น และมี fallback เมื่อผู้ใช้ไม่อนุญาต | Must |
| NFR-007 | Privacy: ไม่เก็บไฟล์ส่วนตัว password Wi-Fi profile credential ประวัติท่องเว็บ หรือ raw camera/mic stream; ไม่ส่ง telemetry ออกเครื่อง | Must |
| NFR-008 | Keyboard test จับ input เฉพาะขณะหน้า test active ไม่ทำ background keyboard logging; ไม่บันทึกข้อความที่พิมพ์ | Must |
| NFR-009 | UI responsive ระหว่าง scan; รองรับ timeout, cancellation, per-module failure, USB I/O error และ recover เมื่อทำได้ | Must |
| NFR-010 | ใช้ path relative to application root หรือ report directory ที่ตรวจจับจริง ห้าม hardcode drive letter | Must |
| NFR-011 | UI อ่านง่าย รองรับ keyboard navigation, scaling, progress, retry, skip และสถานะที่ไม่อาศัยสีอย่างเดียว | Must |
| NFR-012 | เครื่องที่ policy ปิดกั้น USB execution, camera, microphone หรือ driver ต้องแสดงข้อจำกัดอย่างชัดเจน ไม่ bypass | Must |
| NFR-013 | ตรวจสอบสิทธิ์เขียนและพื้นที่ USB ก่อน export; เขียนรายงานแบบ atomic เท่าที่ filesystem รองรับ | Must |
| NFR-014 | เก็บ version ของ app, diagnostic rule และ provider/tool ในรายงานเพื่อ trace ผลได้ | Should |
| NFR-015 | ระบุข้อมูลที่อ่อนไหว เช่น serial/asset tag; ให้ผู้ตรวจเลือกที่จัดเก็บ/จัดการการเข้าถึงรายงาน และมีนโยบาย retention ก่อนใช้จริงในองค์กร | Should |
| NFR-016 | Third-party licenses/notices, pinned dependencies, checksum และ code signing สำหรับ release ที่แจกจ่าย | Should |

Portable ไม่ได้แปลว่าไม่มีร่องรอยบนเครื่องเลย: Windows อาจมี execution log/cache หรือไฟล์ชั่วคราวจาก runtime; ต้องเปิดเผยข้อจำกัดและล้างเฉพาะไฟล์ชั่วคราวที่แอปสร้างเองเมื่อเหมาะสม

## 6. Proposed V1 scope vs later

### V1 (recommended MVP)

- Portable launch, auto scan และ device inventory
- Read-only Storage/Battery/Windows diagnostics
- Guided display, keyboard, touchpad, speaker, mic, webcam และ USB/charger tests
- Physical checklist
- Review / status / notes / HTML+JSON report
- Basic capability detection, offline, admin-optional

### V1+ / V2 (not yet committed)

- Advanced hardware sensors และ optional provider/driver mode ที่ผ่าน PoC
- Deep tests / thermal/load monitoring / reboot-based tests
- PDF & historical comparison / batch report index / optional SQLite
- Full device/port coverage และ OEM-specific features
- ARM64, pre-boot toolkit, fleet management, cloud integration (เฉพาะเมื่อมี requirement ใหม่)

## 7. V1 acceptance criteria (draft)

1. คัดลอก release folder ลง Flash Drive แล้วเปิด executable จากเครื่อง Windows x64 ที่เข้ากันได้ โดยไม่ต้องติดตั้ง .NET runtime แยกและไม่ต่อ internet
2. เปิดโปรแกรมแล้ว auto scan เริ่มทำงาน; UI ยังตอบสนองและสามารถ cancel/skip โมดูลได้
3. ทดสอบ Guided Hardware Test ครบ minimum set และสามารถบันทึก Pass/Fail/Skip พร้อมหมายเหตุได้; กดปุ่มจริง/เล่นเสียงแยก channel/แสดงสัญญาณ mic และ camera preview ได้เมื่อ permission/hardware รองรับ
4. ถ้า access denied, sensor missing หรืออุปกรณ์ไม่มีอยู่จริง ต้องแสดงสถานะและเหตุผลที่ตรงกับข้อมูล ไม่สร้างผลสมมติ
5. เขียนรายงาน HTML และ JSON ลง USB ได้พร้อม device/session ID; ตรวจเครื่องต่อไปโดยไม่เขียนทับรายงานก่อนหน้า; report เปิดดู offline ได้
6. ทดสอบ standard user และ administrator แยกกัน; เครื่องที่ไม่อนุญาต elevation ยังสามารถตรวจ test ที่ไม่ต้องใช้สิทธิ์สูงได้
7. สแกนเทียบค่ากับ reference tools บน Notebook จริงหลายรุ่น; ทดสอบทั้ง Intel/AMD, iGPU/dGPU, NVMe/SATA เมื่อมีอุปกรณ์ทดสอบ และบันทึก compatibility matrix
8. ไม่มี auto repair/format/registry edit/driver installation ที่เกิดโดยไม่ได้อนุญาต; ไม่มีการเก็บ raw keyboard text หรือ camera/microphone recording ถาวรใน standard workflow

## 17. คำถามที่ยังเปิดอยู่

- จะกำหนด Windows รุ่นย่อยและ build ขั้นต่ำไว้ที่ใด ต้องรองรับ x86 หรือ ARM64 หรือไม่
- รายการใดต้องตรวจให้ครบก่อนสรุปผล และใช้เกณฑ์ใดสำหรับแต่ละรุ่น
- V1 จำเป็นต้องมี PDF รูปหลักฐาน การเข้ารหัสรายงาน หรือประวัติหลายเครื่องหรือไม่
- จะใช้ชื่อและภาพลักษณ์ใด รองรับภาษาไทย อังกฤษ หรือทั้งสองภาษา และเลือกสัญญาอนุญาตกับรูปแบบการแจกจ่ายอย่างไร

ดูประเด็นไดรเวอร์เซนเซอร์ใน [ADR-001](decisions/ADR-001-windows-stack.md)
