using System;
using System.Collections.Generic;
using System.Linq;

static class StackRulesTests
{
    static readonly DateTime T0 = new DateTime(2026, 1, 1, 10, 0, 0);

    static Notice Make(NoticeKind kind, long order)
    {
        return new Notice { Kind = kind, Order = order, Key = kind + "|" + order };
    }

    static Notice P(long order) { return Make(NoticeKind.Permission, order); }
    static Notice Q(long order) { return Make(NoticeKind.Question, order); }
    static Notice D(long order) { return Make(NoticeKind.Done, order); }

    static string Orders(IEnumerable<Notice> notices)
    {
        return string.Join(",", notices.Select(notice => notice.Order));
    }

    [Case("up to four: newest pending, then done, in arrival order")]
    static void Selects()
    {
        var selection = StackRules.Select(new[] { D(1), P(2), P(3), P(4), D(5), P(6) }, kind => true);
        Check.Equal("2,3,4,6", Orders(selection.Visible));
        Check.Equal(2, selection.Hidden);
    }

    [Case("with few pending, the newest done ones fill in")]
    static void FillsIn()
    {
        Check.Equal("1,2,4,5", Orders(StackRules.Select(new[] { P(1), P(2), D(3), D(4), D(5) }, kind => true).Visible));
    }

    [Case("a kind turned off neither shows nor counts in +N")]
    static void TurnedOff()
    {
        var selection = StackRules.Select(new[] { P(1), D(2), D(3), D(4), D(5), D(6) }, kind => kind != NoticeKind.Done);
        Check.Equal("1", Orders(selection.Visible));
        Check.Equal(0, selection.Hidden);
    }

    [Case("a test card added again replaces the earlier one of its kind")]
    static void SampleReplaced()
    {
        var samples = new List<Notice>();
        CardStack.AddSample(samples, new Notice { Key = "test|Permission", Id = "1" });
        CardStack.AddSample(samples, new Notice { Key = "test|Question", Id = "2" });
        CardStack.AddSample(samples, new Notice { Key = "test|Permission", Id = "3" });
        Check.Equal("2,3", string.Join(",", samples.Select(sample => sample.Id)));
    }

    [Case("the most urgent is permission, then question, then done")]
    static void Urgent()
    {
        Check.Equal(NoticeKind.Question, StackRules.MostUrgent(new[] { D(1), Q(2) }));
        Check.Equal(NoticeKind.Permission, StackRules.MostUrgent(new[] { D(1), P(2), Q(3) }));
        Check.Null(StackRules.MostUrgent(new Notice[0]));
    }

    [Case("age: now, N min ago, N h ago")]
    static void Since()
    {
        var texts = Texts.For(Locale.En);
        Check.Equal("now", Age.Since(T0, T0.AddSeconds(59), texts));
        Check.Equal("3 min ago", Age.Since(T0, T0.AddMinutes(3), texts));
        Check.Equal("59 min ago", Age.Since(T0, T0.AddMinutes(59.9), texts));
        Check.Equal("2 h ago", Age.Since(T0, T0.AddMinutes(125), texts));
        Check.Equal("now", Age.Since(T0, T0.AddSeconds(-5), texts));
    }

    [Case("expiry counts from entering and stops with the mouse over the card")]
    static void Expires()
    {
        var expiry = new Expiry(TimeSpan.FromSeconds(15));
        expiry.Start(T0);
        Check.True(!expiry.Expired(T0.AddSeconds(14)), "14 s");
        expiry.Pause(T0.AddSeconds(10));
        expiry.Resume(T0.AddSeconds(40));
        Check.True(!expiry.Expired(T0.AddSeconds(44)), "44 s with 30 s paused");
        Check.True(expiry.Expired(T0.AddSeconds(45)), "45 s");
        var never = new Expiry(null);
        never.Start(T0);
        Check.True(!never.Expired(T0.AddDays(3)), "never");
    }

    [Case("a paused expiry does not run out while paused")]
    static void PausedStays()
    {
        var expiry = new Expiry(TimeSpan.FromSeconds(5));
        expiry.Start(T0);
        expiry.Pause(T0.AddSeconds(1));
        Check.True(!expiry.Expired(T0.AddMinutes(10)), "paused");
    }

    [Case("crash: reopen on the first and second, give up on the third within 10 min")]
    static void Reopens()
    {
        Check.True(Crashes.Reopen(new DateTime[0], T0), "first");
        Check.True(Crashes.Reopen(new[] { T0 }, T0.AddMinutes(1)), "second");
        Check.True(!Crashes.Reopen(new[] { T0, T0.AddMinutes(1) }, T0.AddMinutes(2)), "third");
        Check.True(Crashes.Reopen(new[] { T0, T0.AddMinutes(1) }, T0.AddMinutes(11)), "the first one left the window");
    }
}
