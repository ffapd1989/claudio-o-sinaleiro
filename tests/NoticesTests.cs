using System;
using System.Linq;
using File = System.IO.File;

static class NoticesTests
{
    static readonly DateTime T0 = new DateTime(2026, 1, 1, 10, 0, 0);

    static HookEvent Event(string name, string session, string tool = null, string inputJson = null, string agent = null, string entrypoint = null)
    {
        var json = "{\"hook_event_name\":\"" + name + "\",\"session_id\":\"" + session + "\",\"cwd\":\"C:\\\\work\\\\" + session + "\""
            + (tool == null ? "" : ",\"tool_name\":\"" + tool + "\"")
            + (inputJson == null ? "" : ",\"tool_input\":" + inputJson)
            + (agent == null ? "" : ",\"agent_id\":\"" + agent + "\"") + "}";
        return HookEvent.Parse(json, entrypoint);
    }

    static void On(NoticeState state, int seconds, HookEvent hookEvent, bool onScreen = false)
    {
        state.Apply(hookEvent, T0.AddSeconds(seconds), hookEvent.Session.ToUpper(), key => onScreen);
    }

    static NoticeState New()
    {
        return new NoticeState(() => Texts.For(Locale.En));
    }

    static Notice[] Pending(NoticeState state)
    {
        return state.All.Where(notice => notice.Pending).OrderBy(notice => notice.Order).ToArray();
    }

    static Notice[] Done(NoticeState state)
    {
        return state.All.Where(notice => notice.Kind == NoticeKind.Done).OrderBy(notice => notice.Order).ToArray();
    }

    static HookEvent Finished(string agent, string more = ",\"agent_type\":\"Explore\",\"last_assistant_message\":\"Found **two**.\"")
    {
        return HookEvent.Parse("{\"hook_event_name\":\"SubagentStop\",\"session_id\":\"a\",\"agent_id\":\"" + agent + "\"" + more + "}", null);
    }

    static Notice[] FinishedSubagents(NoticeState state)
    {
        return state.All.Where(notice => notice.Kind == NoticeKind.Subagent).ToArray();
    }

    [Case("a subagent that finishes raises a notice with its report and its name")]
    static void SubagentFinishes()
    {
        var state = New();
        On(state, 0, Finished("A"));
        var notice = FinishedSubagents(state).Single();
        Check.Equal("Found two.", notice.Detail.Text);
        Check.Equal("Explore", notice.Detail.Gray);
        Check.True(!notice.Pending, "nothing to answer");
        On(state, 1, HookEvent.Parse(File.ReadAllText(@"tests\events\SubagentStop.json"), null));
        Check.Equal("Review the parser", FinishedSubagents(state).Last().Detail.Gray);
    }

    [Case("a finished subagent's notice outlives the prompt its report causes and the end of the turn")]
    static void SubagentNoticeStays()
    {
        var state = New();
        On(state, 0, Finished("A"));
        On(state, 1, Event("UserPromptSubmit", "a"));
        On(state, 2, Event("Stop", "a"));
        On(state, 3, Finished("B"));
        On(state, 4, Finished("A"));
        Check.Equal(2, FinishedSubagents(state).Length);
        Check.Equal(1, Done(state).Length);
        On(state, 5, Event("SessionEnd", "a"));
        Check.Equal(0, state.All.Count);
    }

    [Case("Claude Code's own helpers, which stop without a type, raise no notice")]
    static void InternalAgents()
    {
        var state = New();
        On(state, 0, Finished("A", ",\"agent_type\":\"\""));
        On(state, 1, Finished("B", ""));
        Check.Equal(0, state.All.Count);
    }

