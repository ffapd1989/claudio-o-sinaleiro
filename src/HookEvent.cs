using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

public sealed class Subagent
{
    public string Id;
    public string Name;
    public DateTime LastEvent;
}

public sealed class HookEvent
{
    public string Name;
    public string Session;
    public string Agent;
    public string AgentType;
    public string Cwd;
    public string Transcript;
    public string Tool;
    public string LastMessage;
    public string Message;
    public string Entrypoint;
    public object Input;
    public bool BackgroundRunning;
    public Subagent Launched;
    public IList<Subagent> Listed = new Subagent[0];

    public bool FromVsCode { get { return Entrypoint == "claude-vscode"; } }

    public bool Headless { get { return Entrypoint != null && Entrypoint.StartsWith("sdk-", StringComparison.Ordinal); } }

    public string AgentName
    {
        get
        {
            var listed = Listed.FirstOrDefault(subagent => subagent.Id == Agent);
            return listed == null ? AgentType : listed.Name;
        }
    }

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
        var running = RunningTasks(fields).ToList();
        return new HookEvent
        {
            Name = Text(fields, "hook_event_name"),
            Session = session,
            Agent = EmptyAsNull(Text(fields, "agent_id")),
            AgentType = EmptyAsNull(Text(fields, "agent_type")),
            Cwd = Text(fields, "cwd"),
            Transcript = Text(fields, "transcript_path"),
            Tool = Text(fields, "tool_name"),
            LastMessage = Text(fields, "last_assistant_message"),
            Message = Text(fields, "message"),
            Entrypoint = EmptyAsNull(entrypoint),
            Input = input,
            BackgroundRunning = running.Count > 0,
            Launched = LaunchedBy(fields),
            Listed = running.Where(task => Text(task, "type") == "subagent").Select(task => Named(Text(task, "id"), Text(task, "description"), Text(task, "agent_type"))).ToList(),
        };
    }

    static IEnumerable<IDictionary<string, object>> RunningTasks(IDictionary<string, object> fields)
    {
        object tasks;
        fields.TryGetValue("background_tasks", out tasks);
        return (tasks as object[] ?? new object[0]).OfType<IDictionary<string, object>>().Where(task => Text(task, "status") == "running");
    }

    static Subagent LaunchedBy(IDictionary<string, object> fields)
    {
        object answer;
        fields.TryGetValue("tool_response", out answer);
        var launch = answer as IDictionary<string, object>;
        if (launch == null || Text(fields, "tool_name") != "Agent" || Text(launch, "status") != "async_launched" || Text(launch, "agentId") == null) return null;
        return Named(Text(launch, "agentId"), Text(launch, "description"), null);
    }

    static Subagent Named(string id, string description, string type)
    {
        return new Subagent { Id = id, Name = EmptyAsNull(description) ?? EmptyAsNull(type) };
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
