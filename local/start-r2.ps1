# Starts R2 locally: LM Studio server + model + R2 bridge, then opens the app in the browser.
$lms = Join-Path $env:USERPROFILE '.lmstudio\bin\lms.exe'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
& $lms server start
& $lms load ministral-3-14b-instruct-2512 --identifier ministral-3-14b --gpu max --context-length 32768 -y
node (Join-Path $here 'build.js')
Start-Process 'http://localhost:8787'
node (Join-Path $here 'server.js')
