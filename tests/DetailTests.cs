using System.Collections.Generic;

static class DetailTests
{
    static readonly Texts English = Texts.For(Locale.En);

    static Detail Of(string eventName, string tool, string inputJson)
    {
        var json = "{\"hook_event_name\":\"" + eventName + "\",\"session_id\":\"a\"" + (tool == null ? "" : ",\"tool_name\":\"" + tool + "\"") + (inputJson == null ? "" : ",\"tool_input\":" + inputJson) + "}";
        return Detail.From(HookEvent.Parse(json, null), English);
    }

    static Detail OfEvent(string json)
    {
        return Detail.From(HookEvent.Parse(json, null), English);
    }

    [Case("Bash shows the description and the command")]
    static void Bash()
    {
        var detail = Of("PermissionRequest", "Bash", "{\"command\":\"npm test\",\"description\":\"Runs the tests\"}");
        Check.Equal("Runs the tests", detail.Text);
        Check.Equal("npm test", detail.Code);
    }

    [Case("PowerShell without a description shows only the command")]
    static void PowerShell()
    {
        var detail = Of("PermissionRequest", "PowerShell", "{\"command\":\"Get-Date\"}");
        Check.Null(detail.Text);
        Check.Equal("Get-Date", detail.Code);
    }

    [Case("Edit, Write and NotebookEdit show the file name with the folder in gray")]
    static void FileEdit()
    {
        foreach (var tool in new[] { "Edit", "Write" })
        {
            var detail = Of("PermissionRequest", tool, "{\"file_path\":\"C:\\\\work\\\\demo\\\\src\\\\a.cs\"}");
            Check.Equal("Edit a.cs", detail.Text);
            Check.Equal(@"C:\work\demo\src", detail.Gray);
        }
        var notebook = Of("PermissionRequest", "NotebookEdit", "{\"notebook_path\":\"C:\\\\work\\\\demo\\\\n.ipynb\"}");
        Check.Equal("Edit n.ipynb", notebook.Text);
        Check.Equal(@"C:\work\demo", notebook.Gray);
    }

    [Case("WebFetch shows the address and WebSearch what it searches")]
    static void Web()
    {
        Check.Equal("https://example.com", Of("PermissionRequest", "WebFetch", "{\"url\":\"https://example.com\"}").Text);
        Check.Equal("csharp 5 features", Of("PermissionRequest", "WebSearch", "{\"query\":\"csharp 5 features\"}").Text);
    }

    [Case("an MCP tool shows server and tool")]
    static void Mcp()
    {
        Check.Equal("chrome-devtools · click", Of("PermissionRequest", "mcp__chrome-devtools__click", "{}").Text);
    }

    [Case("another tool shows its name")]
    static void OtherTool()
    {
        Check.Equal("Task", Of("PermissionRequest", "Task", "{}").Text);
    }

    [Case("a question shows the first question and its options")]
    static void Question()
    {
        var one = "{\"question\":\"Which database?\",\"options\":[{\"label\":\"A\"},{\"label\":\"B\"}]}";
        var other = "{\"question\":\"Other?\",\"options\":[{\"label\":\"C\"}]}";
        var single = Of("PreToolUse", "AskUserQuestion", "{\"questions\":[" + one + "]}");
        Check.Equal("Which database?", single.Text);
        Check.Equal("A · B", single.Gray);
        Check.Equal("A · B · +2 questions", Of("PreToolUse", "AskUserQuestion", "{\"questions\":[" + one + "," + other + "," + other + "]}").Gray);
        Check.Equal("A · B · +1 question", Of("PreToolUse", "AskUserQuestion", "{\"questions\":[" + one + "," + other + "]}").Gray);
    }

    [Case("an AskUserQuestion permission request shows the question, not the tool name")]
    static void AskPermission()
    {
        var detail = Of("PermissionRequest", "AskUserQuestion", "{\"questions\":[{\"question\":\"Which?\",\"options\":[{\"label\":\"A\"}]}]}");
        Check.Equal("Which?", detail.Text);
        Check.Equal("A", detail.Gray);
    }

    [Case("an MCP server question shows the server's message")]
    static void Elicitation()
    {
        Check.Equal("Enter the token", OfEvent("{\"hook_event_name\":\"Elicitation\",\"session_id\":\"a\",\"message\":\"Enter the token\"}").Text);
    }

    [Case("done shows the start of the last answer without formatting")]
    static void Done()
    {
        var detail = OfEvent("{\"hook_event_name\":\"Stop\",\"session_id\":\"a\",\"last_assistant_message\":\"## Done\\n\\nChanged **three** files in `src/`, see [the log](http://x).\"}");
        Check.Equal("Done Changed three files in src/, see the log.", detail.Text);
    }

    [Case("plain text keeps underscores inside words and drops list and quote markers")]
    static void Plain()
    {
        Check.Equal("keep snake_case and drop emphasis", Detail.Plain("keep snake_case and _drop_ __emphasis__"));
        Check.Equal("one two quoted", Detail.Plain("- one\n1. two\n> quoted"));
    }

    [Case("a last answer of 20,000 open brackets is cleaned in well under a second")]
    static void BracketFlood()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var detail = OfEvent("{\"hook_event_name\":\"Stop\",\"session_id\":\"a\",\"last_assistant_message\":\"" + new string('[', 20000) + "\"}");
        Check.True(clock.ElapsedMilliseconds < 500, clock.ElapsedMilliseconds + " ms");
        Check.True(detail.Text.Length <= 500, "cut");
    }

    [Case("a 100,000-character command is cut at 500 characters")]
    static void LongCommand()
    {
        var detail = Of("PermissionRequest", "Bash", "{\"command\":\"" + new string('x', 100000) + "\"}");
        Check.True(detail.Code.Length <= 500, "length " + detail.Code.Length);
    }
}
