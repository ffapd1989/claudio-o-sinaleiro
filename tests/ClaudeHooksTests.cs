using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using File = System.IO.File;

static class ClaudeHooksTests
{
    const string Ours = "{\"type\":\"http\",\"url\":\"http://127.0.0.1:47822/notices\",\"timeout\":2,\"headers\":{\"X-Claude-Entrypoint\":\"$CLAUDE_CODE_ENTRYPOINT\"},\"allowedEnvVars\":[\"CLAUDE_CODE_ENTRYPOINT\"]}";
    const string Plugin = "{\"type\":\"http\",\"url\":\"http://127.0.0.1:47821/hook\"}";

    static IDictionary<string, object> Parsed(string json)
    {
        return (IDictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
    }

    static object[] GroupsOf(string json, string name)
    {
        return (object[])((IDictionary<string, object>)Parsed(json)["hooks"])[name];
    }

    static string AllInstalled()
    {
        var parts = new List<string>();
        foreach (var name in ClaudeHooks.Events)
        {
            var matcher = name == "PreToolUse" ? "\"matcher\":\"AskUserQuestion\"," : "";
            parts.Add("\"" + name + "\":[{" + matcher + "\"hooks\":[" + Plugin + "," + Ours + "]}]");
        }
        return "{\"model\":\"opus\",\"hooks\":{" + string.Join(",", parts) + "}}";
    }

    [Case("hooks: an empty or missing settings file has none, and installing writes all 12")]
    static void FromNothing()
    {
        Check.Equal(0, ClaudeHooks.Count(""));
        Check.Equal(0, ClaudeHooks.Count("{\"model\":\"opus\"}"));
        var installed = ClaudeHooks.Install("");
        Check.Equal(12, ClaudeHooks.Count(installed));
        Check.Equal("AskUserQuestion", ((IDictionary<string, object>)GroupsOf(installed, "PreToolUse")[0])["matcher"]);
        Check.True(!((IDictionary<string, object>)GroupsOf(installed, "Stop")[0]).ContainsKey("matcher"), "no matcher on Stop");
        Check.Null(ClaudeHooks.Install(installed));
    }

    [Case("hooks: entries already right, beside other hooks in the same group, count 12 and are left alone")]
    static void AlreadyRight()
    {
        var json = AllInstalled();
        Check.Equal(12, ClaudeHooks.Count(json));
        Check.Null(ClaudeHooks.Install(json));
    }

    [Case("hooks: installing keeps everything else and adds a group of its own beside other groups")]
    static void KeepsTheRest()
    {
        var json = "{\"model\":\"opus\",\"env\":{\"A\":\"ação > b & c\"},\"hooks\":{\"Stop\":[{\"hooks\":[" + Plugin + "]}],\"PreToolUse\":[{\"matcher\":\"Bash\",\"hooks\":[" + Plugin + "]}]}}";
        var installed = ClaudeHooks.Install(json);
        var root = Parsed(installed);
        Check.Equal("opus", root["model"]);
        Check.Equal("ação > b & c", ((IDictionary<string, object>)root["env"])["A"]);
        Check.True(installed.Contains("ação > b & c"), "text kept readable, not escaped");
        Check.Equal(2, GroupsOf(installed, "Stop").Length);
        Check.Equal(2, GroupsOf(installed, "PreToolUse").Length);
        Check.Equal("Bash", ((IDictionary<string, object>)GroupsOf(installed, "PreToolUse")[0])["matcher"]);
        Check.Equal(12, ClaudeHooks.Count(installed));
        Check.True(installed.EndsWith("}\n") && installed.Contains("\n  \"hooks\": {"), "indented with two spaces");
    }

    [Case("hooks: an entry of ours that is wrong is fixed in place, not duplicated")]
    static void FixesInPlace()
    {
        var broken = "{\"type\":\"http\",\"url\":\"http://127.0.0.1:47822/notices\"}";
        var json = AllInstalled().Replace("\"Stop\":[{\"hooks\":[" + Plugin + "," + Ours + "]}]", "\"Stop\":[{\"hooks\":[" + Plugin + "," + broken + "]}]");
        Check.Equal(11, ClaudeHooks.Count(json));
        var installed = ClaudeHooks.Install(json);
        Check.Equal(12, ClaudeHooks.Count(installed));
        var stop = GroupsOf(installed, "Stop");
        Check.Equal(1, stop.Length);
        Check.Equal(2, ((object[])((IDictionary<string, object>)stop[0])["hooks"]).Length);
    }

    [Case("hooks: an entry under a matcher that leaves tools out does not count, and a group of its own is added")]
    static void NarrowMatcher()
    {
        var json = AllInstalled().Replace("\"PostToolUse\":[{\"hooks\"", "\"PostToolUse\":[{\"matcher\":\"Write|Edit\",\"hooks\"");
        Check.Equal(11, ClaudeHooks.Count(json));
        var installed = ClaudeHooks.Install(json);
        Check.Equal(2, GroupsOf(installed, "PostToolUse").Length);
        Check.Equal(12, ClaudeHooks.Count(installed));
        Check.Equal(12, ClaudeHooks.Count(AllInstalled().Replace("\"matcher\":\"AskUserQuestion\"", "\"matcher\":\"Bash|AskUserQuestion\"")));
        Check.Equal(12, ClaudeHooks.Count(AllInstalled().Replace("\"matcher\":\"AskUserQuestion\"", "\"matcher\":\"*\"")));
    }

    [Case("hooks: a file that is not a settings object is never rewritten")]
    static void Unreadable()
    {
        foreach (var json in new[] { "{ not json", "[1,2]", "{\"hooks\":\"x\"}", "{\"hooks\":{\"Stop\":\"x\"}}" })
        {
            var threw = false;
            try
            {
                ClaudeHooks.Install(json);
            }
            catch (FormatException)
            {
                threw = true;
            }
            Check.True(threw, "refused: " + json);
        }
        var path = System.IO.Path.GetTempFileName();
        File.WriteAllText(path, "{ not json");
        Check.True(ClaudeHooks.Read(path).Unreadable, "status says unreadable");
    }

    [Case("hooks: removing takes out only the Sinaleiro's entries and the groups and events it leaves empty")]
    static void Removes()
    {
        var removed = ClaudeHooks.Remove(AllInstalled());
        Check.Equal(0, ClaudeHooks.Count(removed));
        Check.Equal("opus", Parsed(removed)["model"]);
        var stop = GroupsOf(removed, "Stop");
        Check.Equal(1, stop.Length);
        Check.Equal(1, ((object[])((IDictionary<string, object>)stop[0])["hooks"]).Length);
        var alone = ClaudeHooks.Remove(ClaudeHooks.Install("{\"model\":\"opus\"}"));
        Check.Equal(0, ((IDictionary<string, object>)Parsed(alone)["hooks"]).Count);
        Check.Null(ClaudeHooks.Remove("{\"hooks\":{\"Stop\":[{\"hooks\":[" + Plugin + "]}]}}"));
        Check.Null(ClaudeHooks.Remove("{\"model\":\"opus\"}"));
    }

    [Case("hooks: removing from the file keeps a backup, and a missing file is left missing")]
    static void RemovesFromTheFile()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-hooks-" + Guid.NewGuid().ToString("N"));
        var path = System.IO.Path.Combine(folder, "settings.json");
        Check.True(!ClaudeHooks.RemoveFile(path), "nothing to remove");
        Check.True(!File.Exists(path), "not created");
        ClaudeHooks.InstallFile(path);
        Check.True(ClaudeHooks.RemoveFile(path), "removed");
        Check.Equal(0, ClaudeHooks.Read(path).Installed);
        Check.Equal(12, ClaudeHooks.Count(File.ReadAllText(path + ".bak")));
    }

    [Case("hooks: the file is written with a backup, and a second install writes nothing")]
    static void WritesTheFile()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sinaleiro-hooks-" + Guid.NewGuid().ToString("N"));
        var path = System.IO.Path.Combine(folder, "settings.json");
        Check.Equal(0, ClaudeHooks.Read(path).Installed);
        Check.True(ClaudeHooks.InstallFile(path), "created");
        Check.Equal(12, ClaudeHooks.Read(path).Installed);
        File.WriteAllText(path, "{\"model\":\"opus\"}");
        Check.True(ClaudeHooks.InstallFile(path), "updated");
        Check.Equal("{\"model\":\"opus\"}", File.ReadAllText(path + ".bak"));
        Check.True(!File.Exists(path + ".sinaleiro.tmp"), "no temporary file left");
        var before = File.ReadAllText(path);
        Check.True(!ClaudeHooks.InstallFile(path), "nothing to write");
        Check.Equal(before, File.ReadAllText(path));
        Check.True(File.ReadAllBytes(path)[0] == (byte)'{', "no byte order mark");
    }
}
