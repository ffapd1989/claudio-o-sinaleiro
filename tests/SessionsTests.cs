using System;
using System.Linq;

static class SessionsTests
{
    static readonly DateTime T0 = new DateTime(2026, 1, 1, 10, 0, 0);
    static readonly TimeSpan Long = TimeSpan.FromHours(4);
    const string RunningTask = ",\"background_tasks\":[{\"id\":\"a1\",\"type\":\"subagent\",\"status\":\"running\"}]";

    static HookEvent Event(string name, string session, string tool = null, string agent = null, string entrypoint = null, string more = "")
    {
        var json = "{\"hook_event_name\":\"" + name + "\",\"session_id\":\"" + session + "\",\"cwd\":\"C:\\\\work\\\\" + session + "\""
            + (tool == null ? "" : ",\"tool_name\":\"" + tool + "\",\"tool_input\":{\"command\":\"dir\"}")
            + (agent == null ? "" : ",\"agent_id\":\"" + agent + "\"") + more + "}";
        return HookEvent.Parse(json, entrypoint);
    }

    static Sessions New()
    {
        return new Sessions(() => Texts.For(Locale.En));
    }

    static void On(Sessions sessions, int minute, HookEvent hookEvent, string title = null)
    {
        sessions.Apply(hookEvent, T0.AddMinutes(minute), title);
    }

    static SessionRow Only(Sessions sessions, int minute)
    {
        return sessions.Rows(T0.AddMinutes(minute), Long).Single();
    }

