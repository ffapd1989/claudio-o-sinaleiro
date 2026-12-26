using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using Directory = System.IO.Directory;
using File = System.IO.File;

public sealed class HooksStatus
{
    public int Installed;
    public bool Present;
    public bool Off;
    public bool Unreadable;
    public string[] AllowedUrls;
}

public static class ClaudeHooks
{
    public const string Url = "http://127.0.0.1:47822/notices";
    const string EntrypointHeader = "X-Claude-Entrypoint";
    const string EntrypointVariable = "CLAUDE_CODE_ENTRYPOINT";
    const string AskTool = "AskUserQuestion";
    const string ToolEvent = "PreToolUse";

    public static readonly string[] Events =
    {
        "PermissionRequest", "PreToolUse", "Elicitation", "PostToolUse", "PostToolUseFailure", "ElicitationResult",
        "UserPromptSubmit", "Stop", "SubagentStop", "Interrupt", "StopFailure", "SessionEnd",
    };

    public static string SettingsPath()
    {
        var folder = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        if (string.IsNullOrEmpty(folder)) folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
        return System.IO.Path.Combine(folder, "settings.json");
    }

    public static HooksStatus Read(string path)
    {
        try
        {
            return Inspect(File.Exists(path) ? File.ReadAllText(path) : "");
        }
        catch (FormatException)
        {
            return new HooksStatus { Unreadable = true };
        }
        catch (System.IO.IOException)
        {
            return new HooksStatus { Unreadable = true };
        }
        catch (UnauthorizedAccessException)
        {
            return new HooksStatus { Unreadable = true };
        }
    }

    public static int Count(string json)
    {
        return Inspect(json).Installed;
    }

    public static HooksStatus Inspect(string json)
    {
        var root = Parse(json);
        var hooks = HooksOf(root, false) ?? new Dictionary<string, object>();
        var allowed = Field(root, "allowedHttpHookUrls") as object[];
        return new HooksStatus
        {
            Installed = Events.Count(name => Groups(hooks, name).Where(group => Fits(name, Field(group, "matcher"))).SelectMany(Entries).Any(Correct)),
            Present = hooks.Keys.SelectMany(name => Groups(hooks, name)).SelectMany(Entries).Any(Ours),
            Off = true.Equals(Field(root, "disableAllHooks")),
            AllowedUrls = allowed == null ? null : allowed.OfType<string>().ToArray(),
        };
    }

    public static string EntriesText()
    {
        return Install("").TrimEnd();
    }

    public static string Install(string json)
    {
        var root = Parse(json);
        var hooks = HooksOf(root, true);
        var changed = false;
        foreach (var name in Events)
        {
            var existing = Field(hooks, name);
            if (existing != null && !(existing is object[])) throw new FormatException(name + " is not a list");
            var groups = Groups(hooks, name);
            var present = false;
            foreach (var group in groups.Where(group => Fits(name, Field(group, "matcher"))))
            {
                var entries = Field(group, "hooks") as object[];
                if (entries == null) continue;
                for (var index = 0; index < entries.Length; index++)
                {
                    if (!Ours(entries[index])) continue;
                    present = true;
                    if (Correct(entries[index])) continue;
                    entries[index] = Entry();
                    changed = true;
                }
            }
            if (present) continue;
            var added = new Dictionary<string, object>();
            if (name == ToolEvent) added["matcher"] = AskTool;
            added["hooks"] = new object[] { Entry() };
            hooks[name] = ((existing as object[]) ?? new object[0]).Concat(new object[] { added }).ToArray();
            changed = true;
        }
        return changed ? Format(root) : null;
    }

    public static string Remove(string json)
    {
        var root = Parse(json);
        var hooks = HooksOf(root, false);
        if (hooks == null) return null;
        var changed = false;
        foreach (var name in hooks.Keys.ToList())
        {
            var groups = hooks[name] as object[];
            if (groups == null || groups.Length == 0) continue;
            var kept = new List<object>();
            foreach (var group in groups)
            {
                var map = group as IDictionary<string, object>;
                var entries = map == null ? null : Field(map, "hooks") as object[];
                if (entries == null || !entries.Any(Ours))
                {
                    kept.Add(group);
                    continue;
                }
                changed = true;
                var rest = entries.Where(entry => !Ours(entry)).ToArray();
                if (rest.Length == 0) continue;
                map["hooks"] = rest;
                kept.Add(group);
            }
            if (kept.Count == 0) hooks.Remove(name);
            else hooks[name] = kept.ToArray();
        }
        return changed ? Format(root) : null;
    }

    public static bool InstallFile(string path)
    {
        return Rewrite(path, Install);
    }

