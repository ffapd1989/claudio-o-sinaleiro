$ErrorActionPreference = 'Stop'
$appFolder = Join-Path $env:LOCALAPPDATA 'claudio-o-sinaleiro'
New-Item -ItemType Directory -Force $appFolder | Out-Null
$updater = Join-Path $appFolder 'update.ps1'
Copy-Item (Join-Path $PSScriptRoot 'update.ps1') $updater -Force

$arguments = "--headless powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$updater`" -Source `"$PSScriptRoot`""
$action = New-ScheduledTaskAction -Execute 'conhost.exe' -Argument $arguments
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 10)
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 10)
Register-ScheduledTask -TaskName 'Claudio-O-Sinaleiro (update)' -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null

& powershell -NoProfile -ExecutionPolicy Bypass -File $updater -Source $PSScriptRoot
if (-not (Test-Path (Join-Path $appFolder 'installed.txt'))) {
    throw "The first build failed; see $(Join-Path $appFolder 'last-build.log')"
}
Write-Host "Installed. The Sinaleiro starts at sign-in and updates itself from origin/main every 10 minutes."
