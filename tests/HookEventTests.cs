using System.Collections.Generic;
using File = System.IO.File;

static class HookEventTests
{
    [Case("parses the captured PermissionRequest")]
    static void ParsesPermission()
    {
        var hookEvent = HookEvent.Parse(File.ReadAllText(@"tests\events\PermissionRequest-Bash.json"), "claude-vscode");
        Check.Equal("PermissionRequest", hookEvent.Name);
        Check.True(hookEvent.Session.Length > 0, "session");
        Check.True(hookEvent.FromVsCode, "from VS Code");
        Check.True(hookEvent.Input is IDictionary<string, object>, "input as a dictionary");
    }

    [Case("parses the captured Stop with its last message")]
    static void ParsesStop()
    {
        var hookEvent = HookEvent.Parse(File.ReadAllText(@"tests\events\Stop.json"), null);
        Check.Equal("Stop", hookEvent.Name);
        Check.Equal("ok", hookEvent.LastMessage);
        Check.Equal(@"C:\work\demo", hookEvent.Cwd);
        Check.Null(hookEvent.Agent);
    }

    [Case("a session_id that is not text drops the event")]
    static void SessionOfWrongType()
    {
        Check.Null(HookEvent.Parse("{\"hook_event_name\":\"Stop\",\"session_id\":42}", null));
    }

    [Case("JSON that is not an object drops the event")]
    static void NotAnObject()
    {
        Check.Null(HookEvent.Parse("[1,2]", null));
        Check.Null(HookEvent.Parse("junk", null));
    }

    [Case("an sdk- entrypoint is headless; a missing or empty one is a watched session")]
    static void Entrypoint()
    {
        var json = "{\"hook_event_name\":\"Stop\",\"session_id\":\"a\"}";
        Check.True(HookEvent.Parse(json, "sdk-cli").Headless, "sdk-cli");
        Check.True(!HookEvent.Parse(json, null).Headless, "missing");
        Check.Null(HookEvent.Parse(json, "").Entrypoint);
    }

    [Case("a text field of the wrong type becomes null")]
    static void WrongField()
    {
        Check.Null(HookEvent.Parse("{\"session_id\":\"a\",\"tool_name\":7}", null).Tool);
    }
}
