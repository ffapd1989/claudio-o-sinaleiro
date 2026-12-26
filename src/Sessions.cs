using System;
using System.Collections.Generic;
using System.Linq;

public enum SessionState { Waiting, Stopped, Working, Idle }

public sealed class SessionRow
{
    public string Session;
    public string Cwd;
    public string Project;
    public string Title;
    public SessionState State;
    public DateTime Since;
    public DateTime LastEvent;
    public bool FromVsCode;
    public Notice Asked;
    public Notice Answered;
}

public sealed class Sessions
{
    readonly NoticeState asked;
    readonly Dictionary<string, SessionRow> rows = new Dictionary<string, SessionRow>();
    readonly Dictionary<string, SessionState> activity = new Dictionary<string, SessionState>();
    TimeSpan waited;

    public Sessions(Func<Texts> texts)
    {
        asked = new NoticeState(texts);
    }

    public void Apply(HookEvent hookEvent, DateTime now, string title)
    {
        if (hookEvent == null || hookEvent.Headless) return;
        var session = hookEvent.Session;
        asked.Apply(hookEvent, now, title, key => false);
        if (hookEvent.Name == "SessionEnd")
        {
            Leave(session, now);
            return;
        }
        SessionRow row;
        if (!rows.TryGetValue(session, out row))
        {
            row = new SessionRow { Session = session, Since = now };
            rows[session] = row;
            activity[session] = SessionState.Working;
        }
        row.LastEvent = now;
        row.FromVsCode = hookEvent.FromVsCode;
        if (title != null) row.Title = title;
        if (title != null || row.Cwd == null)
        {
            row.Cwd = hookEvent.Cwd;
            row.Project = SessionTitles.ProjectName(hookEvent.Cwd);
        }
        switch (hookEvent.Name)
        {
            case "Stop": activity[session] = hookEvent.BackgroundRunning ? SessionState.Working : SessionState.Idle; break;
            case "Interrupt": activity[session] = SessionState.Idle; break;
            case "StopFailure": activity[session] = SessionState.Stopped; break;
            case "SubagentStop": break;
            default: activity[session] = SessionState.Working; break;
        }
        row.Answered = asked.All.LastOrDefault(notice => notice.Session == session && notice.Kind == NoticeKind.Done);
        row.Asked = asked.All.Where(notice => notice.Session == session && notice.Kind != NoticeKind.Done).OrderBy(notice => notice.Arrival).FirstOrDefault();
        Move(row, row.Asked != null ? SessionState.Waiting : activity[session], now);
    }

    public IList<SessionRow> Rows(DateTime now, TimeSpan silence)
    {
        foreach (var silent in rows.Values.Where(row => now - row.LastEvent >= silence).Select(row => row.Session).ToList()) Leave(silent, now);
        return rows.Values.OrderBy(row => row.State).ThenBy(row => row.State == SessionState.Waiting ? row.Since.Ticks : -row.Since.Ticks).ToList();
    }

    public static SessionRow Next(IEnumerable<SessionRow> rows)
    {
        return rows.Where(row => row.State == SessionState.Waiting && row.FromVsCode).OrderBy(row => row.Since).FirstOrDefault();
    }

    public TimeSpan Waited(DateTime now)
    {
        return rows.Values.Where(row => row.State == SessionState.Waiting).Aggregate(waited, (total, row) => total + (now - row.Since));
    }

    void Move(SessionRow row, SessionState state, DateTime now)
    {
        if (row.State == state && row.Since != default(DateTime)) return;
        if (row.State == SessionState.Waiting) waited += now - row.Since;
        row.State = state;
        row.Since = now;
    }

    void Leave(string session, DateTime now)
    {
        SessionRow row;
        if (!rows.TryGetValue(session, out row)) return;
        if (row.State == SessionState.Waiting) waited += now - row.Since;
        rows.Remove(session);
        activity.Remove(session);
        asked.RemoveWhere(notice => notice.Session == session);
    }
}
