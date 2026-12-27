param([string]$Output = 'out', [switch]$Test, [switch]$Pictures, [string]$Version)
$ErrorActionPreference = 'Stop'

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found in $framework" }
$references = @('System.dll', 'System.Core.dll', 'System.Xaml.dll', 'System.Web.Extensions.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll') |
    ForEach-Object { '/r:' + (Join-Path $framework $_) }
$references += @('PresentationFramework.dll', 'PresentationCore.dll', 'WindowsBase.dll') |
    ForEach-Object { '/r:' + (Join-Path (Join-Path $framework 'WPF') $_) }
$common = @('/nologo', '/codepage:65001', '/utf8output', '/optimize+') + $references

$outputFolder = if ([IO.Path]::IsPathRooted($Output)) { $Output } else { Join-Path $PSScriptRoot $Output }
New-Item -ItemType Directory -Force $outputFolder | Out-Null
$sources = @(Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter *.cs | ForEach-Object { $_.FullName })
$testSources = @($sources | Where-Object { (Split-Path $_ -Leaf) -ne 'Program.cs' }) +
    @(Get-ChildItem (Join-Path $PSScriptRoot 'tests') -Filter *.cs | ForEach-Object { $_.FullName })

function Invoke-Csc([string[]]$arguments) {
    $result = & $csc @arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "csc failed:`n$($result -join "`n")" }
}

if (-not $Version) {
    try { $Version = git -C $PSScriptRoot describe --tags --always --dirty 2>$null } catch { }
    if (-not $Version) { $Version = 'dev' }
}
$versionSource = Join-Path $outputFolder 'Version.g.cs'
$versionText = "$Version ($(Get-Date -Format 'yyyy-MM-dd'))".Replace('\', '\\').Replace('"', '\"')
[IO.File]::WriteAllText($versionSource, "[assembly: System.Reflection.AssemblyInformationalVersion(`"$versionText`")][assembly: System.Reflection.AssemblyTitle(`"Sinaleiro`")][assembly: System.Reflection.AssemblyProduct(`"Sinaleiro`")]")
$icon = Join-Path $PSScriptRoot 'src\Sinaleiro.ico'
$program = @('/target:winexe', "/out:$(Join-Path $outputFolder 'Sinaleiro.exe')", "/win32manifest:$(Join-Path $PSScriptRoot 'src\app.manifest')", "/win32icon:$icon", "/resource:$icon,Sinaleiro.ico")
try { Invoke-Csc ($common + $program + $sources + $versionSource) } finally { Remove-Item $versionSource }
$testsExe = Join-Path $outputFolder 'Tests.exe'
Invoke-Csc ($common + @('/target:exe', "/out:$testsExe") + $testSources)

if ($Test) {
    Push-Location $PSScriptRoot
    try { & $testsExe; $failures = $LASTEXITCODE } finally { Pop-Location }
    if ($failures -ne 0) { throw "$failures test(s) failed" }
    $program = Join-Path $outputFolder 'Sinaleiro.exe'
    if (Test-Path $program) {
        $smoke = Join-Path $outputFolder 'smoke.txt'
        Remove-Item $smoke -ErrorAction SilentlyContinue
        Start-Process -FilePath $program -ArgumentList '--smoke', "`"$smoke`"" -Wait
        if (-not (Test-Path $smoke) -or (Get-Content $smoke -Raw).Trim() -ne 'ok') { throw "Sinaleiro.exe --smoke failed: the windows could not be built" }
        Write-Host 'ok     the program builds its windows (smoke start)'
        $drawn = Join-Path $outputFolder 'pictures-test'
        Remove-Item $drawn -Recurse -ErrorAction SilentlyContinue
        Start-Process -FilePath $program -ArgumentList '--screenshot', "`"$drawn`"" -Wait
        $missing = @('cards.png', 'cards-subagent.png', 'history.png', 'history-filtered.png', 'sessions-byproject.png', 'sessions-bystate.png', 'sessions-list.png', 'sessions-together.png', 'sessions-empty.png', 'sessions-large.png', 'pinned-sessions.png', 'pinned-history.png', 'pinned-large.png', 'appearance-pinned.png', 'icon-waiting.png', 'menu.png', 'notices.png', 'appearance.png', 'connection.png', 'general.png', 'about.png', 'connection-notconnected.png', 'connection-porttaken.png', 'connection-entries.png', 'about-check-failed.png', 'about-update.png', 'about-installed.png', 'welcome-window.png') | Where-Object { -not (Test-Path (Join-Path $drawn $_)) -or (Get-Item (Join-Path $drawn $_)).Length -eq 0 }
        if ($missing) { throw "Sinaleiro.exe --screenshot did not draw: $($missing -join ', ')" }
        Write-Host 'ok     the program draws its pictures (screenshot start)'
    }
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'tests\Install.Tests.ps1')
    if ($LASTEXITCODE -ne 0) { throw "installer tests failed" }
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'tests\Release.Tests.ps1')
    if ($LASTEXITCODE -ne 0) { throw "release tests failed" }
}

if ($Pictures) {
    $drawn = Join-Path $outputFolder 'pictures'
    Start-Process -FilePath (Join-Path $outputFolder 'Sinaleiro.exe') -ArgumentList '--screenshot', "`"$drawn`"", '--language', 'en', '--theme', 'dark' -Wait
    Copy-Item (Join-Path $drawn 'cards.png') (Join-Path $PSScriptRoot 'docs\screenshot.png') -Force
    Write-Host "Pictures drawn in $drawn; docs\screenshot.png replaced."
}
