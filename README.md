# LapAudit

LapAudit 0.2.1 is a Windows x64 test build for the V1 inspection workflow. It scans the
machine, guides hardware checks, records physical defects and writes local HTML and JSON.
The current package is unsigned. Physical USB and multi-device acceptance are pending.

In 0.2.1 the keyboard test takes focus on entry. Esc pauses it. Click the keyboard
or the resume button after editing notes. This test only handles focused key events.

- [USB field checklist (Thai)](docs/guides/usb-field-check.md)
- [Documentation](docs/00-documentation-index.md) · [Roadmap](docs/02-project-roadmap.md)
- [Release evidence and open checks](docs/roadmap/phase-06-release-validation/test-006-release-candidate/results.md)

## Desktop and portable build

Extract the entire ZIP and open `LapAudit.exe`. No SDK is needed for the self-contained build.
Reports include device identifiers. Keep them private. For development, run from the repository root.

```powershell
dotnet run --project src/LapAudit.App
.\tools\publish-portable.ps1
```

The script creates a fresh folder, ZIP and SHA-256 under `out/release/<timestamp>/`.
The opt-in desktop smoke test uses real system data, skips manual verdicts and writes local
reports and screenshots under the specified directory.

```powershell
dotnet run -c Release --project tests/LapAudit.UITests -- out/ui-check
```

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

The probe runs the same automatic modules without opening WPF. Missing mandatory manual checks leave coverage incomplete.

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
| `src/LapAudit.App` | WPF session, guided checks, review and export. |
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
