using System;
using System.Collections.Generic;
using System.Linq;

public sealed class NoticeHistory
{
    public const int Max = 50;

    readonly List<Notice> newestFirst = new List<Notice>();

    public IList<Notice> NewestFirst { get { return newestFirst.AsReadOnly(); } }

    public int Changes { get; private set; }

    public void Add(Notice notice)
    {
        Changes++;
        var at = newestFirst.FindIndex(earlier => earlier.Id == notice.Id);
        if (at >= 0)
        {
            newestFirst[at] = notice;
            return;
        }
        newestFirst.Insert(0, notice);
        if (newestFirst.Count > Max) newestFirst.RemoveAt(Max);
    }

    public void Clear()
    {
        Changes++;
        newestFirst.Clear();
    }

    public IList<string> Projects()
    {
        return newestFirst.Select(notice => notice.Project).Where(project => !string.IsNullOrEmpty(project)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(project => project, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public IList<Notice> Filtered(ICollection<NoticeKind> kinds, string project, string text)
    {
        var words = (text ?? "").Trim();
        return newestFirst.Where(notice => kinds.Contains(notice.Kind)
            && (project == null || string.Equals(notice.Project, project, StringComparison.OrdinalIgnoreCase))
            && (words.Length == 0 || Says(notice, words))).ToList();
    }

    static bool Says(Notice notice, string words)
    {
        var detail = notice.Detail ?? new Detail();
        return new[] { notice.Title, notice.Project, detail.Text, detail.Code, detail.Gray }.Any(field => field != null && field.IndexOf(words, StringComparison.CurrentCultureIgnoreCase) >= 0);
    }
}