    public static bool RemoveFile(string path)
    {
        return File.Exists(path) && Rewrite(path, Remove);
    }

    static bool Rewrite(string path, Func<string, string> change)
    {
        var updated = change(File.Exists(path) ? File.ReadAllText(path) : "");
        if (updated == null) return false;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        var temporary = path + ".sinaleiro.tmp";
        File.WriteAllText(temporary, updated, new UTF8Encoding(false));
        if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
        else File.Move(temporary, path);
        return true;
    }

    static Dictionary<string, object> Entry()
    {
        return new Dictionary<string, object>
        {
            { "type", "http" },
            { "url", Url },
            { "timeout", 2 },
            { "headers", new Dictionary<string, object> { { EntrypointHeader, "$" + EntrypointVariable } } },
            { "allowedEnvVars", new object[] { EntrypointVariable } },
        };
    }

    static bool Ours(object entry)
    {
        var hook = entry as IDictionary<string, object>;
        return hook != null && Url.Equals(Field(hook, "url"));
    }

    static bool Correct(object entry)
    {
        if (!Ours(entry)) return false;
        var hook = (IDictionary<string, object>)entry;
        var headers = Field(hook, "headers") as IDictionary<string, object>;
        var allowed = Field(hook, "allowedEnvVars") as object[];
        return "http".Equals(Field(hook, "type"))
            && headers != null && ("$" + EntrypointVariable).Equals(Field(headers, EntrypointHeader))
            && allowed != null && allowed.Contains(EntrypointVariable);
    }

    static bool Fits(string name, object matcher)
    {
        var text = matcher as string;
        if (string.IsNullOrEmpty(text) || text == "*") return true;
        return name == ToolEvent && text.Split('|').Any(part => part.Trim() == AskTool);
    }

    static object[] Entries(IDictionary<string, object> group)
    {
        return Field(group, "hooks") as object[] ?? new object[0];
    }

    static IEnumerable<IDictionary<string, object>> Groups(IDictionary<string, object> hooks, string name)
    {
        return (Field(hooks, name) as object[] ?? new object[0]).OfType<IDictionary<string, object>>();
    }

    static object Field(IDictionary<string, object> map, string name)
    {
        object value;
        return map.TryGetValue(name, out value) ? value : null;
    }

    static IDictionary<string, object> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, object>();
        object parsed;
        try
        {
            parsed = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json);
        }
        catch (ArgumentException error)
        {
            throw new FormatException(error.Message);
        }
        catch (InvalidOperationException error)
        {
            throw new FormatException(error.Message);
        }
        var root = parsed as IDictionary<string, object>;
        if (root == null) throw new FormatException("settings.json is not an object");
        return root;
    }

    static IDictionary<string, object> HooksOf(IDictionary<string, object> root, bool create)
    {
        var value = Field(root, "hooks");
        if (value == null)
        {
            if (!create) return null;
            var made = new Dictionary<string, object>();
            root["hooks"] = made;
            return made;
        }
        var hooks = value as IDictionary<string, object>;
        if (hooks == null) throw new FormatException("hooks is not an object");
        return hooks;
    }

    static string Format(object value)
    {
        var text = new StringBuilder();
        Write(text, value, "");
        return text.Append('\n').ToString();
    }

    static void Write(StringBuilder text, object value, string indent)
    {
        var inner = indent + "  ";
        var map = value as IDictionary<string, object>;
        var list = value as object[];
        if (map != null)
        {
            if (map.Count == 0)
            {
                text.Append("{}");
                return;
            }
            text.Append("{\n");
            var first = true;
            foreach (var pair in map)
            {
                if (!first) text.Append(",\n");
                first = false;
                text.Append(inner);
                Quote(text, pair.Key);
                text.Append(": ");
                Write(text, pair.Value, inner);
            }
            text.Append('\n').Append(indent).Append('}');
        }
        else if (list != null)
        {
            if (list.Length == 0)
            {
                text.Append("[]");
                return;
            }
            text.Append("[\n");
            for (var index = 0; index < list.Length; index++)
            {
                if (index > 0) text.Append(",\n");
                text.Append(inner);
                Write(text, list[index], inner);
            }
            text.Append('\n').Append(indent).Append(']');
        }
        else if (value == null) text.Append("null");
        else if (value is string) Quote(text, (string)value);
        else if (value is bool) text.Append((bool)value ? "true" : "false");
        else text.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
    }

    static void Quote(StringBuilder text, string value)
    {
        text.Append('"');
        foreach (var character in value)
        {
            switch (character)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default:
                    if (character < ' ') text.Append("\\u").Append(((int)character).ToString("x4"));
                    else text.Append(character);
                    break;
            }
        }
        text.Append('"');
    }
}
