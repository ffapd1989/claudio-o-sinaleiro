param([switch]$Clear, [int]$Pause = 2)
$ErrorActionPreference = 'Stop'

function Send-Event([hashtable]$fields) {
    $body = [Text.Encoding]::UTF8.GetBytes(($fields | ConvertTo-Json -Depth 8 -Compress))
    Invoke-WebRequest -UseBasicParsing -Method Post -Uri 'http://127.0.0.1:47822/notices' -ContentType 'application/json' `
        -Headers @{ 'X-Claude-Entrypoint' = 'claude-vscode' } -Body $body | Out-Null
}

function New-Event([string]$name, [string]$session, [string]$folder, [hashtable]$extra) {
    $fields = @{ hook_event_name = $name; session_id = "walkthrough-$session"; cwd = "C:\work\$folder" }
    if ($extra) { foreach ($key in $extra.Keys) { $fields[$key] = $extra[$key] } }
    $fields
}

$sessions = 'w1', 'w2', 'w3', 'w4', 'w5', 'w6', 'w7'
if ($Clear) {
    foreach ($session in $sessions) { Send-Event (New-Event 'SessionEnd' $session 'demo' $null) }
    return
}

$fetch = @{ url = 'https://example.com/docs' }
$steps = @(
    @('permission for Bash', (New-Event 'PermissionRequest' 'w1' 'demo' @{ tool_name = 'Bash'; tool_input = @{ command = 'npm test -- --watch=false'; description = 'Run the unit tests once' } })),
    @('question with two questions', (New-Event 'PreToolUse' 'w2' 'shop' @{ tool_name = 'AskUserQuestion'; tool_input = @{ questions = @(@{ question = 'Which database should the report read?'; options = @(@{ label = 'Production' }, @{ label = 'Replica' }) }, @{ question = 'Format?'; options = @(@{ label = 'PDF' }) }) } })),
    @('MCP server question', (New-Event 'Elicitation' 'w3' 'notes' @{ message = 'Paste the access token for the notes server' })),
    @('permission for Edit', (New-Event 'PermissionRequest' 'w4' 'site' @{ tool_name = 'Edit'; tool_input = @{ file_path = 'C:\work\site\src\pages\index.tsx' } })),
    @('done', (New-Event 'Stop' 'w5' 'api' @{ last_assistant_message = "## Done`n`nAdded **pagination** to ``/orders`` and updated [the docs](http://x)." })),
    @('permission for WebFetch: +2 above the stack', (New-Event 'PermissionRequest' 'w6' 'blog' @{ tool_name = 'WebFetch'; tool_input = $fetch })),
    @('w4 changes to a question in place', (New-Event 'PreToolUse' 'w4' 'site' @{ tool_name = 'AskUserQuestion'; tool_input = @{ questions = @(@{ question = 'Keep the old header?'; options = @(@{ label = 'Yes' }, @{ label = 'No' }) }) } })),
    @('WebFetch ran: its card leaves and w1 enters', (New-Event 'PostToolUse' 'w6' 'blog' @{ tool_name = 'WebFetch'; tool_input = $fetch })),
    @('w2 and w3 answered: the done card enters', $null),
    @('w5 starts a subagent: its row in the active sessions names it', (New-Event 'PostToolUse' 'w5' 'api' @{ tool_name = 'Agent'; tool_input = @{ description = 'Review the parser' }; tool_response = @{ status = 'async_launched'; agentId = 'walkthrough-agent'; description = 'Review the parser' } })),
    @('the subagent finishes: a card, if the settings show that kind', (New-Event 'SubagentStop' 'w5' 'api' @{ agent_id = 'walkthrough-agent'; agent_type = 'general-purpose'; last_assistant_message = 'The parser is fine.' })),
    @('permission for an MCP tool', (New-Event 'PermissionRequest' 'w7' 'tools' @{ tool_name = 'mcp__chrome-devtools__click'; tool_input = @{ uid = '1' } }))
)
foreach ($step in $steps) {
    Write-Host $step[0]
    if ($step[1]) { Send-Event $step[1] }
    else {
        Send-Event (New-Event 'UserPromptSubmit' 'w2' 'shop' $null)
        Send-Event (New-Event 'ElicitationResult' 'w3' 'notes' $null)
    }
    Start-Sleep -Seconds $Pause
}
