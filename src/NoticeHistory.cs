using System.Collections.Generic;

public sealed class NoticeHistory
{
    public const int Max = 50;

    readonly List<Notice> newestFirst = new List<Notice>();

    public IList<Notice> NewestFirst { get { return newestFirst.AsReadOnly(); } }

    public void Add(Notice notice)
    {
        var at = newestFirst.FindIndex(earlier => earlier.Id == notice.Id);
        if (at >= 0)
        {
            newestFirst[at] = notice;
            return;
        }
        newestFirst.Insert(0, notice);
        if (newestFirst.Count > Max) newestFirst.RemoveAt(Max);
    }
}
