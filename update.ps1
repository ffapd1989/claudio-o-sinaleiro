param([string]$Source, [string]$AppFolder = (Join-Path $env:LOCALAPPDATA 'claudio-o-sinaleiro'))

function Read-Text([string]$path) {
    if (Test-Path -LiteralPath $path) { (Get-Content -LiteralPath $path -Raw).Trim() }
}

function Write-Text([string]$path, [string]$text) {
    $temporary = "$path.tmp"
    [IO.File]::WriteAllText($temporary, $text)
    Move-Item -LiteralPath $temporary -Destination $path -Force
}

function Save-Check([string]$AppFolder, [string]$Result) {
    Write-Text (Join-Path $AppFolder 'last-check.txt') "$Result $([DateTime]::UtcNow.ToString('o'))"
}

function Select-Obsolete($versions, [string[]]$inUse) {
    $newest = @($versions | Sort-Object LastWriteTime -Descending | Select-Object -First 2 | ForEach-Object { $_.FullName })
    @($versions | Where-Object { $newest -notcontains $_.FullName -and $inUse -notcontains $_.FullName })
}

function Invoke-Build([string]$Source, [string]$AppFolder, [string]$Commit, [string]$Output) {
    $ErrorActionPreference = 'Continue'
    $temporary = Join-Path ([IO.Path]::GetTempPath()) "sinaleiro-$Commit"
    Remove-Item -LiteralPath $temporary, "$temporary.zip" -Recurse -Force -ErrorAction SilentlyContinue
    try {
        git -C $Source archive --format=zip -o "$temporary.zip" $Commit
        Expand-Archive "$temporary.zip" $temporary
        $version = git -C $Source describe --tags --always $Commit
        & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $temporary 'build.ps1') -Output $Output -Version $version -Test *> (Join-Path $AppFolder 'last-build.log')
        $built = $LASTEXITCODE -eq 0 -and (Test-Path (Join-Path $Output 'Sinaleiro.exe'))
        if ($built) { Copy-Item (Join-Path $temporary 'update.ps1') (Join-Path $AppFolder 'update.ps1') -Force }
        $built
    }
    finally { Remove-Item -LiteralPath $temporary, "$temporary.zip" -Recurse -Force -ErrorAction SilentlyContinue }
}

function Invoke-Update {
    param([string]$AppFolder, [scriptblock]$Latest, [scriptblock]$Build, [scriptblock]$Register, [scriptblock]$Start, [scriptblock]$Notify)
    $installed = Read-Text (Join-Path $AppFolder 'installed.txt')
    $commit = & $Latest
    if (-not $commit) { return 'unreachable' }
    if ($commit -eq $installed) { return 'unchanged' }
    $versionFolder = Join-Path $AppFolder "versions\$commit"
    if (-not (& $Build $commit $versionFolder)) {
        Remove-Item -LiteralPath $versionFolder -Recurse -Force -ErrorAction SilentlyContinue
        $failed = Join-Path $AppFolder 'failed.txt'
        if ((Read-Text $failed) -ne $commit) {
            Write-Text $failed $commit
            & $Notify
        }
        return 'failed'
    }
    $exe = Join-Path $versionFolder 'Sinaleiro.exe'
    Write-Text (Join-Path $AppFolder 'current.txt') $exe
    & $Register $exe
    Write-Text (Join-Path $AppFolder 'installed.txt') $commit
    if (-not $installed) { & $Start $exe }
    $running = @(Get-Process Sinaleiro -ErrorAction SilentlyContinue | ForEach-Object { Split-Path $_.Path })
    $versions = Join-Path $AppFolder 'versions'
    if (Test-Path $versions) {
        Select-Obsolete (Get-ChildItem $versions -Directory) $running | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    }
    'installed'
}

if ($MyInvocation.InvocationName -eq '.') { return }
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $AppFolder | Out-Null
$mutex = New-Object Threading.Mutex($false, 'Global\claudio-o-sinaleiro-update')
try { $owned = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $owned = $true }
if (-not $owned) { $mutex.Dispose(); return }
try {
    $result = Invoke-Update -AppFolder $AppFolder `
        -Latest {
            git -C $Source fetch -q origin main 2>$null
            if ($LASTEXITCODE -eq 0) { git -C $Source rev-parse origin/main }
        } `
        -Build { param($commit, $output) Invoke-Build -Source $Source -AppFolder $AppFolder -Commit $commit -Output $output } `
        -Register {
            param($exe)
            $action = New-ScheduledTaskAction -Execute $exe -Argument '--startup'
            $trigger = New-ScheduledTaskTrigger -AtLogOn -User "$env:USERDOMAIN\$env:USERNAME"
            $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
            Register-ScheduledTask -TaskName 'Claudio-O-Sinaleiro' -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null
        } `
        -Start { param($exe) Start-Process -FilePath $exe -ArgumentList '--startup' } `
        -Notify {
            $current = Read-Text (Join-Path $AppFolder 'current.txt')
            if ($current -and (Test-Path -LiteralPath $current)) { Start-Process -FilePath $current -ArgumentList '--notify', 'update-failed' }
        }
    Save-Check $AppFolder $result
    $result
}
finally {
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}