    [Case("sessions: a prompt or a tool that ran means working")]
    static void Working()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "s1"));
        Check.Equal(SessionState.Working, Only(sessions, 0).State);
        On(sessions, 1, Event("Stop", "s1"));
        On(sessions, 2, Event("PostToolUse", "s1", "Read"));
        Check.Equal(SessionState.Working, Only(sessions, 2).State);
        Check.Equal(T0.AddMinutes(2), Only(sessions, 2).Since);
    }

    [Case("sessions: a permission or a question means waiting, until the events that end it")]
    static void Waiting()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "s1"));
        On(sessions, 1, Event("PermissionRequest", "s1", "Bash"));
        Check.Equal(SessionState.Waiting, Only(sessions, 1).State);
        On(sessions, 2, Event("PostToolUse", "s1", "Read"));
        Check.Equal(SessionState.Waiting, Only(sessions, 2).State);
        Check.Equal(T0.AddMinutes(1), Only(sessions, 2).Since);
        On(sessions, 3, Event("PostToolUse", "s1", "Bash"));
        Check.Equal(SessionState.Working, Only(sessions, 3).State);
        On(sessions, 4, Event("PreToolUse", "s1", "AskUserQuestion"));
        Check.Equal(SessionState.Waiting, Only(sessions, 4).State);
        On(sessions, 5, Event("Elicitation", "s2"));
        Check.Equal(2, sessions.Rows(T0.AddMinutes(5), Long).Count(row => row.State == SessionState.Waiting));
    }

    [Case("sessions: a card dismissed while its session waits leaves the session waiting")]
    static void DismissedCard()
    {
        var sessions = New();
        var cards = new NoticeState(() => Texts.For(Locale.En));
        var asks = Event("PermissionRequest", "s1", "Bash");
        var raised = cards.Apply(asks, T0, null, key => false);
        On(sessions, 0, asks);
        cards.Remove(raised.Key);
        Check.Equal(0, cards.All.Count);
        Check.Equal(SessionState.Waiting, Only(sessions, 30).State);
    }

    [Case("sessions: a subagent that asks keeps the session waiting through the main conversation's prompt")]
    static void SubagentAsks()
    {
        var sessions = New();
        On(sessions, 0, Event("PermissionRequest", "s1", "Bash", "a1"));
        On(sessions, 1, Event("UserPromptSubmit", "s1"));
        Check.Equal(SessionState.Waiting, Only(sessions, 1).State);
        On(sessions, 2, Event("SubagentStop", "s1", null, "a1"));
        Check.Equal(SessionState.Working, Only(sessions, 2).State);
    }

    [Case("sessions: the end of the turn means idle, unless a background task still runs")]
    static void Idle()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "s1"));
        On(sessions, 1, Event("Stop", "s1", more: RunningTask));
        Check.Equal(SessionState.Working, Only(sessions, 1).State);
        On(sessions, 2, Event("SubagentStop", "s1", null, "a1", more: RunningTask));
        Check.Equal(SessionState.Working, Only(sessions, 2).State);
        On(sessions, 3, Event("Stop", "s1", more: ",\"background_tasks\":[]"));
        Check.Equal(SessionState.Idle, Only(sessions, 3).State);
        On(sessions, 4, Event("UserPromptSubmit", "s1"));
        On(sessions, 5, Event("Interrupt", "s1"));
        Check.Equal(SessionState.Idle, Only(sessions, 5).State);
    }

    static HookEvent Captured(string file)
    {
        return HookEvent.Parse(System.IO.File.ReadAllText(@"tests\events\" + file + ".json"), "claude-vscode");
    }

    static string Subagents(Sessions sessions, int minute)
    {
        return string.Join(" | ", SessionsPanel.Subagents(Only(sessions, minute), Texts.For(Locale.En)));
    }

    [Case("subagents: a background one counts from its launch, by its task, until it stops")]
    static void BackgroundSubagent()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "00000000-0000-0000-0000-000000000001"));
        Check.Equal("", Subagents(sessions, 0));
        On(sessions, 1, Captured("PostToolUse-Agent-background"));
        Check.Equal("Review the parser", Subagents(sessions, 1));
        On(sessions, 2, Captured("Stop-background-subagent"));
        Check.Equal("Review the parser", Subagents(sessions, 2));
        On(sessions, 3, Captured("SubagentStop"));
        Check.Equal("", Subagents(sessions, 3));
        On(sessions, 3, Captured("PostToolUse-SubagentHandback"));
        Check.Equal("", Subagents(sessions, 3));
    }

    [Case("subagents: a foreground one counts from its first tool, by its type")]
    static void ForegroundSubagent()
    {
        var sessions = New();
        On(sessions, 0, Captured("PostToolUse-Agent-background"));
        On(sessions, 1, Captured("PostToolUse-Read-subagent"));
        On(sessions, 1, Captured("PostToolUse-Read-subagent"));
        Check.Equal("Review the parser | Explore", Subagents(sessions, 1));
        On(sessions, 2, Event("PostToolUse", "00000000-0000-0000-0000-000000000001", "Read", "agent-two", more: ",\"agent_type\":\"general-purpose\""));
        On(sessions, 2, Event("PostToolUse", "00000000-0000-0000-0000-000000000001", "Read", "agent-three", more: ",\"agent_type\":\"Explore\""));
        Check.Equal("Review the parser | Explore ×2", Subagents(sessions, 2));
    }

    [Case("subagents: the end of the turn keeps only the ones it lists, so one stopped by force leaves")]
    static void StoppedByForce()
    {
        var sessions = New();
        On(sessions, 0, Captured("PostToolUse-Read-subagent"));
        On(sessions, 1, Captured("Stop-background-subagent"));
        Check.Equal("Review the parser", Subagents(sessions, 1));
        On(sessions, 2, Captured("Stop"));
        Check.Equal("", Subagents(sessions, 2));
    }

    [Case("subagents: an interruption and a failed stop clear them")]
    static void InterruptedSubagents()
    {
        foreach (var end in new[] { "Interrupt", "StopFailure" })
        {
            var sessions = New();
            On(sessions, 0, Captured("PostToolUse-Agent-background"));
            On(sessions, 1, Event(end, "00000000-0000-0000-0000-000000000001"));
            Check.Equal("", Subagents(sessions, 1));
        }
    }

    [Case("subagents: one silent for 15 minutes leaves the count, unless it waits for the user")]
    static void SilentSubagent()
    {
        var sessions = New();
        On(sessions, 0, Captured("PostToolUse-Read-subagent"));
        On(sessions, 0, Event("PermissionRequest", "00000000-0000-0000-0000-000000000001", "Bash", "asking"));
        Check.Equal("Explore | Subagent", Subagents(sessions, 14));
        Check.Equal("Subagent", Subagents(sessions, 15));
    }

    [Case("subagents: past six names, the row shows five and counts the rest")]
    static void ManySubagents()
    {
        var row = new SessionRow();
        foreach (var name in new[] { "a", "b", "c", "d", "e", "f" }) row.Subagents.Add(new Subagent { Id = name, Name = name });
        Func<string> shown = () => string.Join(" ", SessionsPanel.Subagents(row, Texts.For(Locale.En)));
        Check.Equal("a b c d e f", shown());
        row.Subagents.Add(new Subagent { Id = "f2", Name = "f" });
        row.Subagents.Add(new Subagent { Id = "g", Name = "g" });
        Check.Equal("a b c d e +3", shown());
    }

    [Case("subagents: a change in the count redraws the panel")]
    static void SubagentsRedraw()
    {
        var sessions = New();
        On(sessions, 0, Captured("PostToolUse-Read-subagent"));
        var before = SessionsPanel.Shown(sessions.Rows(T0, Long), Texts.For(Locale.En), T0);
        On(sessions, 0, Captured("PostToolUse-Agent-background"));
        Check.True(before != SessionsPanel.Shown(sessions.Rows(T0, Long), Texts.For(Locale.En), T0), "shown again");
    }

    [Case("sessions: a failed stop means stopped, and the next prompt means working")]
    static void Stopped()
    {
        var sessions = New();
        On(sessions, 0, Event("PermissionRequest", "s1", "Bash"));
        On(sessions, 1, Event("StopFailure", "s1"));
        Check.Equal(SessionState.Stopped, Only(sessions, 1).State);
        On(sessions, 2, Event("UserPromptSubmit", "s1"));
        Check.Equal(SessionState.Working, Only(sessions, 2).State);
    }

    [Case("sessions: an ended, a headless and a long silent session are not listed")]
    static void NotListed()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "ended"));
        On(sessions, 0, Event("UserPromptSubmit", "headless", entrypoint: "sdk-cli"));
        On(sessions, 0, Event("Stop", "silent"));
        On(sessions, 1, Event("SessionEnd", "ended"));
        Check.Equal("silent", Only(sessions, 1).Session);
        On(sessions, 200, Event("UserPromptSubmit", "recent"));
        Check.Equal(2, sessions.Rows(T0.AddMinutes(239), Long).Count);
        Check.Equal("recent", Only(sessions, 240).Session);
    }

    [Case("sessions: the time waited adds every wait, finished or not")]
    static void TimeWaited()
    {
        var sessions = New();
        On(sessions, 0, Event("PermissionRequest", "s1", "Bash"));
        On(sessions, 5, Event("PostToolUse", "s1", "Bash"));
        On(sessions, 10, Event("Elicitation", "s2"));
        On(sessions, 12, Event("PermissionRequest", "s3", "Bash"));
        On(sessions, 13, Event("SessionEnd", "s3"));
        Check.Equal(TimeSpan.FromMinutes(5 + 10 + 1), sessions.Waited(T0.AddMinutes(20)));
    }

    [Case("sessions: the title and the folder are the last ones told, and waiting sessions come first")]
    static void TitleAndOrder()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "idle"), "First title");
        On(sessions, 1, Event("Stop", "idle"));
        On(sessions, 2, Event("PostToolUse", "working", "Read"));
        On(sessions, 3, Event("PermissionRequest", "newer", "Bash"));
        On(sessions, 1, Event("PermissionRequest", "older", "Bash"));
        On(sessions, 4, Event("StopFailure", "stopped"));
        On(sessions, 5, Event("Stop", "idle"), "Second title");
        var rows = sessions.Rows(T0.AddMinutes(6), Long);
        Check.Equal("older,newer,stopped,working,idle", string.Join(",", rows.Select(row => row.Session)));
        Check.Equal("Second title", rows.Last().Title);
        Check.Equal("idle", rows.Last().Project);
        Check.Null(rows.First().Title);
    }

    [Case("sessions: by project, the project with a waiting session comes first, then by name")]
    static void ByProject()
    {
        var rows = new[]
        {
            new SessionRow { Session = "1", Project = "zebra", State = SessionState.Idle },
            new SessionRow { Session = "2", Project = "api", State = SessionState.Working },
            new SessionRow { Session = "3", Project = "Zebra", State = SessionState.Waiting },
            new SessionRow { Session = "4", Project = "docs", State = SessionState.Working },
        };
        var projects = SessionsPanel.ByProject(rows);
        Check.Equal("zebra:1+3,api:2,docs:4", string.Join(",", projects.Select(project => project.Key + ":" + string.Join("+", project.Select(row => row.Session)))));
    }

    [Case("sessions: a waiting session carries its oldest request, and the next one to go to is the longest wait in VS Code")]
    static void RequestAndNext()
    {
        var sessions = New();
        On(sessions, 0, Event("PermissionRequest", "terminal", "Bash"));
        On(sessions, 1, Event("PermissionRequest", "s1", "Bash", entrypoint: "claude-vscode"));
        On(sessions, 2, Event("PermissionRequest", "s1", "Read", "a1", "claude-vscode"));
        On(sessions, 3, Event("Elicitation", "s2", entrypoint: "claude-vscode"));
        var rows = sessions.Rows(T0.AddMinutes(4), Long);
        var first = rows.Single(row => row.Session == "s1");
        Check.Equal("Bash", first.Asked.Tool);
        Check.Equal("s1", Sessions.Next(rows).Session);
        On(sessions, 5, Event("PostToolUse", "s1", "Bash", entrypoint: "claude-vscode"));
        Check.Equal("Read", sessions.Rows(T0.AddMinutes(5), Long).Single(row => row.Session == "s1").Asked.Tool);
        On(sessions, 6, Event("SubagentStop", "s1", null, "a1", "claude-vscode"));
        rows = sessions.Rows(T0.AddMinutes(6), Long);
        Check.Null(rows.Single(row => row.Session == "s1").Asked);
        Check.Equal("s2", Sessions.Next(rows).Session);
        On(sessions, 7, Event("ElicitationResult", "s2", entrypoint: "claude-vscode"));
        Check.Null(Sessions.Next(sessions.Rows(T0.AddMinutes(7), Long)));
    }

    [Case("sessions: a session that finished carries its last answer until it moves on")]
    static void LastAnswer()
    {
        var sessions = New();
        On(sessions, 0, Event("UserPromptSubmit", "s1"));
        Check.Null(Only(sessions, 0).Answered);
        On(sessions, 1, Event("Stop", "s1", more: ",\"last_assistant_message\":\"All done.\""));
        Check.Equal("All done.", Only(sessions, 1).Answered.Detail.Text);
        On(sessions, 2, Event("PermissionRequest", "s1", "Bash"));
        Check.Equal("All done.", Only(sessions, 2).Answered.Detail.Text);
        On(sessions, 3, Event("UserPromptSubmit", "s1"));
        Check.Null(Only(sessions, 3).Answered);
    }
    [Case("sessions: the panel takes its surface and its ink from the cards, in both themes")]
    static void ColorsOfTheCards()
    {
        foreach (var light in new[] { false, true })
        {
            var card = Palette.Of(NoticeKind.Done, new Look(), light);
            var panel = new PanelColors(light);
            Check.Equal(card.Surface, ((System.Windows.Media.SolidColorBrush)panel.Surface).Color);
            Check.Equal(card.Title, ((System.Windows.Media.SolidColorBrush)panel.Ink).Color);
        }
    }

    [Case("sessions: a waiting session takes the color of what it asks, and the others the color of their state")]
    static void ColorOfTheState()
    {
        var colors = new PanelColors(false);
        Check.Equal(Palette.Accent(NoticeKind.Question), colors.Of(SessionState.Waiting, new Notice { Kind = NoticeKind.Question }));
        Check.Equal(Palette.Accent(NoticeKind.Permission), colors.Of(SessionState.Waiting, new Notice { Kind = NoticeKind.Permission }));
        Check.Equal(Palette.Accent(NoticeKind.Permission), colors.Of(SessionState.Waiting, null));
        var others = new[] { SessionState.Stopped, SessionState.Working, SessionState.Idle }.Select(state => colors.Of(state, null)).ToList();
        Check.Equal(3, others.Distinct().Count());
        Check.True(Enum.GetValues(typeof(NoticeKind)).Cast<NoticeKind>().All(kind => !others.Contains(Palette.Accent(kind))), "a state's color is none of the kinds'");
    }

    [Case("sessions: the first line of the icon's menu takes the color of what the icon tells, readable in each theme")]
    static void MenuHeader()
    {
        Func<NoticeKind, bool, System.Drawing.Color> word = (kind, light) =>
        {
            var color = Palette.Of(kind, new Look(), light).Word;
            return System.Drawing.Color.FromArgb(color.R, color.G, color.B);
        };
        foreach (var light in new[] { false, true })
        {
            Check.Equal(word(NoticeKind.Done, light), TrayMenu.HeaderColor(TrayState.Listening, light));
            Check.Equal(word(NoticeKind.Permission, light), TrayMenu.HeaderColor(TrayState.Permission, light));
            Check.Equal(word(NoticeKind.Question, light), TrayMenu.HeaderColor(TrayState.Question, light));
        }
        Check.True(TrayMenu.HeaderColor(TrayState.PortTaken, true).GetBrightness() < TrayMenu.HeaderColor(TrayState.PortTaken, false).GetBrightness(), "the red is darker on the light menu");
    }

    [Case("sessions: a duration reads in minutes, then in hours and minutes")]
    static void Lasted()
    {
        Check.Equal("< 1 min", SessionsPanel.Lasted(TimeSpan.FromSeconds(59)));
        Check.Equal("47 min", SessionsPanel.Lasted(TimeSpan.FromMinutes(47.9)));
        Check.Equal("2 h 05 min", SessionsPanel.Lasted(TimeSpan.FromMinutes(125)));
    }
}
