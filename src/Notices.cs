using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

public enum NoticeKind { Permission, Question, Done, Subagent }

public sealed class Notice
{
    public string Id;
    public string Key;
    public string Session;
    public string Agent;
    public string Tool;
    public string Mark;
    public string Cwd;
    public string Project;
    public string Title;
    public NoticeKind Kind;
    public Detail Detail;
    public DateTime Arrival;
    public long Order;
    public bool FromVsCode;
    public DateTime? SnoozedUntil;

    public bool Pending { get { return Kind == NoticeKind.Permission || Kind == NoticeKind.Question; } }
}

public sealed class NoticeState
{
    const string AskTool = "AskUserQuestion";

    readonly Func<Texts> texts;
    readonly List<Notice> notices = new List<Notice>();
    long lastOrder;

    public NoticeState(Func<Texts> texts)
    {
        this.texts = texts;
    }

    public IList<Notice> All { get { return notices.AsReadOnly(); } }

    public Notice Apply(HookEvent hookEvent, DateTime now, string title, Func<string, bool> onScreen)
    {
        if (hookEvent == null || hookEvent.Headless) return null;
        var session = hookEvent.Session;
        var agent = hookEvent.Agent;
        var tool = hookEvent.Tool;
        Func<Notice, bool> ownAgent = notice => notice.Agent == agent;
        switch (hookEvent.Name)
        {
            case "PermissionRequest":
                if (tool == AskTool) return Raise(hookEvent, NoticeKind.Question, AskTool, null, now, title, onScreen);
                return Raise(hookEvent, NoticeKind.Permission, tool, tool == null ? null : Mark(tool, hookEvent.Input), now, title, onScreen);
            case "PreToolUse":
                if (tool == AskTool) return Raise(hookEvent, NoticeKind.Question, AskTool, null, now, title, onScreen);
                break;
            case "Elicitation":
                return Raise(hookEvent, NoticeKind.Question, null, null, now, title, onScreen);
            case "ElicitationResult":
                DropPending(session, notice => ownAgent(notice) && notice.Kind == NoticeKind.Question && notice.Tool == null);
                break;
            case "PostToolUse":
            case "PostToolUseFailure":
                if (tool == null) break;
                var finished = Mark(tool, hookEvent.Input);
                DropPending(session, notice => ownAgent(notice) && (notice.Tool == AskTool ? tool == AskTool : notice.Mark == finished));
                break;
            case "SubagentStop":
                if (agent == null) break;
                DropPending(session, ownAgent);
                if (hookEvent.AgentType == null) break;
                Remove(SubagentKey(session, agent));
                var report = Build(hookEvent, NoticeKind.Subagent, SubagentKey(session, agent), null, null, now, title, ++lastOrder);
                notices.Add(report);
                return report;
            case "UserPromptSubmit":
                DropPending(session, ownAgent);
                DropDone(session);
                break;
            case "SessionEnd":
            case "Interrupt":
            case "StopFailure":
                RemoveWhere(notice => notice.Session == session);
                break;
            case "Stop":
                DropPending(session, ownAgent);
                DropDone(session);
                var done = Build(hookEvent, NoticeKind.Done, DoneKey(session), null, null, now, title, ++lastOrder);
                notices.Add(done);
                return done;
        }
        return null;
    }

    public bool Remove(string key)
    {
        return notices.RemoveAll(notice => notice.Key == key) > 0;
    }

    public void Snooze(string key, DateTime until)
    {
        foreach (var notice in notices.Where(notice => notice.Key == key)) notice.SnoozedUntil = until;
    }

    public bool Wake(DateTime now)
    {
        var due = notices.Where(notice => notice.SnoozedUntil <= now).OrderBy(notice => notice.SnoozedUntil).ToList();
        foreach (var notice in due)
        {
            notice.SnoozedUntil = null;
            notice.Order = ++lastOrder;
        }
        return due.Count > 0;
    }

    public int RemoveWhere(Func<Notice, bool> match)
    {
        return notices.RemoveAll(notice => match(notice));
    }

    Notice Raise(HookEvent hookEvent, NoticeKind kind, string tool, string mark, DateTime now, string title, Func<string, bool> onScreen)
    {
        var key = PendingKey(hookEvent.Session, hookEvent.Agent);
        var at = notices.FindIndex(notice => notice.Key == key);
        var old = at >= 0 ? notices[at] : null;
        var same = old != null && old.Kind == kind && old.Tool == tool && old.Mark == mark;
        var order = old != null && (same || onScreen(key)) ? old.Order : ++lastOrder;
        var raised = Build(hookEvent, kind, key, tool, mark, same ? old.Arrival : now, title, order);
        if (same)
        {
            raised.Id = old.Id;
            raised.SnoozedUntil = old.SnoozedUntil;
        }
        if (old != null) notices[at] = raised;
        else notices.Add(raised);
        return raised;
    }

    Notice Build(HookEvent hookEvent, NoticeKind kind, string key, string tool, string mark, DateTime arrival, string title, long order)
    {
        return new Notice
        {
            Id = kind + ":" + key + ":" + arrival.Ticks + ":" + order,
            Key = key,
            Session = hookEvent.Session,
            Agent = kind == NoticeKind.Done ? null : hookEvent.Agent,
            Tool = tool,
            Mark = mark,
            Cwd = hookEvent.Cwd,
            Project = SessionTitles.ProjectName(hookEvent.Cwd),
            Title = title,
            Kind = kind,
            Detail = Detail.From(hookEvent, texts()),
            Arrival = arrival,
            Order = order,
            FromVsCode = hookEvent.FromVsCode,
        };
    }

    void DropPending(string session, Func<Notice, bool> match)
    {
        notices.RemoveAll(notice => notice.Pending && notice.Session == session && match(notice));
    }

    void DropDone(string session)
    {
        notices.RemoveAll(notice => notice.Kind == NoticeKind.Done && notice.Session == session);
    }

    static string PendingKey(string session, string agent)
    {
        return "p|" + session + "|" + (agent ?? "");
    }

    static string SubagentKey(string session, string agent)
    {
        return "s|" + session + "|" + agent;
    }

    static string DoneKey(string session)
    {
        return "d|" + session;
    }

    static string Mark(string tool, object input)
    {
        return tool + "\0" + new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(input);
    }
}
