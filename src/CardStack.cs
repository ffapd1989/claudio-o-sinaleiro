using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

public sealed class CardStack
{
    const double Gutter = 18;
    const double Spacing = 10;
    const double MoreLabelRoom = 30;
    const string PreviewPrefix = "preview|";
    const long OrderBelowEveryNotice = -3;

    readonly NoticeState state;
    readonly Func<UserSettings> settings;
    readonly Func<Texts> texts;
    readonly Action<Notice> onClick;
    readonly Dictionary<string, CardWindow> cards = new Dictionary<string, CardWindow>();
    readonly Dictionary<string, Expiry> expiries = new Dictionary<string, Expiry>();
    readonly List<Notice> samples = new List<Notice>();
    readonly MoreLabel more = new MoreLabel();
    bool quiet;
    bool covered;

    public CardStack(NoticeState state, Func<UserSettings> settings, Func<Texts> texts, Action<Notice> onClick)
    {
        this.state = state;
        this.settings = settings;
        this.texts = texts;
        this.onClick = onClick;
        var clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        clock.Tick += (sender, args) => Tick();
        clock.Start();
        SystemParameters.StaticPropertyChanged += (sender, args) => { if (args.PropertyName == "WorkArea") Layout(new HashSet<string>()); };
        SystemEvents.UserPreferenceChanged += (sender, args) => { if (args.Category == UserPreferenceCategory.General && settings().Look.Theme == Theme.Automatic) Application.Current.Dispatcher.BeginInvoke(new Action(Restyle)); };
        SystemEvents.DisplaySettingsChanged += (sender, args) => Application.Current.Dispatcher.BeginInvoke(new Action(() => Layout(new HashSet<string>())));
    }

    public event Action Moved;

    public double WidthInUse { get { return cards.Count == 0 ? 0 : settings().Look.Width + Spacing; } }

    public int Held { get { return state.All.Count; } }

    public bool Quiet
    {
        get { return quiet; }
        set
        {
            if (quiet == value) return;
            quiet = value;
            if (!quiet)
            {
                Sync();
                return;
            }
            foreach (var key in cards.Keys.ToList()) Drop(key);
            more.Hide();
        }
    }

    public bool Covered
    {
        get { return covered; }
        set
        {
            if (covered == value) return;
            covered = value;
            Sync();
        }
    }

    public bool OnScreen(string key)
    {
        return cards.ContainsKey(key);
    }

    public void Sync()
    {
        if (quiet) return;
        var current = settings();
        state.RemoveWhere(notice => !current.Of(notice.Kind).Show);
        var selection = StackRules.Select(state.All.Concat(samples), kind => current.Of(kind).Show, notice => HeightOf(notice, current.Look) + Spacing, SystemParameters.WorkArea.Height - Gutter * 2 - MoreLabelRoom);
        var visible = new HashSet<string>(selection.Visible.Select(notice => notice.Key));
        foreach (var key in cards.Keys.Where(key => !visible.Contains(key)).ToList()) Drop(key);
        var entered = new List<Notice>();
        var fresh = new HashSet<string>();
        foreach (var notice in selection.Visible)
        {
            CardWindow card;
            if (cards.TryGetValue(notice.Key, out card))
            {
                if (card.Notice.Id == notice.Id) continue;
                card.Update(notice);
            }
            else
            {
                card = Create(notice);
                cards[notice.Key] = card;
                fresh.Add(notice.Key);
            }
            var preview = notice.Key.StartsWith(PreviewPrefix, StringComparison.Ordinal);
            if (!preview) entered.Add(notice);
            var expiry = new Expiry(preview ? null : current.Of(notice.Kind).Expiry);
            expiry.Start(DateTime.Now);
            expiries[notice.Key] = expiry;
        }
        var hidden = covered && samples.Count == 0;
        foreach (var held in cards)
        {
            if (hidden) held.Value.Hide();
            else if (!held.Value.IsVisible)
            {
                held.Value.Show();
                fresh.Add(held.Key);
            }
            held.Value.ShowExpiry(expiries[held.Key], DateTime.Now);
        }
        Layout(fresh);
        more.Show(hidden ? 0 : selection.Hidden, current.Look.IsLight());
        PlaceMore();
        if (!hidden) foreach (var key in fresh) cards[key].Enter();
        var urgent = StackRules.MostUrgent(entered);
        if (urgent != null) Sounds.Play(current.Of(urgent.Value).Sound, current.Volume);
    }

    public void Test()
    {
        var now = DateTime.Now;
        var order = now.Ticks;
        var each = Samples("test|", order, texts().SampleAnswer, texts(), settings());
        if (each.Count == 0) return;
        var step = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        timer.Tick += (sender, args) =>
        {
            AddSample(samples, each[step]);
            Sync();
            if (++step == each.Count) timer.Stop();
        };
        timer.Start();
    }

    public void Preview(bool shown)
    {
        samples.RemoveAll(sample => sample.Key.StartsWith(PreviewPrefix, StringComparison.Ordinal));
        if (shown) samples.AddRange(Samples(PreviewPrefix, OrderBelowEveryNotice, texts().SampleLong, texts(), settings()));
        Sync();
    }

    public void Restyle()
    {
        var look = settings().Look;
        foreach (var card in cards.Values)
        {
            card.Restyle(look, look.IsLight());
            card.UpdateLayout();
        }
        Sync();
    }

    public void Forget(Notice notice)
    {
        if (state.RemoveWhere(held => held.Id == notice.Id) > 0) Sync();
    }

