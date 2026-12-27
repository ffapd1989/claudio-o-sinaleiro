using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public sealed class Selection
{
    public IList<Notice> Visible;
    public int Hidden;
}

public static class StackRules
{
    public const int Max = 4;

    public static Selection Select(IEnumerable<Notice> notices, Func<NoticeKind, bool> show, Func<Notice, double> heightWithSpacing, double room)
    {
        var shown = notices.Where(notice => show(notice.Kind) && notice.SnoozedUntil == null).ToList();
        var pending = shown.Where(notice => notice.Pending).OrderByDescending(notice => notice.Order);
        var finished = shown.Where(notice => !notice.Pending).OrderBy(notice => notice.Kind).ThenByDescending(notice => notice.Order);
        var fitting = new List<Notice>();
        foreach (var notice in pending.Concat(finished).Take(Max))
        {
            room -= heightWithSpacing(notice);
            if (room < 0 && fitting.Count > 0) break;
            fitting.Add(notice);
        }
        var visible = fitting.OrderBy(notice => notice.Order).ToList();
        return new Selection { Visible = visible, Hidden = shown.Count - visible.Count };
    }

    public static NoticeKind? MostUrgent(IEnumerable<Notice> notices)
    {
        var kinds = notices.Select(notice => notice.Kind).ToList();
        if (kinds.Count == 0) return null;
        return kinds.Min();
    }
}

public sealed class Connector
{
    public bool Above;
    public bool Below;

    public static Connector Of(IList<Notice> topToBottom, int place)
    {
        return new Connector { Above = Reaches(topToBottom, place), Below = topToBottom[place].Kind == NoticeKind.Subagent && Reaches(topToBottom, place + 1) };
    }

    static bool Reaches(IList<Notice> topToBottom, int subagent)
    {
        return subagent > 0 && subagent < topToBottom.Count && topToBottom[subagent].Kind == NoticeKind.Subagent && topToBottom[subagent - 1].Session == topToBottom[subagent].Session;
    }
}

public static class Age
{
    public static string Since(DateTime arrival, DateTime now, Texts texts)
    {
        var elapsed = now - arrival;
        if (elapsed.TotalMinutes < 1) return texts.AgeNow;
        if (elapsed.TotalMinutes < 60) return string.Format(texts.AgeMinutes, (int)elapsed.TotalMinutes);
        return string.Format(texts.AgeHours, (int)elapsed.TotalHours);
    }
}

public sealed class Expiry
{
    public readonly TimeSpan? Limit;
    TimeSpan used;
    DateTime? runningSince;

    public Expiry(TimeSpan? limit)
    {
        Limit = limit;
    }

    public void Start(DateTime now)
    {
        used = TimeSpan.Zero;
        runningSince = now;
    }

    public void Pause(DateTime now)
    {
        if (runningSince == null) return;
        used += now - runningSince.Value;
        runningSince = null;
    }

    public void Resume(DateTime now)
    {
        if (runningSince == null) runningSince = now;
    }

    public bool Counting { get { return runningSince != null; } }

    public TimeSpan? Left(DateTime now)
    {
        if (Limit == null) return null;
        var left = Limit.Value - used - (runningSince == null ? TimeSpan.Zero : now - runningSince.Value);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    public double ShareLeft(DateTime now)
    {
        return Left(now).Value.TotalMilliseconds / Limit.Value.TotalMilliseconds;
    }

    public bool Expired(DateTime now)
    {
        return Left(now) == TimeSpan.Zero;
    }
}

public static class Crashes
{
    public const int Limit = 3;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    public static bool Reopen(IList<DateTime> earlierCrashes, DateTime now)
    {
        return earlierCrashes.Count(crash => now - crash < Window) + 1 < Limit;
    }

    public static IList<DateTime> Load(string path)
    {
        var found = new List<DateTime>();
        try
        {
            if (!System.IO.File.Exists(path)) return found;
            foreach (var line in System.IO.File.ReadAllLines(path))
            {
                DateTime moment;
                if (DateTime.TryParseExact(line.Trim(), "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out moment)) found.Add(moment);
            }
        }
        catch (System.IO.IOException)
        {
        }
        return found;
    }

    public static void Add(string path, DateTime now)
    {
        System.IO.File.AppendAllText(path, now.ToString("o", CultureInfo.InvariantCulture) + Environment.NewLine);
    }
}
