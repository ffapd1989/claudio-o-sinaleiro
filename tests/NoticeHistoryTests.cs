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

    static NoticeHistory Sample()
    {
        var history = new NoticeHistory();
        history.Add(new Notice { Id = "1", Kind = NoticeKind.Permission, Project = "api", Title = "Paginate the orders", Detail = new Detail { Code = "npm test" } });
        history.Add(new Notice { Id = "2", Kind = NoticeKind.Done, Project = "site", Title = "Landing page", Detail = new Detail { Text = "Added the hero image" } });
        history.Add(new Notice { Id = "3", Kind = NoticeKind.Question, Project = "API", Title = "Which header?" });
        return history;
    }

    static string Ids(NoticeHistory history, string project, string text, params NoticeKind[] kinds)
    {
        return string.Join(",", history.Filtered(kinds, project, text).Select(notice => notice.Id));
    }

    [Case("the history filters by kind and by project, whatever the case of the folder")]
    static void Filters()
    {
        var history = Sample();
        var every = new[] { NoticeKind.Permission, NoticeKind.Question, NoticeKind.Done };
        Check.Equal("3,2,1", Ids(history, null, "", every));
        Check.Equal("3,1", Ids(history, null, null, NoticeKind.Permission, NoticeKind.Question));
        Check.Equal("3,1", Ids(history, "api", "", every));
        Check.Equal("1", Ids(history, "api", "", NoticeKind.Permission));
        Check.Equal("", Ids(history, "site", "", NoticeKind.Permission));
        Check.Equal("API,site", string.Join(",", history.Projects()));
    }

    [Case("the history search reads the title, the project and the detail, in any case")]
    static void Search()
    {
        var history = Sample();
        var every = new[] { NoticeKind.Permission, NoticeKind.Question, NoticeKind.Done };
        Check.Equal("1", Ids(history, null, "NPM", every));
        Check.Equal("2", Ids(history, null, " hero ", every));
        Check.Equal("3", Ids(history, null, "header", every));
        Check.Equal("2", Ids(history, null, "site", every));
        Check.Equal("", Ids(history, null, "nothing like this", every));
    }

    [Case("clearing the history empties it and counts as a change")]
    static void Clears()
    {
        var history = Sample();
        var before = history.Changes;
        history.Clear();
        Check.Equal(0, history.NewestFirst.Count);
        Check.True(history.Changes > before, "a change");
    }
}
