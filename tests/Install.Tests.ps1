$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\update.ps1')

$script:failures = 0
function Assert-That([bool]$condition, [string]$what) {
    if ($condition) { Write-Host "ok     $what" } else { Write-Host "FAILED $what"; $script:failures++ }
}

function New-AppFolder {
    $folder = Join-Path ([IO.Path]::GetTempPath()) ("sinaleiro-install-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force $folder | Out-Null
    $folder
}

function Invoke-Stubbed([string]$folder, [string]$commit, [bool]$builds) {
    $script:calls = @{ Build = 0; Register = 0; Start = 0; Notify = 0 }
    Invoke-Update -AppFolder $folder -Latest { $commit } `
        -Build { param($name, $output) $script:calls.Build++; if ($builds) { New-Item -ItemType Directory -Force $output | Out-Null; Set-Content (Join-Path $output 'Sinaleiro.exe') 'exe' }; $builds } `
        -Register { param($exe) $script:calls.Register++ } `
        -Start { param($exe) $script:calls.Start++ } `
        -Notify { $script:calls.Notify++ }
}

$folder = New-AppFolder
$result = Invoke-Stubbed $folder 'aaa' $true
Assert-That ($result -eq 'installed') 'the first commit installs'
Assert-That ((Get-Content (Join-Path $folder 'current.txt') -Raw).Trim() -eq (Join-Path $folder 'versions\aaa\Sinaleiro.exe')) 'current.txt points to the new build'
Assert-That ($script:calls.Start -eq 1 -and $script:calls.Register -eq 1) 'the first install starts the program and registers the sign-in task'

$result = Invoke-Stubbed $folder 'aaa' $true
Assert-That ($result -eq 'unchanged' -and $script:calls.Build -eq 0) 'an installed commit does nothing'

$result = Invoke-Stubbed $folder $null $true
Assert-That ($result -eq 'unreachable' -and $script:calls.Build -eq 0) 'a fetch that fails says it could not reach the repository'
Save-Check $folder $result
Assert-That ((Get-Content (Join-Path $folder 'last-check.txt') -Raw) -match '^unreachable \d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d+Z$') 'each check leaves its result and its time'

$result = Invoke-Stubbed $folder 'bbb' $false
Assert-That ($result -eq 'failed') 'a failed build reports failure'
Assert-That ((Get-Content (Join-Path $folder 'current.txt') -Raw).Trim() -eq (Join-Path $folder 'versions\aaa\Sinaleiro.exe')) 'a failed build leaves current.txt alone'
Assert-That ($script:calls.Notify -eq 1) 'a failed build notifies once'
$result = Invoke-Stubbed $folder 'bbb' $false
Assert-That ($script:calls.Notify -eq 0) 'the same failed commit does not notify again'

$result = Invoke-Stubbed $folder 'ccc' $true
Assert-That ($result -eq 'installed' -and $script:calls.Start -eq 0) 'a later install does not start a second program'

$versions = Join-Path (New-AppFolder) 'versions'
$names = 'v1', 'v2', 'v3', 'v4'
for ($index = 0; $index -lt $names.Count; $index++) {
    $item = New-Item -ItemType Directory -Force (Join-Path $versions $names[$index])
    $item.LastWriteTime = (Get-Date).AddMinutes($index)
}
$obsolete = @(Select-Obsolete (Get-ChildItem $versions -Directory) @((Join-Path $versions 'v1')) | ForEach-Object { $_.Name })
Assert-That (($obsolete -join ',') -eq 'v2') 'pruning keeps the two newest and the one in use'

$source = New-AppFolder
git -C $source init -q 2>$null
Set-Content (Join-Path $source 'build.ps1') "Write-Error 'compile error'`nthrow 'build failed'"
Set-Content (Join-Path $source 'update.ps1') ''
git -C $source -c core.autocrlf=false add . 2>$null
git -C $source -c user.email=test@example.com -c user.name=test commit -q -m failing 2>$null
$commit = (git -C $source rev-parse HEAD).Trim()
$appFolder = New-AppFolder
$built = $null
try { $built = Invoke-Build -Source $source -AppFolder $appFolder -Commit $commit -Output (Join-Path $appFolder "versions\$commit") } catch { $built = "threw: $($_.Exception.GetType().Name)" }
Assert-That ($built -eq $false) "a failing build returns false instead of throwing (got $built)"
Assert-That (Test-Path (Join-Path $appFolder 'last-build.log')) 'a failing build leaves its log'

if ($script:failures -gt 0) { exit 1 }