    [Case("permission is cleared only by PostToolUse of the same tool")]
    static void ClearedBySameTool()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("PostToolUse", "a", "Read"));
        Check.Equal(NoticeKind.Permission, Pending(state)[0].Kind);
        On(state, 3, Event("PostToolUseFailure", "a", "Bash"));
        Check.Equal(0, state.All.Count);
    }

    [Case("two sessions in the same folder stay apart")]
    static void SameFolderApart()
    {
        var state = New();
        state.Apply(Event("PermissionRequest", "a", "Bash"), T0, "repo", key => false);
        state.Apply(Event("PermissionRequest", "b", "Bash"), T0.AddSeconds(1), "repo", key => false);
        Check.Equal(2, Pending(state).Length);
    }

    [Case("a newer notice of the same agent replaces it with a new Id")]
    static void NewerReplaces()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        var firstId = Pending(state)[0].Id;
        On(state, 1, Event("PermissionRequest", "b", "Bash"));
        On(state, 2, Event("PreToolUse", "a", "AskUserQuestion"));
        var a = Pending(state).Single(notice => notice.Session == "a");
        Check.Equal(NoticeKind.Question, a.Kind);
        Check.True(a.Id != firstId, "new Id");
        Check.Equal(2, Pending(state).Length);
    }

    [Case("UserPromptSubmit and SessionEnd clear the session")]
    static void PromptAndEndClear()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("PermissionRequest", "b", "Bash"));
        On(state, 2, Event("Stop", "c"));
        On(state, 3, Event("UserPromptSubmit", "a"));
        On(state, 3, Event("UserPromptSubmit", "c"));
        Check.Equal("b", string.Join(",", state.All.Select(notice => notice.Session)));
        On(state, 5, Event("SessionEnd", "b"));
        Check.Equal(0, state.All.Count);
    }

    [Case("an sdk- entrypoint is ignored, a missing one is kept")]
    static void Entrypoints()
    {
        var headless = New();
        On(headless, 0, Event("Stop", "a", entrypoint: "sdk-cli"));
        Check.Equal(0, headless.All.Count);
        var vscode = New();
        On(vscode, 0, Event("Stop", "a", entrypoint: "claude-vscode"));
        Check.Equal(NoticeKind.Done, vscode.All[0].Kind);
        var unknown = New();
        On(unknown, 0, Event("Stop", "a"));
        Check.Equal(NoticeKind.Done, unknown.All[0].Kind);
    }

    [Case("AskUserQuestion PreToolUse raises a question cleared by its PostToolUse")]
    static void AskQuestion()
    {
        var state = New();
        On(state, 0, Event("PreToolUse", "a", "Bash"));
        Check.Equal(0, state.All.Count);
        On(state, 2, Event("PreToolUse", "a", "AskUserQuestion"));
        Check.Equal(NoticeKind.Question, state.All[0].Kind);
        On(state, 4, Event("PostToolUse", "a", "AskUserQuestion"));
        Check.Equal(0, state.All.Count);
    }

    [Case("the PermissionRequest that follows an AskUserQuestion keeps it a question, with the same Id")]
    static void AskStaysQuestion()
    {
        var state = New();
        var input = "{\"questions\":[{\"question\":\"Which?\",\"options\":[{\"label\":\"A\"}]}]}";
        On(state, 0, Event("PreToolUse", "a", "AskUserQuestion", input));
        var id = state.All[0].Id;
        On(state, 0, Event("PermissionRequest", "a", "AskUserQuestion", input));
        Check.Equal(NoticeKind.Question, state.All.Single().Kind);
        Check.Equal(id, state.All[0].Id);
        Check.Equal("Which?", state.All[0].Detail.Text);
        On(state, 5, Event("PostToolUse", "a", "AskUserQuestion", input));
        Check.Equal(0, state.All.Count);
    }

    [Case("Elicitation raises a question cleared by ElicitationResult")]
    static void Elicitation()
    {
        var state = New();
        On(state, 0, Event("Elicitation", "a"));
        Check.Equal(NoticeKind.Question, state.All[0].Kind);
        On(state, 2, Event("ElicitationResult", "a"));
        Check.Equal(0, state.All.Count);
    }

    [Case("a finished call of the same tool with other input leaves the permission waiting")]
    static void OtherInput()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash", "{\"command\":\"rm build\"}"));
        On(state, 1, Event("PostToolUse", "a", "Bash", "{\"command\":\"ls\"}"));
        Check.Equal(NoticeKind.Permission, state.All[0].Kind);
        On(state, 3, Event("PostToolUse", "a", "Bash", "{\"command\":\"rm build\"}"));
        Check.Equal(0, state.All.Count);
    }

    [Case("an answered question clears even if its input changed")]
    static void AnsweredQuestion()
    {
        var state = New();
        On(state, 0, Event("PreToolUse", "a", "AskUserQuestion", "{\"questions\":[1]}"));
        On(state, 1, Event("PostToolUse", "a", "AskUserQuestion", "{\"questions\":[1],\"answers\":{\"x\":\"y\"}}"));
        Check.Equal(0, state.All.Count);
    }

    [Case("Remove takes out exactly the notice of a key")]
    static void RemoveByKey()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("PermissionRequest", "b", "Bash"));
        Check.True(state.Remove(Pending(state)[1].Key), "removed b");
        Check.Equal("a", string.Join(",", state.All.Select(notice => notice.Session)));
        On(state, 2, Event("Stop", "c"));
        Check.True(state.Remove(Done(state)[0].Key), "removed done");
        Check.Equal(0, Done(state).Length);
        Check.True(!state.Remove("gone"), "unknown key");
    }

    [Case("RemoveWhere drops the notices of a kind turned off")]
    static void RemoveKind()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("Stop", "b"));
        On(state, 2, Event("Stop", "c"));
        Check.Equal(2, state.RemoveWhere(notice => notice.Kind == NoticeKind.Done));
        Check.Equal(NoticeKind.Permission, state.All.Single().Kind);
    }

    [Case("Interrupt and StopFailure clear the session")]
    static void InterruptAndFailure()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("PermissionRequest", "b", "Bash"));
        On(state, 2, Event("Interrupt", "a"));
        Check.Equal("b", string.Join(",", state.All.Select(notice => notice.Session)));
        On(state, 4, Event("StopFailure", "b"));
        Check.Equal(0, state.All.Count);
    }

    [Case("answering one subagent leaves the other subagent's permission waiting")]
    static void OneSubagent()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash", "{\"command\":\"one\"}", "A"));
        On(state, 1, Event("PermissionRequest", "a", "Bash", "{\"command\":\"two\"}", "B"));
        Check.Equal(2, state.All.Count);
        On(state, 3, Event("PostToolUse", "a", "Bash", "{\"command\":\"two\"}", "B"));
        Check.Equal(1, state.All.Count);
        Check.Equal(NoticeKind.Permission, state.All[0].Kind);
    }

    [Case("the same command from two subagents clears only the one that ran")]
    static void SameCommandTwoSubagents()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash", "{\"command\":\"npm test\"}", "A"));
        On(state, 0, Event("PermissionRequest", "a", "Bash", "{\"command\":\"npm test\"}", "B"));
        Check.Equal(2, state.All.Select(notice => notice.Id).Distinct().Count());
        On(state, 1, Event("PostToolUse", "a", "Bash", "{\"command\":\"npm test\"}", "A"));
        Check.Equal(1, state.All.Count);
    }

    [Case("a subagent's request outlives the main turn and leaves with the subagent")]
    static void SubagentOutlives()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash", agent: "A"));
        On(state, 0, Event("PermissionRequest", "a", "Write"));
        On(state, 1, Event("Stop", "a"));
        On(state, 2, Event("UserPromptSubmit", "a"));
        Check.Equal(1, state.All.Count);
        Check.Equal("Bash", state.All[0].Tool);
        On(state, 4, Event("SubagentStop", "a", agent: "A"));
        Check.Equal(0, state.All.Count);
    }

    [Case("Stop removes the main conversation's pending notice and adds the session's done notice")]
    static void StopAddsDone()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("PermissionRequest", "a", "Write", agent: "A"));
        On(state, 2, Event("Stop", "a"));
        Check.Equal("A", Pending(state).Single().Agent);
        Check.Equal("a", Done(state).Single().Session);
    }

    [Case("one done notice per session: a new Stop replaces it with a new Order")]
    static void OneDonePerSession()
    {
        var state = New();
        On(state, 0, Event("Stop", "a"));
        var first = Done(state).Single();
        On(state, 1, Event("Stop", "b"));
        On(state, 2, Event("Stop", "a"));
        var a = Done(state).Single(notice => notice.Session == "a");
        Check.Equal(2, Done(state).Length);
        Check.True(a.Order > first.Order, "new Order");
        Check.True(a.Id != first.Id, "new Id");
    }

    [Case("a pending notice does not leave by time: three hours later it is still there")]
    static void NoTimeout()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 3 * 60 * 60, Event("PermissionRequest", "b", "Bash"));
        Check.Equal(2, Pending(state).Length);
    }

    [Case("a new notice on a key on screen keeps its Order; on a hidden key it gets a new one")]
    static void OrderOnReplace()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"), onScreen: false);
        var order = state.All[0].Order;
        On(state, 1, Event("PreToolUse", "a", "AskUserQuestion"), onScreen: true);
        Check.Equal(order, state.All[0].Order);
        On(state, 2, Event("PermissionRequest", "a", "Write"), onScreen: false);
        Check.True(state.All[0].Order > order, "new Order");
    }

    [Case("the notice carries folder, project, title, detail and whether it comes from VS Code")]
    static void Carries()
    {
        var state = New();
        state.Apply(HookEvent.Parse(File.ReadAllText(@"tests\events\PermissionRequest-Bash.json"), "claude-vscode"), T0, "My session", key => false);
        var notice = state.All.Single();
        Check.Equal(@"C:\work\demo", notice.Cwd);
        Check.Equal("demo", notice.Project);
        Check.Equal("My session", notice.Title);
        Check.Equal("npm test", notice.Detail.Code);
        Check.Equal("Bash", notice.Tool);
        Check.Equal(T0, notice.Arrival);
        Check.True(notice.FromVsCode, "from VS Code");
    }

    [Case("a snoozed notice comes back when its time is up, as the newest")]
    static void SnoozeComesBack()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        var snoozed = Pending(state)[0];
        state.Snooze(snoozed.Key, T0.AddMinutes(3));
        On(state, 60, Event("PermissionRequest", "b", "Bash"));
        Check.True(!state.Wake(T0.AddMinutes(2.9)), "not yet");
        Check.True(snoozed.SnoozedUntil.HasValue, "still snoozed");
        Check.True(state.Wake(T0.AddMinutes(3)), "due");
        Check.Null(snoozed.SnoozedUntil);
        Check.Equal("b,a", string.Join(",", Pending(state).Select(notice => notice.Session)));
        Check.Equal(T0, snoozed.Arrival);
        Check.True(!state.Wake(T0.AddMinutes(4)), "only once");
    }

    [Case("a session that moves on cancels its snoozed notice, pending or done")]
    static void SnoozeCancelled()
    {
        var state = New();
        On(state, 0, Event("PermissionRequest", "a", "Bash"));
        On(state, 1, Event("Stop", "b"));
        foreach (var notice in state.All) state.Snooze(notice.Key, T0.AddMinutes(3));
        On(state, 2, Event("PostToolUse", "a", "Bash"));
        On(state, 3, Event("UserPromptSubmit", "b"));
        Check.Equal(0, state.All.Count);
        Check.True(!state.Wake(T0.AddMinutes(5)), "nothing comes back");
    }

    [Case("the same request repeated stays snoozed, and a new one from the same agent shows at once")]
    static void SnoozeAndNewRequest()
    {
        var state = New();
        On(state, 0, Event("PreToolUse", "a", "AskUserQuestion"));
        state.Snooze(Pending(state)[0].Key, T0.AddMinutes(3));
        On(state, 1, Event("PermissionRequest", "a", "AskUserQuestion"));
        Check.True(Pending(state)[0].SnoozedUntil.HasValue, "same question");
        On(state, 2, Event("PermissionRequest", "a", "Bash"));
        Check.Null(Pending(state)[0].SnoozedUntil);
    }

    [Case("apply returns the notice it raised, and nothing for an event that only clears")]
    static void ReturnsRaised()
    {
        var state = New();
        Check.Equal(NoticeKind.Permission, state.Apply(Event("PermissionRequest", "a", "Bash"), T0, "A", key => false).Kind);
        Check.Equal(NoticeKind.Question, state.Apply(Event("PreToolUse", "a", "AskUserQuestion"), T0, "A", key => false).Kind);
        Check.Equal(NoticeKind.Done, state.Apply(Event("Stop", "a"), T0, "A", key => false).Kind);
        Check.Null(state.Apply(Event("PreToolUse", "a", "Bash"), T0, "A", key => false));
        Check.Null(state.Apply(Event("UserPromptSubmit", "a"), T0, "A", key => false));
        Check.Null(state.Apply(Event("Stop", "a", entrypoint: "sdk-cli"), T0, "A", key => false));
    }
}
