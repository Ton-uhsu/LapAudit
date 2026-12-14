# LapAudit — Raw Requirements & Draft Tech Stack

> Portable Notebook Diagnostics · Plug. Scan. Verify.

- **Document:** Initial product brief / engineering handoff
- **Status:** Draft v0.1 — ยังไม่ใช่ Frozen Specification
- **Date:** 2026-12-14
- **Primary target:** Notebook บน Microsoft Windows
- **Working project name:** LapAudit

เอกสารนี้สรุปแนวคิดที่ผู้ใช้ต้องการจริง (Part A) และข้อเสนอเชิงเทคนิคเพื่อใช้เริ่มศึกษาหรือทำ PoC (Part B) แยกจากกันอย่างชัดเจน ห้ามตีความ Draft Tech Stack ว่าเป็นข้อบังคับที่อนุมัติแล้ว หรือถือว่าฟังก์ชันทุกข้อสามารถอ่านข้อมูลฮาร์ดแวร์ได้ทุกยี่ห้อและทุกรุ่น

---

# Part A — Raw Requirements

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

---

# Part B — Draft Tech Stack

> Recommended starting point, **not frozen**. ต้องทำ PoC และตรวจ compatibility/licensing ก่อนล็อก stack; เลือกแต่ละ dependency ตาม requirement ไม่ใช่ความทันสมัยหรือความคุ้นเคยเพียงอย่างเดียว

## 8. Stack overview

| Layer | Candidate / Recommended | Rationale |
|---|---|---|
| Language | C# | Native Windows API integration ผ่าน .NET / P/Invoke |
| Runtime | .NET 10 LTS | Modern .NET; self-contained publish; ทดสอบ OS support จริง |
| Desktop GUI | WPF + XAML | Windows-first, mature desktop tooling; ไม่ต้องใช้ browser runtime |
| Theme | WPF built-in Fluent + custom design system | Modern light/dark theme; ลด dependency |
| UI pattern | MVVM / CommunityToolkit.Mvvm | แยก view กับ workflow/test logic |
| App architecture | Modular monolith | Single offline process/app with independent test modules; optional elevated helper only when required |
| System inventory | System.Management / WMI/CIM; Win32 APIs | Inventory, device information, compatibility |
| Hardware sensors | LibreHardwareMonitorLib (optional capability-aware provider) | CPU/GPU/fan/temperature/load; driver-dependent fields |
| Storage | Windows Storage reliability counters + smartmontools `smartctl` JSON fallback | Native counters + richer SATA/NVMe SMART when accessible |
| Battery | Win32 battery device API (SetupAPI + battery IOCTL); fallback to Windows power report | Design/full charge capacity and charging status |
| Device status/ports | SetupAPI / CfgMgr32 / device notifications | PnP enumeration, problem codes, device arrival/removal |
| Keyboard | WPF input + Raw Input when needed | Foreground test, scancode/device-aware handling where available |
| Display | WPF fullscreen test patterns + QueryDisplayConfig | Visual test + detected display config |
| Touchpad | WPF input/pointer events | Practical guided test; gestures depend on OEM/OS |
| Audio | NAudio (stable compatible version) / WASAPI | Playback and capture, endpoints, signal levels |
| Webcam | Windows Media Foundation (evaluate WinRT MediaCapture as alternative) | Local video capture/preview with permission checks |
| Network | .NET network APIs, Native WLAN, Bluetooth APIs if needed | Offline-first; user-initiated connection checks |
| Event logs | System.Diagnostics.EventLog / EventLogReader | Relevant hardware/system events; minimal data |
| Persistence | System.Text.Json + file system | No database required for per-session USB reports |
| Report | Self-contained HTML + JSON; PDF/print optional | Offline viewing, machine-readable result |
| Charts | WPF native controls or evaluate LiveCharts2 if needed | Optional; not core to guided inspection |
| Testing | xUnit; FlaUI (evaluate) | Unit test rules and desktop workflow; physical testing mandatory |
| Build / CI | Visual Studio with .NET desktop workload, Git, GitHub Actions Windows runner | Repeatable build, dependency restore, automated tests |
| Packaging | Self-contained portable folder, `win-x64` | Allow run from USB without separately installed .NET Runtime; native files/tools stay together |

Minimum build does not need React, WebView2, Electron, Docker, API server, Redis, external DB or internet connectivity. SQLite may be useful later for an optional report index, but JSON is sufficient as V1 source of truth.

## 9. Why this stack vs alternatives

