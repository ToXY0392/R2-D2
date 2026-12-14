# Creates the "R2-D2" shortcuts (Desktop + Start menu) to R2.exe, with the R2 icon.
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
  Write-Host ('Shortcut created: ' + (Join-Path $dir 'R2-D2.lnk'))
}
