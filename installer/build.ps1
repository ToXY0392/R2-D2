# Builds installer\out\R2-Setup.exe. Needs the .NET 10 SDK and Inno Setup 6.
param([string]$Version = '0.1.0')
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 is missing: winget install --id JRSoftware.InnoSetup -e' }
$app = Join-Path $here 'out\app'
if (Test-Path $app) { Remove-Item -Recurse -Force $app }
# Self-contained: the other PC does not need .NET.
dotnet publish (Join-Path $here '..\app\R2.App') -c Release -r win-x64 --self-contained -p:DebugType=none -o $app
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
& $iscc "/DVersion=$Version" (Join-Path $here 'R2.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed.' }
