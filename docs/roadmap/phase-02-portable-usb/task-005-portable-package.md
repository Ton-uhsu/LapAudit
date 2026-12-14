# TASK-005 · จัดชุด win-x64 แบบพกพา

[Phase 02](README.md) · มีโค้ด รอตรวจรับ · [ข้อกำหนด](../../01-requirements.md) RAW-001 RAW-006 NFR-001 NFR-002 NFR-003 NFR-012

**งานที่เกี่ยวข้องก่อนเริ่ม** TASK-003

ทดลอง publish แบบ self-contained เป็นโฟลเดอร์ เริ่มด้วย Probe แล้วใช้วิธีเดียวกันกับแอปเมื่อมี UI

## เกณฑ์ตรวจรับที่เสนอ

- [ ] เปิด executable เองจาก USB บน Windows 11 x64 ที่ไม่มี runtime แยกและออฟไลน์ได้
- [ ] ไม่มีขั้นตอนติดตั้งหรือ AutoRun ระบุข้อจำกัดเมื่อเครื่องปิดกั้นการเปิดจาก USB โดยเคารพ policy

ดูขั้นตอนตรวจและผลที่ [TEST-002](test-002-portable-launch/README.md)
