param([string]$Folder = (Join-Path ([IO.Path]::GetTempPath()) 'sinaleiro-capture'), [int]$Port = 47822, [int]$Seconds = 0)
$ErrorActionPreference = 'Stop'

New-Item -ItemType Directory -Force $Folder | Out-Null
$Folder = (Resolve-Path -LiteralPath $Folder).Path
if (($Folder + '\').StartsWith($PSScriptRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Events carry real commands, paths and answers: choose a folder outside the repository.'
}

$listener = New-Object Net.HttpListener
$listener.Prefixes.Add("http://127.0.0.1:$Port/")
try { $listener.Start() } catch { throw "Port $Port is taken. Quit the Sinaleiro from its tray icon first." }
Write-Host "Saving events from port $Port to $Folder. Ctrl+C stops."

$until = if ($Seconds -gt 0) { (Get-Date).AddSeconds($Seconds) } else { [DateTime]::MaxValue }
$emptyAnswer = [Text.Encoding]::UTF8.GetBytes('{}')
$saved = 0
try {
    while ((Get-Date) -lt $until) {
        $pending = $listener.GetContextAsync()
        while (-not $pending.Wait(200)) { if ((Get-Date) -ge $until) { break } }
        if (-not $pending.IsCompleted) { break }
        $context = $pending.Result
        $body = (New-Object IO.StreamReader($context.Request.InputStream, [Text.Encoding]::UTF8)).ReadToEnd()
        $entrypoint = $context.Request.Headers['X-Claude-Entrypoint']
        $context.Response.ContentType = 'application/json'
        $context.Response.OutputStream.Write($emptyAnswer, 0, $emptyAnswer.Length)
        $context.Response.Close()
        $name = 'unreadable'
        try { $name = [string]($body | ConvertFrom-Json).hook_event_name } catch { }
        $saved++
        $file = '{0:d4}-{1}.json' -f $saved, ($name -replace '[^A-Za-z0-9]', '')
        [IO.File]::WriteAllText((Join-Path $Folder $file), $body, (New-Object Text.UTF8Encoding($false)))
        Write-Host ('{0,-22} {1,-16} {2}' -f $name, $entrypoint, $file)
    }
}
finally {
    $listener.Stop()
    Write-Host "$saved event(s) saved."
}