    public static void AddSample(List<Notice> samples, Notice sample)
    {
        samples.RemoveAll(earlier => earlier.Key == sample.Key);
        samples.Add(sample);
    }

    public static IList<Notice> Samples(string prefix, long order, string answer, Texts texts, UserSettings settings)
    {
        var details = new[] { new Detail { Code = "git status" }, new Detail { Text = texts.SampleQuestion, Gray = "A · B" }, new Detail { Text = answer }, new Detail { Text = answer, Gray = "Explore" } };
        return new[] { NoticeKind.Permission, NoticeKind.Question, NoticeKind.Done, NoticeKind.Subagent }
            .Select((kind, place) => new Notice { Id = prefix + (order + place), Key = prefix + kind, Session = "test", Kind = kind, Order = order + place, Arrival = DateTime.Now, Title = Texts.Name, Project = "demo", Detail = details[place] })
            .Where(sample => settings.Of(sample.Kind).Show)
            .ToList();
    }

    double HeightOf(Notice notice, Look look)
    {
        CardWindow card;
        return cards.TryGetValue(notice.Key, out card) && card.IsVisible && card.Notice.Id == notice.Id ? card.CardHeight : CardView.HeightOf(notice, texts(), look);
    }

    CardWindow Create(Notice notice)
    {
        var look = settings().Look;
        var card = new CardWindow(notice, texts(), look, look.IsLight());
        card.Clicked += clicked =>
        {
            if (!samples.Contains(clicked.Notice)) onClick(clicked.Notice);
            Remove(clicked.Notice.Key);
        };
        card.Dismissed += dismissed => Remove(dismissed.Notice.Key);
        card.Snoozed += (snoozed, minutes) => Snooze(snoozed.Notice.Key, DateTime.Now.AddMinutes(minutes));
        card.MouseInside += (hovered, inside) =>
        {
            Expiry expiry;
            if (!expiries.TryGetValue(hovered.Notice.Key, out expiry)) return;
            if (inside) expiry.Pause(DateTime.Now);
            else expiry.Resume(DateTime.Now);
            hovered.ShowExpiry(expiry, DateTime.Now);
        };
        card.RanOut += Tick;
        var area = SystemParameters.WorkArea;
        card.Left = area.Right - Gutter - look.Width - CardWindow.Shadow;
        card.Top = area.Bottom;
        return card;
    }

    void Snooze(string key, DateTime until)
    {
        foreach (var sample in samples.Where(sample => sample.Key == key)) sample.SnoozedUntil = until;
        state.Snooze(key, until);
        Sync();
    }

    bool WakeSamples(DateTime now)
    {
        var due = samples.Where(sample => sample.SnoozedUntil <= now).ToList();
        foreach (var sample in due) sample.SnoozedUntil = null;
        return due.Count > 0;
    }

    void Remove(string key)
    {
        if (samples.RemoveAll(sample => sample.Key == key) == 0) state.Remove(key);
        Sync();
    }

    void Drop(string key)
    {
        if (cards[key].IsVisible) cards[key].Leave();
        else cards[key].Close();
        cards.Remove(key);
        expiries.Remove(key);
    }

    void Tick()
    {
        var now = DateTime.Now;
        foreach (var card in cards.Values) card.Refresh(now);
        var expired = expiries.Where(entry => entry.Value.Expired(now)).Select(entry => entry.Key).ToList();
        var woken = state.Wake(now) | WakeSamples(now);
        if (expired.Count == 0 && !woken) return;
        foreach (var key in expired)
            if (samples.RemoveAll(sample => sample.Key == key) == 0) state.Remove(key);
        Sync();
    }

    void Layout(HashSet<string> fresh)
    {
        var area = SystemParameters.WorkArea;
        var left = area.Right - Gutter - settings().Look.Width - CardWindow.Shadow;
        var bottom = area.Bottom - Gutter;
        var column = cards.Values.OrderBy(card => card.Notice.Order).ToList();
        var topToBottom = column.Select(card => card.Notice).ToList();
        for (var place = column.Count - 1; place >= 0; place--)
        {
            var card = column[place];
            card.Connect(Connector.Of(topToBottom, place), Spacing);
            card.UpdateLayout();
            card.MoveTo(left, bottom - card.CardHeight - CardWindow.Shadow, !fresh.Contains(card.Notice.Key));
            bottom -= card.CardHeight + Spacing;
        }
        PlaceMore();
        if (Moved != null) Moved();
    }

    void PlaceMore()
    {
        if (!more.IsVisible) return;
        var area = SystemParameters.WorkArea;
        var bottom = area.Bottom - Gutter - cards.Values.Sum(card => card.CardHeight + Spacing);
        more.UpdateLayout();
        more.Left = area.Right - Gutter - more.ActualWidth;
        more.Top = bottom - more.ActualHeight + 2;
    }

    sealed class MoreLabel : Window
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr handle, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr handle, int index, int value);

        readonly TextBlock count = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold };
        readonly Border pill = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 3, 10, 4) };

        public MoreLabel()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            pill.Child = count;
            Content = pill;
            SourceInitialized += (sender, args) =>
            {
                var handle = new WindowInteropHelper(this).Handle;
                SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000000 | 0x80);
            };
        }

        public void Show(int hidden, bool light)
        {
            if (hidden <= 0)
            {
                Hide();
                return;
            }
            count.Text = "+" + hidden;
            count.Foreground = new SolidColorBrush(Palette.QuietOf(light));
            pill.Background = new SolidColorBrush(Palette.SurfaceOf(light));
            if (!IsVisible) Show();
        }
    }
}
