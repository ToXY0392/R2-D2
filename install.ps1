<#
  R2-D2 — full installation on Windows 10/11 (A to Z)
  Usage:   powershell -ExecutionPolicy Bypass -File .\install.ps1
  Options: -WriteRoot "D:\MyProjects"   restrict R2 writes to one folder (default: your profile, C:\Dev, other drives)
           -SkipEncyclo                 skip the encyclopedia download (~20 min, 40 MB)
           -SkipModel                   skip the model download (9.6 GB)
  Re-runnable: every step already done is skipped.
#>
param([string]$WriteRoot = '', [switch]$SkipEncyclo, [switch]$SkipModel)
$ErrorActionPreference = 'Stop'
$root  = Split-Path -Parent $MyInvocation.MyCommand.Path
$local = Join-Path $root 'local'
$lms   = Join-Path $env:USERPROFILE '.lmstudio\bin\lms.exe'
$modelDir  = Join-Path $env:USERPROFILE '.lmstudio\models\mistralai\Ministral-3-14B-Instruct-2512-GGUF'
$modelFile = Join-Path $modelDir 'Ministral-3-14B-Instruct-2512-Q5_K_M.gguf'
$modelUrl  = 'https://huggingface.co/mistralai/Ministral-3-14B-Instruct-2512-GGUF/resolve/main/Ministral-3-14B-Instruct-2512-Q5_K_M.gguf'
function Step($n, $t) { Write-Host "`n[$n/8] $t" -ForegroundColor Yellow }
function Ok($t) { Write-Host "  OK  $t" -ForegroundColor Green }
function Refresh-Path { $env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User') }
function Find-LMStudio { Get-ChildItem "$env:LOCALAPPDATA\Programs" -Recurse -Filter 'LM Studio.exe' -ErrorAction SilentlyContinue | Select-Object -First 1 }

Write-Host '=== R2-D2: activation sequence ===' -ForegroundColor Cyan

Step 1 'Hardware'
$gpu = Get-CimInstance Win32_VideoController | Select-Object -First 1 -ExpandProperty Name
$ram = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB)
$free = [math]::Round((Get-PSDrive C).Free / 1GB)
Write-Host "  GPU: $gpu | RAM: $ram GB | Free on C: $free GB"
if ($ram -lt 16) { Write-Warning '16 GB of RAM or more is recommended.' }
if ($free -lt 15 -and -not $SkipModel) { throw 'At least 15 GB free on C: is needed for the model.' }

Step 2 'Node.js'
if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
  winget install --id OpenJS.NodeJS.LTS -e --silent --accept-package-agreements --accept-source-agreements
  Refresh-Path
}
Ok ('Node ' + (node --version))

Step 3 'LM Studio'
if (-not (Test-Path $lms)) {
  if (-not (Find-LMStudio)) {
    winget install --id ElementLabs.LMStudio -e --silent --accept-package-agreements --accept-source-agreements
  }
  $app = Find-LMStudio
  if ($app) { Start-Process $app.FullName; Write-Host '  First LM Studio launch (creates the lms CLI)...' }
  for ($i = 0; $i -lt 60 -and -not (Test-Path $lms); $i++) { Start-Sleep 2 }
  if (-not (Test-Path $lms)) { throw 'lms.exe not found: open LM Studio once, then run install.ps1 again.' }
}
Ok 'LM Studio + lms'

Step 4 'Model Ministral 3 14B (Q5_K_M, 9.6 GB)'
if (-not $SkipModel) {
  if (-not (Test-Path $modelFile)) {
    New-Item -ItemType Directory -Force $modelDir | Out-Null
    $part = "$modelFile.part"
    for ($i = 1; $i -le 20; $i++) {
      curl.exe -L -C - --retry 5 --retry-delay 3 -o $part $modelUrl
      if ($LASTEXITCODE -eq 0) { break }
      Write-Host "  Connection lost, resuming ($i)..." -ForegroundColor DarkYellow
    }
    if ($LASTEXITCODE -ne 0) { throw 'Model download failed.' }
    Move-Item $part $modelFile -Force
  }
  # LM Studio only indexes manually placed files at startup
  if (-not ((& $lms ls 2>$null) -match 'ministral-3-14b')) {
    Get-Process 'LM Studio' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep 2
    $app = Find-LMStudio
    if ($app) { Start-Process $app.FullName; Start-Sleep 8 }
  }
  Ok 'Model present'
}

Step 5 'R2 write zone'
if ($WriteRoot) {
  New-Item -ItemType Directory -Force $WriteRoot | Out-Null
  [Environment]::SetEnvironmentVariable('R2_WRITE', $WriteRoot, 'User'); $env:R2_WRITE = $WriteRoot
  Ok "R2 writes only in $WriteRoot"
} else {
  Ok "R2 writes in your profile (not AppData or dot folders), C:\Dev and other drives"
}

Step 6 'Local interface and document readers'
Push-Location $root
try {
  npm ci --omit=dev
  if ($LASTEXITCODE -ne 0) { throw 'Node dependency installation failed.' }
} finally { Pop-Location }
node (Join-Path $local 'build.js')
Ok 'Document readers installed and local/index.html built'

Step 7 'Encyclopedia (French Star Wars Wiki, CC BY-SA)'
if ($SkipEncyclo) { Write-Host '  Skipped (run later: node local\encyclo.js --full)' }
elseif (Test-Path (Join-Path $local 'encyclo\pages.jsonl')) { node (Join-Path $local 'encyclo.js') --update; Ok 'Encyclopedia updated' }
else { node (Join-Path $local 'encyclo.js') --full; Ok 'Encyclopedia downloaded' }

Step 8 'R2.exe + shortcuts'
& (Join-Path $local 'exe\build-exe.ps1')
& (Join-Path $local 'exe\shortcuts.ps1')
Ok '"R2-D2" shortcut on the Desktop and in the Start menu'

Write-Host "`n=== R2 is online. Double-click \"R2-D2\" or run: .\local\start-r2.ps1 ===" -ForegroundColor Cyan
