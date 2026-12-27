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

    static Selection Select(IEnumerable<Notice> notices, Func<NoticeKind, bool> show = null, double height = 0, double room = 1000)
    {
        return StackRules.Select(notices, show ?? (kind => true), notice => height, room);
    }

    [Case("up to four: newest pending, then done, in arrival order")]
    static void Selects()
    {
        var selection = Select(new[] { D(1), P(2), P(3), P(4), D(5), P(6) });
        Check.Equal("2,3,4,6", Orders(selection.Visible));
        Check.Equal(2, selection.Hidden);
    }

    [Case("with few pending, the newest done ones fill in")]
    static void FillsIn()
    {
        Check.Equal("1,2,4,5", Orders(Select(new[] { P(1), P(2), D(3), D(4), D(5) }).Visible));
    }

    [Case("a kind turned off neither shows nor counts in +N")]
    static void TurnedOff()
    {
        var selection = Select(new[] { P(1), D(2), D(3), D(4), D(5), D(6) }, kind => kind != NoticeKind.Done);
        Check.Equal("1", Orders(selection.Visible));
        Check.Equal(0, selection.Hidden);
    }

    [Case("tall cards: only as many as the screen holds, the rest counts in +N, and one always shows")]
    static void OnlyWhatFits()
    {
        var notices = new[] { P(1), P(2), D(3), P(4) };
        var three = Select(notices, height: 300, room: 900);
        Check.Equal("1,2,4", Orders(three.Visible));
        Check.Equal(1, three.Hidden);
        Check.Equal("2,4", Orders(Select(notices, height: 300, room: 899).Visible));
        Check.Equal("4", Orders(Select(notices, height: 300, room: 100).Visible));
    }

    [Case("a snoozed notice neither shows nor counts in +N")]
    static void SnoozedAway()
    {
        var snoozed = P(2);
        snoozed.SnoozedUntil = T0;
        var selection = Select(new[] { P(1), snoozed });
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

    static Notice Of(string session, NoticeKind kind)
    {
        return new Notice { Session = session, Kind = kind };
    }

    static string Connectors(params Notice[] topToBottom)
    {
        return string.Join(" ", topToBottom.Select((notice, place) =>
        {
            var connector = Connector.Of(topToBottom, place);
            return (connector.Above ? "above" : "-") + "/" + (connector.Below ? "below" : "-");
        }));
    }

    [Case("a subagent's connector reaches a card of its own session, never another session's")]
    static void ConnectsWithinTheSession()
    {
        Check.Equal("-/- above/-", Connectors(Of("a", NoticeKind.Done), Of("a", NoticeKind.Subagent)));
        Check.Equal("-/- -/-", Connectors(Of("b", NoticeKind.Done), Of("a", NoticeKind.Subagent)));
        Check.Equal("-/-", Connectors(Of("a", NoticeKind.Subagent)));
        Check.Equal("-/- above/below above/- -/-", Connectors(Of("a", NoticeKind.Permission), Of("a", NoticeKind.Subagent), Of("a", NoticeKind.Subagent), Of("b", NoticeKind.Subagent)));
        Check.Equal("-/- -/-", Connectors(Of("a", NoticeKind.Subagent), Of("a", NoticeKind.Done)));
    }

    [Case("a kind turned off has no sample, which would never leave and would keep the cards over window mode")]
    static void NoSampleOfAHiddenKind()
    {
        var settings = UserSettings.Defaults();
        Func<string> kinds = () => string.Join(",", CardStack.Samples("test|", 1, "ok", Texts.For(Locale.En), settings).Select(sample => sample.Kind));
        Check.Equal("Permission,Question,Done", kinds());
        settings.Subagent.Show = true;
        settings.Question.Show = false;
        Check.Equal("Permission,Done,Subagent", kinds());
    }

    [Case("a finished subagent comes after what waits and after what is done")]
    static void SubagentsLast()
    {
        var selection = Select(new[] { Make(NoticeKind.Subagent, 9), D(1), P(2), D(3), Q(4), Make(NoticeKind.Subagent, 8) }, kind => true);
        Check.Equal("1,2,3,4", string.Join(",", selection.Visible.Select(notice => notice.Order)));
        Check.Equal(2, selection.Hidden);
        Check.Equal(NoticeKind.Done, StackRules.MostUrgent(new[] { Make(NoticeKind.Subagent, 1), D(2) }));
    }

    [Case("the time left shrinks with the count and stands still while paused")]
    static void TimeLeft()
    {
        var expiry = new Expiry(TimeSpan.FromSeconds(10));
        expiry.Start(T0);
        Check.Equal(1.0, expiry.ShareLeft(T0));
        Check.Equal(TimeSpan.FromSeconds(6), expiry.Left(T0.AddSeconds(4)));
        Check.Equal(0.6, expiry.ShareLeft(T0.AddSeconds(4)));
        Check.True(expiry.Counting, "counting");
        expiry.Pause(T0.AddSeconds(5));
        Check.True(!expiry.Counting, "paused");
        Check.Equal(0.5, expiry.ShareLeft(T0.AddMinutes(3)));
        expiry.Resume(T0.AddMinutes(3));
        Check.Equal(0.2, expiry.ShareLeft(T0.AddMinutes(3).AddSeconds(3)));
        Check.Equal(0.0, expiry.ShareLeft(T0.AddMinutes(9)));
    }

    [Case("a card that never expires has no time left to show")]
    static void NoTimeLeftWhenNever()
    {
        var never = new Expiry(null);
        never.Start(T0);
        Check.Null(never.Left(T0.AddDays(3)));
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
