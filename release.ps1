param([Parameter(Mandatory = $true)][ValidatePattern('^v\d+\.\d+\.\d+$')][string]$Version)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (git status --porcelain) { throw 'Commit or discard the local changes first.' }
git fetch -q origin main
$head = (git rev-parse HEAD).Trim()
if ($head -ne (git rev-parse origin/main).Trim()) { throw 'HEAD must be origin/main: push or pull first.' }
$output = Join-Path $PSScriptRoot 'out\release'
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'build.ps1') -Output $output -Version $Version -Test
if ($LASTEXITCODE -ne 0) { throw 'The build or its tests failed; nothing was released.' }
gh release create $Version (Join-Path $output 'Sinaleiro.exe') --target $head --title $Version --generate-notes
if ($LASTEXITCODE -ne 0) { throw 'gh release create failed.' }
