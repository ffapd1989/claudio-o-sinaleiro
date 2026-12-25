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
git fetch -q origin main --tags
$head = (git rev-parse HEAD).Trim()
if ($head -ne (git rev-parse origin/main).Trim()) { throw 'HEAD must be origin/main: push or pull first.' }
if (-not (Get-ReleaseNotes ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'CHANGELOG.md'))) $Version)) { throw "CHANGELOG.md has no entry for $Version; nothing was released." }
if (git tag --list $Version) { throw "The tag $Version already exists." }
$tested = gh run list --workflow test.yml --commit $head --json conclusion --jq '.[0].conclusion'
if ($tested -ne 'success') { throw "The tests of $head have not passed on GitHub (they say: $tested). Wait for them or fix them first." }
git tag $Version $head
git push -q origin $Version
if ($LASTEXITCODE -ne 0) { throw 'Pushing the tag failed; nothing was released.' }
Write-Host "Tag $Version pushed. GitHub builds, tests and publishes the release:"
Write-Host 'https://github.com/ffapd1989/claudio-o-sinaleiro/actions/workflows/release.yml'