| Candidate | Strength | Constraint for LapAudit |
|---|---|---|
| WPF + C# | Mature Windows-specific UI and interop; portable folder | Windows-only; XAML styling required |
| Avalonia + C# | Cross-platform GUI | Hardware integration still requires per-OS implementation; not needed for Windows-first V1 |
| WinUI 3 + C# | Modern native Windows UI | Windows App SDK deployment/dependency choices add complexity |
| Tauri + web UI | React-friendly | WebView2 runtime availability and native interop/sidecar complexity |
| Electron + web UI | Familiar web development stack | Bundled Chromium/Node and native access bridge are additional footprint |
| C++ + Qt | Strong native access and UI | Greater implementation/deployment complexity; license review |
| Python + PySide | Rapid exploration/PoC | Packaging, runtime/native dependencies and reliable distribution require validation |

The recommendation favors no separate browser runtime, predictable deployment, direct Windows-native API access, and maintainability. A separate UI route or language can be reconsidered if PoC shows an important limitation.

## 10. Architecture draft

```mermaid
flowchart TD
    A[WPF UI / Test Wizard] --> B[MVVM Session Controller]
    B --> C[Diagnostic Engine]
    C --> D[Automatic Scan Modules]
    C --> E[Guided Test Modules]
    C --> F[Physical Checklist]
    D --> G[Windows / Hardware Providers]
    E --> G
    G --> H[Windows API / Optional Hardware Tools]
    C --> I[Result Model]
    I --> J[HTML and JSON Report Engine]
    J --> K[Flash Drive Reports]
```

### Module boundaries

- **App:** windows/pages, navigation, user interactions, test progress, theme.
- **Core / Contracts:** inspection session, device identity, result/status model, configurable rule metadata, test interfaces; no dependency on presentation.
- **Diagnostics:** orchestrates scan and guided steps, handles timeout/cancellation, capability checks, state transitions and result aggregation.
- **Windows:** Win32/COM/WMI/CIM/device-specific adapters.
- **Hardware:** sensor and storage providers, wrappers for optional external tools, permission and capability detection.
- **Reporting:** HTML template, JSON schema and export validation, output paths and report finalization.
- **Optional advanced helper:** only if a provider needs elevation; minimal read-only interface; user consent, code-signing and trusted executable validation; no arbitrary command execution exposed to UI.

Each module should expose capability detection, required permissions, cancellation/timeout, typed output and a reason code when results cannot be obtained. UI must never directly read arbitrary process output or treat missing values as zero.

## 11. Draft project structure

```text
LapAudit/
├── LapAudit.sln
├── src/
│   ├── LapAudit.App/
│   ├── LapAudit.Core/
│   ├── LapAudit.Contracts/
│   ├── LapAudit.Diagnostics/
│   ├── LapAudit.Windows/
│   ├── LapAudit.Hardware/
│   └── LapAudit.Reporting/
├── tests/
│   ├── LapAudit.UnitTests/
│   ├── LapAudit.IntegrationTests/
│   └── LapAudit.UITests/
├── assets/
│   ├── audio/
│   └── display-patterns/
├── tools/
├── docs/
└── .github/workflows/
```

ไม่จำเป็นต้องสร้างทุก project ตั้งแต่วันแรก ทำ vertical slice ก่อนแล้วจึงแยกตาม responsibility เมื่อมีความจำเป็นจริง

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

## 13. Portable build & distribution draft

```powershell
dotnet publish src/LapAudit.App/LapAudit.App.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true
```

Draft release folder layout:

```text
LapAudit-USB/
├── LapAudit.exe
├── [runtime / application libraries]
├── Assets/
├── Tools/
│   └── smartmontools/
├── LICENSES/
└── Reports/
    └── <sanitized-device-id>/
        └── <timestamp>-<unique-session-id>/
            ├── report.json
            └── report.html
```

Use `AppContext.BaseDirectory` or a verified user-selected destination, never a hard-coded drive letter. Do not infer device identity from a blank or OEM-placeholder serial; fall back to a stable/sanitized label plus unique session ID. If USB is read-only/removed/full, inform the user and preserve the in-memory report for a new destination if possible.

Prefer portable folder initially. .NET single-file distribution can extract native binaries to disk, and some external tools need accompanying files. It does not eliminate all traces or guarantee that device policies permit execution. Do not depend on bypassing Windows SmartScreen/Smart App Control or UAC. Sign release binaries before wider distribution and validate the packaged release on clean test systems.

## 14. Engineering risks / validation gates

