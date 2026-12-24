using System.Linq;

static class NoticeHistoryTests
{
    [Case("the history keeps the newest first")]
    static void NewestFirst()
    {
        var history = new NoticeHistory();
        history.Add(new Notice { Id = "1" });
        history.Add(new Notice { Id = "2" });
        Check.Equal("2,1", string.Join(",", history.NewestFirst.Select(notice => notice.Id)));
    }

    [Case("the same notice seen again is updated where it is, not repeated")]
    static void SameNotice()
    {
        var history = new NoticeHistory();
        history.Add(new Notice { Id = "1", Title = "old" });
        history.Add(new Notice { Id = "2" });
        history.Add(new Notice { Id = "1", Title = "new" });
        Check.Equal("2,1", string.Join(",", history.NewestFirst.Select(notice => notice.Id)));
        Check.Equal("new", history.NewestFirst[1].Title);
    }

    [Case("the history holds 50 notices and forgets the oldest")]
    static void Forgets()
    {
        var history = new NoticeHistory();
        for (var number = 1; number <= 51; number++) history.Add(new Notice { Id = number.ToString() });
        Check.Equal(50, history.NewestFirst.Count);
        Check.Equal("51", history.NewestFirst[0].Id);
        Check.Equal("2", history.NewestFirst[49].Id);
    }
}
