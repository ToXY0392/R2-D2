# Crée les raccourcis "R2-D2" (Bureau + menu Démarrer) vers R2.exe, avec l'icône R2.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $here 'R2.exe'
$sh = New-Object -ComObject WScript.Shell
foreach ($dir in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) {
  $l = $sh.CreateShortcut((Join-Path $dir 'R2-D2.lnk'))
  $l.TargetPath = $exe
  $l.WorkingDirectory = $here
  $l.IconLocation = (Join-Path $here 'R2.ico')
  $l.Description = 'R2-D2 local (LM Studio)'
  $l.Save()
  Write-Host ('Raccourci cree : ' + (Join-Path $dir 'R2-D2.lnk'))
}
