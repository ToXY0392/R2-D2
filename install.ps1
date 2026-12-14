<#
  R2-D2 — installation complète sous Windows 10/11 (A à Z)
  Usage :  powershell -ExecutionPolicy Bypass -File .\install.ps1
  Options : -WriteRoot "D:\MesProjets"   zone où R2 peut écrire (défaut : C:\Dev\Projects)
            -SkipEncyclo                 ne pas télécharger l'encyclopédie (≈ 20 min, 40 Mo)
            -SkipModel                   ne pas télécharger le modèle (9,6 Go)
  Le script est relançable : chaque étape déjà faite est sautée.
#>
param([string]$WriteRoot = 'C:\Dev\Projects', [switch]$SkipEncyclo, [switch]$SkipModel)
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

Write-Host '=== R2-D2 : séquence d''activation ===' -ForegroundColor Cyan

Step 1 'Matériel'
$gpu = Get-CimInstance Win32_VideoController | Select-Object -First 1 -ExpandProperty Name
$ram = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB)
$free = [math]::Round((Get-PSDrive C).Free / 1GB)
Write-Host "  GPU : $gpu | RAM : $ram Go | Libre sur C: : $free Go"
if ($ram -lt 16) { Write-Warning '16 Go de RAM minimum conseillés.' }
if ($free -lt 15 -and -not $SkipModel) { throw 'Il faut au moins 15 Go libres sur C: pour le modèle.' }

Step 2 'Node.js'
if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
  winget install --id OpenJS.NodeJS.LTS -e --silent --accept-package-agreements --accept-source-agreements
  Refresh-Path
}
Ok ("Node " + (node --version))

Step 3 'LM Studio'
if (-not (Test-Path $lms)) {
  if (-not (Get-Command 'LM Studio' -ErrorAction SilentlyContinue)) {
    winget install --id ElementLabs.LMStudio -e --silent --accept-package-agreements --accept-source-agreements
  }
  $app = Get-ChildItem "$env:LOCALAPPDATA\Programs" -Recurse -Filter 'LM Studio.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($app) { Start-Process $app.FullName; Write-Host '  Premier lancement de LM Studio (création de la CLI lms)...' }
  for ($i = 0; $i -lt 60 -and -not (Test-Path $lms); $i++) { Start-Sleep 2 }
  if (-not (Test-Path $lms)) { throw 'lms.exe introuvable : ouvre LM Studio une fois, puis relance install.ps1.' }
}
Ok 'LM Studio + lms'

Step 4 'Modèle Ministral 3 14B (Q5_K_M, 9,6 Go)'
if (-not $SkipModel) {
  if (-not (Test-Path $modelFile)) {
    New-Item -ItemType Directory -Force $modelDir | Out-Null
    $part = "$modelFile.part"
    for ($i = 1; $i -le 20; $i++) {
      curl.exe -L -C - --retry 5 --retry-delay 3 -o $part $modelUrl
      if ($LASTEXITCODE -eq 0) { break }
      Write-Host "  Coupure, reprise ($i)..." -ForegroundColor DarkYellow
    }
    if ($LASTEXITCODE -ne 0) { throw 'Téléchargement du modèle impossible.' }
    Move-Item $part $modelFile -Force
  }
  # LM Studio n'indexe les fichiers posés à la main qu'après un redémarrage
  if (-not ((& $lms ls 2>$null) -match 'ministral-3-14b')) {
    Get-Process 'LM Studio' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep 2
    $app = Get-ChildItem "$env:LOCALAPPDATA\Programs" -Recurse -Filter 'LM Studio.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($app) { Start-Process $app.FullName; Start-Sleep 8 }
  }
  Ok 'Modèle présent'
}

Step 5 'Zone d''écriture de R2'
New-Item -ItemType Directory -Force $WriteRoot | Out-Null
[Environment]::SetEnvironmentVariable('R2_WRITE', $WriteRoot, 'User'); $env:R2_WRITE = $WriteRoot
Ok "R2 écrit seulement dans $WriteRoot (lecture : tous les lecteurs ; suppression : Corbeille après validation)"

Step 6 'Interface locale'
node (Join-Path $local 'build.js')
Ok 'local/index.html généré'

Step 7 'Encyclopédie (Star Wars Wiki FR, CC BY-SA)'
if ($SkipEncyclo) { Write-Host '  Sautée (relance plus tard : node local\encyclo.js --tout)' }
elseif (Test-Path (Join-Path $local 'encyclo\pages.jsonl')) { node (Join-Path $local 'encyclo.js') --maj; Ok 'Encyclopédie mise à jour' }
else { node (Join-Path $local 'encyclo.js') --tout; Ok 'Encyclopédie téléchargée' }

Step 8 'R2.exe + raccourcis'
& (Join-Path $local 'exe\build-exe.ps1')
& (Join-Path $local 'exe\raccourcis.ps1')
Ok 'Raccourci « R2-D2 » sur le Bureau et dans le menu Démarrer'

Write-Host "`n=== R2 est en ligne. Double-clique sur « R2-D2 » ou lance : .\local\lancer-r2.ps1 ===" -ForegroundColor Cyan
