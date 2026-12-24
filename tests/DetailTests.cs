using System.Collections.Generic;
using System.Linq;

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

    [Case("a last answer flooded with brackets, unfinished links or underscores is cleaned at once")]
    static void SymbolFlood()
    {
        Detail.Plain("[warm](up) _regex_");
        foreach (var flood in new[] { new string('[', 20000), string.Concat(Enumerable.Repeat("[a](", 5000)), "a" + new string('_', 5990) + "b" })
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var detail = OfEvent("{\"hook_event_name\":\"Stop\",\"session_id\":\"a\",\"last_assistant_message\":\"" + flood + "\"}");
            Check.True(clock.ElapsedMilliseconds < 250, flood.Substring(0, 4) + ": " + clock.ElapsedMilliseconds + " ms");
            Check.True(detail.Text.Length <= 1500, "cut");
        }
    }

    [Case("a link inside brackets keeps its text")]
    static void LinkInsideBrackets()
    {
        Check.Equal("[see the docs]", Detail.Plain("[see [the docs](http://x)]"));
    }

    [Case("a 100,000-character command is cut at 1,500 characters")]
    static void LongCommand()
    {
        var detail = Of("PermissionRequest", "Bash", "{\"command\":\"" + new string('x', 100000) + "\"}");
        Check.True(detail.Code.Length <= 1500, "length " + detail.Code.Length);
    }

    static string Share(int lines, string text, string code, string gray)
    {
        var share = DetailLines.Share(lines, new Detail { Text = text, Code = code, Gray = gray });
        return share.Text + "," + share.Code + "," + share.Gray;
    }

    [Case("three lines are shared as always: one explanation and two of command, or two of text and one gray")]
    static void ThreeLines()
    {
        Check.Equal("1,2,0", Share(3, "why", "npm test", null));
        Check.Equal("0,3,0", Share(3, null, "npm test", null));
        Check.Equal("2,0,1", Share(3, "Edit a.txt", null, "C:/work"));
        Check.Equal("3,0,0", Share(3, "answer", null, null));
        Check.Equal("0,0,3", Share(3, null, null, "A · B"));
    }

    [Case("with one line, the command or the text stays, never the gray")]
    static void OneLine()
    {
        Check.Equal("0,1,0", Share(1, "why", "npm test", null));
        Check.Equal("1,0,0", Share(1, "Which one?", null, "A · B"));
    }

    [Case("more lines go to the command or the text, and the gray gets a second one")]
    static void ManyLines()
    {
        Check.Equal("1,7,0", Share(8, "why", "npm test", null));
        Check.Equal("6,0,2", Share(8, "Which one?", null, "A · B"));
    }
}
