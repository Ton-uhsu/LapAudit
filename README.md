# LapAudit

Portable, offline Windows notebook inspection tool: open it from a USB stick, it scans the
machine automatically, walks the technician through hardware tests, then writes an HTML + JSON
report back to the USB.

Read the [documentation index](docs/00-documentation-index.md) first. That index is in Thai and
is the entry point for scope, roadmap and design.

## Status

Phase 01 (read-only scan) is implemented and verified on physical hardware. Guided hardware
tests, physical checklist, and the WPF shell are not implemented yet — see
[the roadmap](docs/02-project-roadmap.md).

## Requirements

- .NET 10 SDK (10.0.405 or later) for building
- Windows 11 x64 (Windows 10 untested)
- No elevation required for the automatic scan

## Build and test

```powershell
dotnet build LapAudit.slnx
dotnet test tests\LapAudit.UnitTests\LapAudit.UnitTests.csproj
```

## Run a scan now (headless)

There is no UI yet, so use the probe harness. It performs the real automatic scan and writes
the same report files the app will write.

```powershell
# Writes to <dir>\Reports\<device>\<timestamp>-<session>\{report.json,report.html}
dotnet run --project tools\LapAudit.Probe -- --out "D:\"
```

```powershell
# Print the JSON instead of writing files
dotnet run --project tools\LapAudit.Probe -- --dry-run
```

Options: `--out <dir>`, `--technician <id>`, `--asset-tag <tag>`, `--timeout <seconds>`,
`--dry-run`, `--help`.

## Layout

| Path | Purpose |
| --- | --- |
| `src/LapAudit.Contracts` | Result/report model and JSON contract. No dependencies. |
| `src/LapAudit.Core` | Session, verdict rules, path building, module abstractions. |
| `src/LapAudit.Windows` | WMI, battery IOCTL and P/Invoke providers. |
| `src/LapAudit.Hardware` | Optional capability-aware sensor providers (empty for now). |
| `src/LapAudit.Diagnostics` | Scan orchestration, timeout, isolation. |
| `src/LapAudit.Reporting` | JSON + self-contained HTML export. |
| `tests/LapAudit.UnitTests` | xUnit tests. |
| `tools/LapAudit.Probe` | Headless scan harness. |

## Guards the code enforces

- A missing reading is `null` with a reason code, never `0`.
- An unsupported module is `NOT_SUPPORTED`, never `PASS`.
- A required test without a conclusive result makes the session `INCOMPLETE`.
- Existing reports are never overwritten; every run gets its own session folder.
- OEM placeholder serials (`To be filled by O.E.M.`, `Default string`, …) never become the
  device folder name.
- No registry writes, no driver installation, no automatic repair.
