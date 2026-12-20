using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public enum NoticeKind { Permission, Question, Done }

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

    public void Apply(HookEvent hookEvent, DateTime now, string title, Func<string, bool> onScreen)
    {
        if (hookEvent == null || hookEvent.Headless) return;
        var session = hookEvent.Session;
        var agent = hookEvent.Agent;
        var tool = hookEvent.Tool;
        Func<Notice, bool> ownAgent = notice => notice.Agent == agent;
        switch (hookEvent.Name)
        {
            case "PermissionRequest":
                if (tool == AskTool) Raise(hookEvent, NoticeKind.Question, AskTool, null, now, title, onScreen);
                else Raise(hookEvent, NoticeKind.Permission, tool, tool == null ? null : Mark(tool, hookEvent.Input), now, title, onScreen);
                break;
            case "PreToolUse":
                if (tool == AskTool) Raise(hookEvent, NoticeKind.Question, AskTool, null, now, title, onScreen);
                break;
            case "Elicitation":
                Raise(hookEvent, NoticeKind.Question, null, null, now, title, onScreen);
                break;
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
                if (agent != null) DropPending(session, ownAgent);
                break;
            case "UserPromptSubmit":
                DropPending(session, ownAgent);
                DropDone(session);
                break;
            case "SessionEnd":
            case "Interrupt":
            case "StopFailure":
                DropPending(session, notice => true);
                DropDone(session);
                break;
            case "Stop":
                DropPending(session, ownAgent);
                DropDone(session);
                notices.Add(Build(hookEvent, NoticeKind.Done, DoneKey(session), null, null, now, title, ++lastOrder));
                break;
        }
    }

    public bool Remove(string key)
    {
        return notices.RemoveAll(notice => notice.Key == key) > 0;
    }

    public int RemoveWhere(Func<Notice, bool> match)
    {
        return notices.RemoveAll(notice => match(notice));
    }

    void Raise(HookEvent hookEvent, NoticeKind kind, string tool, string mark, DateTime now, string title, Func<string, bool> onScreen)
    {
        var key = PendingKey(hookEvent.Session, hookEvent.Agent);
        var at = notices.FindIndex(notice => notice.Key == key);
        var old = at >= 0 ? notices[at] : null;
        var same = old != null && old.Kind == kind && old.Tool == tool && old.Mark == mark;
        var order = old != null && (same || onScreen(key)) ? old.Order : ++lastOrder;
        var raised = Build(hookEvent, kind, key, tool, mark, same ? old.Arrival : now, title, order);
        if (same) raised.Id = old.Id;
        if (old != null) notices[at] = raised;
        else notices.Add(raised);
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
            Project = SessionTitles.FolderName(hookEvent.Cwd),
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
        notices.RemoveAll(notice => notice.Kind != NoticeKind.Done && notice.Session == session && match(notice));
    }

    void DropDone(string session)
    {
        notices.RemoveAll(notice => notice.Kind == NoticeKind.Done && notice.Session == session);
    }

    static string PendingKey(string session, string agent)
    {
        return "p|" + session + "|" + (agent ?? "");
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
