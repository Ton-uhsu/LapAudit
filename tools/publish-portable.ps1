[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$name = "LapAudit-$version-win-x64"
$dest = Join-Path $root ('out\release\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$folder = Join-Path $dest $name
if (Test-Path -LiteralPath $dest) { throw 'Use a new release directory.' }
New-Item -ItemType Directory -Path $folder | Out-Null
dotnet publish (Join-Path $root 'src\LapAudit.App\LapAudit.App.csproj') -c Release -r win-x64 --self-contained true -p:DebugType=None -o $folder -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }

$licenses = New-Item -ItemType Directory -Path (Join-Path $folder 'LICENSES')
$deps = (Get-Content (Join-Path $folder 'LapAudit.deps.json') -Raw | ConvertFrom-Json).libraries.PSObject.Properties.Name
$deps | Sort-Object | Set-Content -Encoding UTF8 (Join-Path $licenses.FullName 'components.txt')
$packages = (Get-Content (Join-Path $root 'src\LapAudit.App\obj\project.assets.json') -Raw | ConvertFrom-Json).packageFolders.PSObject.Properties.Name | Select-Object -First 1
foreach ($entry in $deps) {
    $package = ($entry -replace '^runtimepack\.','').ToLowerInvariant()
    $base = Join-Path $packages $package
    $prefix = $package.Replace('/','-')
    foreach ($notice in @('LICENSE.TXT','LICENSE','THIRD-PARTY-NOTICES.TXT')) {
        $file = Join-Path $base $notice
        if (Test-Path -LiteralPath $file) {
            Copy-Item -LiteralPath $file -Destination (Join-Path $licenses.FullName "$prefix-$notice")
        }
    }
}
$mit = Get-ChildItem -LiteralPath $licenses.FullName -Filter 'microsoft.netcore.app.runtime*-LICENSE.TXT' | Select-Object -First 1
if (!$mit) { throw 'Missing runtime license' }
(Get-Content -LiteralPath $mit.FullName -Raw).Replace('.NET Foundation and Contributors','Mark Heath 2023 (NAudio.Core and NAudio.WinMM 2.2.1)') | Set-Content -Encoding UTF8 (Join-Path $licenses.FullName 'NAudio-MIT.txt')
'Microsoft.Windows.SDK.NET.Ref: https://aka.ms/WinSDKLicenseURL' | Set-Content -Encoding UTF8 (Join-Path $licenses.FullName 'WindowsSDK.txt')
Copy-Item -LiteralPath (Join-Path $root 'docs\guides\usb-field-check.md') -Destination (Join-Path $folder 'START-HERE.txt')
if (Test-Path -LiteralPath (Join-Path $folder 'Reports')) { throw 'Refusing to package inspection reports' }
$zip = Join-Path $dest "$name.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($folder,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash
"$hash  $name.zip" | Set-Content -Encoding ASCII -LiteralPath "$zip.sha256"
Write-Output $zip
