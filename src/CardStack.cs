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

    readonly NoticeState state;
    readonly Func<UserSettings> settings;
    readonly Func<Texts> texts;
    readonly Action<Notice> onClick;
    readonly Dictionary<string, CardWindow> cards = new Dictionary<string, CardWindow>();
    readonly Dictionary<string, Expiry> expiries = new Dictionary<string, Expiry>();
    readonly List<Notice> samples = new List<Notice>();
    readonly MoreLabel more = new MoreLabel();
    bool quiet;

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
        SystemEvents.DisplaySettingsChanged += (sender, args) => Application.Current.Dispatcher.BeginInvoke(new Action(() => Layout(new HashSet<string>())));
    }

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

    public bool OnScreen(string key)
    {
        return cards.ContainsKey(key);
    }

    public void Sync()
    {
        if (quiet) return;
        var current = settings();
        state.RemoveWhere(notice => !current.Of(notice.Kind).Show);
        var selection = StackRules.Select(state.All.Concat(samples), kind => current.Of(kind).Show);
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
            entered.Add(notice);
            var expiry = new Expiry(current.Of(notice.Kind).Expiry);
            expiry.Start(DateTime.Now);
            expiries[notice.Key] = expiry;
        }
        Layout(fresh);
        more.Show(selection.Hidden);
        PlaceMore();
        foreach (var key in fresh) cards[key].Enter();
        var urgent = StackRules.MostUrgent(entered);
        if (urgent != null) Sounds.Play(current.Of(urgent.Value).Sound);
    }

    public void Test()
    {
        var now = DateTime.Now;
        var order = now.Ticks;
        var permission = Sample(NoticeKind.Permission, order, now, new Detail { Code = "git status" });
        var question = Sample(NoticeKind.Question, order + 1, now, new Detail { Text = texts().SampleQuestion, Gray = "A · B" });
        var done = Sample(NoticeKind.Done, order + 2, now, new Detail { Text = texts().SampleAnswer });
        var step = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        timer.Tick += (sender, args) =>
        {
            AddSample(samples, new[] { permission, question, done }[step]);
            Sync();
            if (++step == 3) timer.Stop();
        };
        timer.Start();
    }

    public static void AddSample(List<Notice> samples, Notice sample)
    {
        samples.RemoveAll(earlier => earlier.Key == sample.Key);
        samples.Add(sample);
    }

    Notice Sample(NoticeKind kind, long order, DateTime now, Detail detail)
    {
        return new Notice { Id = "test:" + order, Key = "test|" + kind, Session = "test", Kind = kind, Order = order, Arrival = now, Title = Texts.Name, Project = "demo", Detail = detail };
    }

    CardWindow Create(Notice notice)
    {
        var card = new CardWindow(notice, texts());
        card.Clicked += clicked =>
        {
            if (!samples.Contains(clicked.Notice)) onClick(clicked.Notice);
            Remove(clicked.Notice.Key);
        };
        card.Dismissed += dismissed => Remove(dismissed.Notice.Key);
        card.MouseInside += (hovered, inside) =>
        {
            Expiry expiry;
            if (!expiries.TryGetValue(hovered.Notice.Key, out expiry)) return;
            if (inside) expiry.Pause(DateTime.Now);
            else expiry.Resume(DateTime.Now);
        };
        var area = SystemParameters.WorkArea;
        card.Left = area.Right - Gutter - CardWindow.CardWidth - CardWindow.Shadow;
        card.Top = area.Bottom;
        card.Show();
        return card;
    }

    void Remove(string key)
    {
        if (samples.RemoveAll(sample => sample.Key == key) == 0) state.Remove(key);
        Sync();
    }

    void Drop(string key)
    {
        cards[key].Leave(null);
        cards.Remove(key);
        expiries.Remove(key);
    }

    void Tick()
    {
        var now = DateTime.Now;
        foreach (var card in cards.Values) card.Refresh(now);
        var expired = expiries.Where(entry => entry.Value.Expired(now)).Select(entry => entry.Key).ToList();
        if (expired.Count == 0) return;
        foreach (var key in expired)
            if (samples.RemoveAll(sample => sample.Key == key) == 0) state.Remove(key);
        Sync();
    }

    void Layout(HashSet<string> fresh)
    {
        var area = SystemParameters.WorkArea;
        var left = area.Right - Gutter - CardWindow.CardWidth - CardWindow.Shadow;
        var bottom = area.Bottom - Gutter;
        foreach (var card in cards.Values.OrderByDescending(card => card.Notice.Order))
        {
            card.UpdateLayout();
            card.MoveTo(left, bottom - card.CardHeight - CardWindow.Shadow, !fresh.Contains(card.Notice.Key));
            bottom -= card.CardHeight + Spacing;
        }
        PlaceMore();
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

        readonly TextBlock count = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80)) };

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
            Content = new Border { CornerRadius = new CornerRadius(9), Background = new SolidColorBrush(Color.FromArgb(0xF5, 0x0F, 0x12, 0x16)), Padding = new Thickness(10, 3, 10, 4), Child = count };
            SourceInitialized += (sender, args) =>
            {
                var handle = new WindowInteropHelper(this).Handle;
                SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000000 | 0x80);
            };
        }

        public void Show(int hidden)
        {
            if (hidden <= 0)
            {
                Hide();
                return;
            }
            count.Text = "+" + hidden;
            if (!IsVisible) Show();
        }
    }
}
