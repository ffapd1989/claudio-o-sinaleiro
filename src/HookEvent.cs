using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public sealed class HookEvent
{
    public string Name;
    public string Session;
    public string Agent;
    public string Cwd;
    public string Transcript;
    public string Tool;
    public string LastMessage;
    public string Message;
    public string Entrypoint;
    public object Input;
    public bool BackgroundRunning;

    public bool FromVsCode { get { return Entrypoint == "claude-vscode"; } }

    public bool Headless { get { return Entrypoint != null && Entrypoint.StartsWith("sdk-", StringComparison.Ordinal); } }

    public static HookEvent Parse(string json, string entrypoint)
    {
        IDictionary<string, object> fields;
        try
        {
            fields = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json) as IDictionary<string, object>;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        if (fields == null) return null;
        var session = Text(fields, "session_id");
        if (string.IsNullOrEmpty(session)) return null;
        object input;
        fields.TryGetValue("tool_input", out input);
        return new HookEvent
        {
            Name = Text(fields, "hook_event_name"),
            Session = session,
            Agent = EmptyAsNull(Text(fields, "agent_id")),
            Cwd = Text(fields, "cwd"),
            Transcript = Text(fields, "transcript_path"),
            Tool = Text(fields, "tool_name"),
            LastMessage = Text(fields, "last_assistant_message"),
            Message = Text(fields, "message"),
            Entrypoint = EmptyAsNull(entrypoint),
            Input = input,
            BackgroundRunning = Running(fields),
        };
    }

    static bool Running(IDictionary<string, object> fields)
    {
        object tasks;
        if (!fields.TryGetValue("background_tasks", out tasks) || !(tasks is object[])) return false;
        foreach (var task in (object[])tasks)
        {
            var taskFields = task as IDictionary<string, object>;
            if (taskFields != null && Text(taskFields, "status") == "running") return true;
        }
        return false;
    }

    static string Text(IDictionary<string, object> fields, string key)
    {
        object value;
        return fields.TryGetValue(key, out value) ? value as string : null;
    }

    static string EmptyAsNull(string value)
    {
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
