$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\release.ps1')

$script:failures = 0
function Assert-That([bool]$condition, [string]$what) {
    if ($condition) { Write-Host "ok     $what" } else { Write-Host "FAILED $what"; $script:failures++ }
}

$changelog = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Release.Changelog.md'))

$notes = Get-ReleaseNotes $changelog 'v1.1.0'
Assert-That ($notes -eq "### Added`n`n- A second thing.`n`n### Fixed`n`n- A first thing.") 'the notes of a version are its section of the changelog'
Assert-That ((Get-ReleaseNotes $changelog 'v1.0.0') -eq "### Added`n`n- The first release.") 'the last section stops before the links'
Assert-That ($null -eq (Get-ReleaseNotes $changelog 'v1.0.1')) 'an empty section counts as no entry'
Assert-That ($null -eq (Get-ReleaseNotes $changelog 'v2.0.0')) 'a version the changelog does not have has no notes'
Assert-That ($null -eq (Get-ReleaseNotes $changelog 'v1.1')) 'a version is matched whole, not by its start'
Assert-That ((Get-ReleaseNotes ($changelog -replace "`n", "`r`n") 'v1.1.0') -eq $notes) 'a changelog with Windows line endings gives the same notes'

if ($script:failures -gt 0) { exit 1 }
