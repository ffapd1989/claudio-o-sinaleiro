param([string]$Version)

function Get-ReleaseNotes([string]$Changelog, [string]$Version) {
    $heading = '^## \[' + [regex]::Escape($Version.TrimStart('v')) + '\]'
    $notes = $null
    foreach ($line in ($Changelog -split "`r?`n")) {
        if ($null -eq $notes) {
            if ($line -match $heading) { $notes = @() }
            continue
        }
        if ($line -match '^## \[' -or $line -match '^\[[^\]]+\]: ') { break }
        $notes += $line
    }
    $text = ($notes -join "`n").Trim()
    if ($text) { $text } else { $null }
}

if ($MyInvocation.InvocationName -eq '.') { return }
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^v\d+\.\d+\.\d+$') { throw 'Give the version as vX.Y.Z.' }
Set-Location $PSScriptRoot
if (git status --porcelain) { throw 'Commit or discard the local changes first.' }
git fetch -q origin main
$head = (git rev-parse HEAD).Trim()
if ($head -ne (git rev-parse origin/main).Trim()) { throw 'HEAD must be origin/main: push or pull first.' }
$notes = Get-ReleaseNotes ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'CHANGELOG.md'))) $Version
if (-not $notes) { throw "CHANGELOG.md has no entry for $Version; nothing was released." }
$output = Join-Path $PSScriptRoot 'out\release'
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'build.ps1') -Output $output -Version $Version -Test
if ($LASTEXITCODE -ne 0) { throw 'The build or its tests failed; nothing was released.' }
$notesFile = Join-Path $output 'notes.md'
[IO.File]::WriteAllText($notesFile, $notes, (New-Object Text.UTF8Encoding($false)))
gh release create $Version (Join-Path $output 'Sinaleiro.exe') --target $head --title $Version --notes-file $notesFile --generate-notes
if ($LASTEXITCODE -ne 0) { throw 'gh release create failed.' }