| Risk | Mitigation / Proof required |
|---|---|
| Some sensors depend on kernel driver/admin or OEM support | PoC on real notebooks with normal permissions first; optional advanced mode; no silent driver installation, no weakening Windows security |
| SMART access varies by RAID/VMD controller, USB bridge, NVMe/SATA driver and policy | Use native reliability counters + tested read-only smartctl queries; record unknown/unsupported accurately; interpret smartctl exit bitmask per docs |
| Windows 10 support varies by edition/build and lifecycle | Windows 11 x64 primary; document compatibility-tested Windows 10 editions/builds separately; don't promise universal support |
| Fn/hotkeys, touchpad gestures, USB-C capabilities may not be exposed | Capability detection plus manual checks, not false failures |
| Camera/mic are permission-controlled | Request only in active guided test; preview in memory; handle access denied; no raw recordings by default |
| Sensitive report values: serial/event logs/asset info | Minimize fields and filter log payload; opt-in evidence; controlled retention; no cloud upload |
| Portable USB application can be blocked by security policy | Explicit launch, signed release, approved endpoint policy; no bypass |
| Third-party redistributables have license obligations | Review actual selected releases and driver/module licenses; retain LICENSE and third-party notices; fulfill redistribution obligations |
| Elevated app loading libraries alongside USB-writable files | Do not elevate arbitrary USB contents; isolate and validate trusted helper/dependencies; avoid arbitrary command strings |
| Synthetic tests cannot replace real hardware verification | Compatibility matrix plus physical test devices and comparison against trusted reference tools |

## 15. Implementation plan draft (priority order)

1. **PoC:** C# console app returning actual system inventory, battery and storage information as JSON. Validate on at least one real Notebook against Windows battery report and trusted reference utilities. No UI mock data in real scanning path.
2. **Portable release PoC:** self-contained x64 package from USB, offline, with standard-user/administrator capability checks. Validate paths, report write and lack of separate runtime installation.
3. **Vertical slice UI:** device summary → auto scan → keyboard or display guided test → review → report export; simple WPF layout and clean state model.
4. **Guided test expansion:** speaker, mic, camera, touchpad, USB and charger; explicit permissions and capability detection.
5. **Physical checklist & report:** consistent statuses, repeat tests, notes, HTML/JSON report, coverage, failure handling.
6. **Compatibility / release hardening:** test true hardware, disconnected permissions, no network, blocked/unavailable sensors, multiple sessions and USB errors; review dependencies/licenses and packaging/signing.
7. **Later:** evaluate advanced hardware sensors, deep stress tests, PDF, report index, ARM64 and other optional features only after MVP quality is demonstrated.

## 16. References for technical validation

Sources researched during architecture discussion (2026-12-14); recheck version-specific behavior and license terms at implementation time.

- Microsoft .NET support policy: https://dotnet.microsoft.com/en-us/platform/support/policy
- Windows supported .NET versions: https://learn.microsoft.com/dotnet/core/install/windows
- .NET deployment: https://learn.microsoft.com/en-us/dotnet/core/deploying/
- .NET single-file deployment / extraction caveats: https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview
- WPF Fluent theme: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net90
- CommunityToolkit.Mvvm: https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/
- Windows App SDK deployment (WinUI alternative): https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/deploy-overview
- Avalonia supported platforms: https://docs.avaloniaui.net/docs/supported-platforms
- Tauri WebView2 distribution: https://v2.tauri.app/distribute/windows-installer/
- LibreHardwareMonitor source / license / driver notes: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
- smartmontools upstream / GPL-2 license: https://github.com/smartmontools/smartmontools/
- smartctl CLI documentation: https://github.com/smartmontools/smartmontools/blob/main/src/smartctl.8.in
- Windows storage reliability counters: https://learn.microsoft.com/en-us/powershell/module/storage/get-storagereliabilitycounter
- Windows battery information: https://learn.microsoft.com/en-us/windows/win32/power/battery-information-str
- Windows Raw Input: https://learn.microsoft.com/en-us/windows/win32/inputdev/about-raw-input
- NAudio: https://github.com/naudio/NAudio
- Media Foundation video capture enumeration: https://learn.microsoft.com/en-us/windows/win32/medfound/enumerating-video-capture-devices
- Windows camera permissions: https://learn.microsoft.com/en-us/windows/apps/develop/camera/camera-privacy-setting
- EventLogQuery: https://learn.microsoft.com/dotnet/api/system.diagnostics.eventing.reader.eventlogquery
- Windows AutoRun limitations: https://learn.microsoft.com/en-us/windows/win32/shell/autoplay-reg
- SmartScreen and signing: https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation

## 17. Open decisions (not blockers to PoC)

- Exact Windows minimum build/edition and whether supporting x86/ARM64 is justified.
- Whether V1 ships optional low-level sensor driver support or restricts itself to non-driver providers initially.
- Exact model-specific threshold/rule policy and mandatory inspection components; no universal health score until validated.
- Whether PDF, photo evidence, report encryption or batch history are required in V1.
- Exact product name, visual branding, language (Thai/English/bilingual), and eventual license/distribution model.

## 18. Handoff direction for coding agent

Treat Part A as the product goal and Part B as an initial technical recommendation. Start with the smallest real-hardware, read-only PoC and portable launch/export validation. Document measurement evidence, unsupported cases and alternative choices. Do not build a polished dashboard using simulated data and call it a working diagnostics tool. Do not expand into installer, cloud, background agent or destructive stress testing unless that scope is separately agreed. No framework or library version is frozen by this draft.
