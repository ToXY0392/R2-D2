# Builds R2.ico (icon.ps1: the R2 silhouette from the menu) then compiles R2.exe with the Windows C# compiler.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $here "icon.ps1")
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /r:System.Windows.Forms.dll /win32icon:"$here\R2.ico" /out:"$here\R2.exe" "$here\R2.cs"
