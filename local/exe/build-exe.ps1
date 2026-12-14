# Fabrique R2.ico (icone.ps1 : silhouette de R2 du menu) puis compile R2.exe avec le compilateur C# de Windows.
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $here "icone.ps1")
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /r:System.Windows.Forms.dll /win32icon:"$here\R2.ico" /out:"$here\R2.exe" "$here\R2.cs"
