using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public sealed class PanelWindow : Window
{
    const double Gutter = 18;
    const double Inset = 12;
    const double ScrollBarRoom = 8;
    const double ShareOfTheScreen = 0.7;
    const double PinnedWidth = 440;
    const double PinnedHeight = 640;
    const double NarrowestPinned = 320;
    const double ShortestPinned = 220;
    const int NoZOrder = 0x0004;
    const int NoActivate = 0x0010;
    const string SearchSymbol = "\uE721";
    const string ThinScrollBar =
        "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>" +
        "<Setter Property='Width' Value='6'/><Setter Property='MinWidth' Value='6'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>" +
        "<Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'>" +
        "<Border CornerRadius='3' Background='#80808894'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track>" +
        "</ControlTemplate></Setter.Value></Setter></Style>";

    [StructLayout(LayoutKind.Sequential)]
    struct ScreenRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle, out ScreenRect place);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr handle, IntPtr after, int left, int top, int width, int height, int flags);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref ScreenRect place, int fallback);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr handle);

    readonly Func<DateTime, IList<SessionRow>> sessions;
    readonly Func<DateTime, TimeSpan> waited;
    readonly NoticeHistory history;
    readonly Texts texts;
    readonly Look look;
    readonly PanelLayout layout;
    readonly Func<double> widthBesideCards;
    readonly Action<Notice> onNotice;
    readonly Action<SessionRow> onSession;
    readonly PinnedPanel pinned;
    readonly Action pinnedChanged;
    readonly PanelColors colors;
    readonly DockPanel bar = new DockPanel();
    readonly StackPanel sessionList = new StackPanel { Margin = new Thickness(0, 0, ScrollBarRoom, 0) };
    readonly StackPanel historyPart = new StackPanel { Margin = new Thickness(0, 0, ScrollBarRoom, 0) };
    readonly StackPanel filters = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
    readonly StackPanel cards = new StackPanel();
    readonly TextBox search = new TextBox { FontSize = 12.5 };
    readonly ComboBox projects = new ComboBox { FontSize = 12.5, MinWidth = 150, Margin = new Thickness(0, 0, 8, 0) };
    readonly CheckBox[] kinds;
    readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    bool onHistory;
    bool closing;
    bool restored;
    bool filling;
    string sessionsShown;
    int historyShown = -1;

    public PanelWindow(Func<DateTime, IList<SessionRow>> sessions, Func<DateTime, TimeSpan> waited, NoticeHistory history, Texts texts, Look look, PanelLayout layout, bool onHistory, Func<double> widthBesideCards, Action<Notice> onNotice, Action<SessionRow> onSession, PinnedPanel pinned, Action pinnedChanged)
    {
        this.sessions = sessions;
        this.waited = waited;
        this.history = history;
        this.texts = texts;
        this.look = look;
        this.layout = layout;
        this.onHistory = onHistory;
        this.widthBesideCards = widthBesideCards;
        this.onNotice = onNotice;
        this.onSession = onSession;
        this.pinned = pinned;
        this.pinnedChanged = pinnedChanged;
        colors = new PanelColors(look.IsLight());
        var surface = new SolidColorBrush(colors.Light ? Color.FromRgb(0xE9, 0xEC, 0xF1) : Color.FromRgb(0x1D, 0x21, 0x28));
        if (pinned == null)
        {
            Title = texts.SessionsTitle;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
        }
        else
        {
            Title = Texts.Name;
            Background = surface;
            Topmost = pinned.OnTop;
            ShowActivated = false;
            MinWidth = NarrowestPinned;
            MinHeight = ShortestPinned;
            if (!HasPlace())
            {
                Width = PinnedWidth;
                Height = PinnedHeight;
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            using (var stream = TrayIcon.OpenIcon()) Icon = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            SourceInitialized += (sender, args) => Restore();
            LocationChanged += (sender, args) => Remember();
            SizeChanged += (sender, args) => Remember();
            StateChanged += (sender, args) => Remember();
        }
        FontFamily = look.TextFont;
        Foreground = colors.Ink;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(SettingsTheme.Styles));
        SettingsTheme.Paint(this, colors.Light, false);

        AutomationProperties.SetName(search, texts.SearchHistory);
        search.TextChanged += (sender, args) => ShowCards();
        AutomationProperties.SetName(projects, texts.AllProjects);
        projects.SelectionChanged += (sender, args) => { if (!filling) ShowCards(); };
        kinds = new[] { texts.RowPermission, texts.RowQuestion, texts.RowDone }.Select(name => new CheckBox { Content = name, IsChecked = true, FontSize = 12.5, Margin = new Thickness(0, 0, 14, 0) }).ToArray();
        foreach (var kind in kinds) kind.Click += (sender, args) => ShowCards();
        var clear = new Button { Content = texts.ClearHistory, FontSize = 12.5 };
        clear.Click += (sender, args) =>
        {
            history.Clear();
            Refresh();
        };
        var looking = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var symbol = new TextBlock { Text = SearchSymbol, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 13, Foreground = colors.Quiet, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 8, 0) };
        looking.Children.Add(symbol);
        looking.Children.Add(search);
        var kindRow = new WrapPanel { Margin = new Thickness(4, 0, 0, 8) };
        foreach (var kind in kinds) kindRow.Children.Add(kind);
        var lastRow = new DockPanel { Margin = new Thickness(4, 0, 0, 0) };
        DockPanel.SetDock(clear, Dock.Right);
        lastRow.Children.Add(clear);
        lastRow.Children.Add(new Border { HorizontalAlignment = HorizontalAlignment.Left, Child = projects });
        filters.Children.Add(looking);
        filters.Children.Add(kindRow);
        filters.Children.Add(lastRow);
        historyPart.Children.Add(filters);
        historyPart.Children.Add(cards);

        var list = new StackPanel();
        if (pinned == null) list.Width = look.Width + ScrollBarRoom;
        list.Children.Add(sessionList);
        list.Children.Add(historyPart);
        var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), XamlReader.Parse(ThinScrollBar));
        var layers = new DockPanel();
        RenderOptions.SetClearTypeHint(layers, ClearTypeHint.Enabled);
        layers.Children.Add(bar);
        layers.Children.Add(scroll);
        Content = new Border
        {
            CornerRadius = new CornerRadius(pinned == null ? 16 : 0),
            BorderThickness = new Thickness(pinned == null ? 1 : 0),
            Background = surface,
            BorderBrush = new SolidColorBrush(colors.Light ? Color.FromRgb(0xCB, 0xD0, 0xD8) : Color.FromRgb(0x36, 0x3C, 0x46)),
            Padding = new Thickness(Inset, Inset, Inset - ScrollBarRoom, Inset - 4),
            Child = layers,
        };

        Show(onHistory);
        clock.Tick += (sender, args) => Refresh();
        clock.Start();
        SizeChanged += (sender, args) => Place();
        Closing += (sender, args) => closing = true;
        Closed += (sender, args) => clock.Stop();
        Deactivated += (sender, args) => Dismiss();
        PreviewKeyDown += (sender, args) => { if (args.Key == Key.Escape) Dismiss(); };
        Place();
    }

    public bool OnHistory { get { return onHistory; } }

    public void Show(bool history)
    {
        onHistory = history;
        var together = layout == PanelLayout.Together;
        DockPanel.SetDock(bar, together ? Dock.Top : Dock.Bottom);
        bar.Margin = together ? new Thickness(4, 0, ScrollBarRoom, 10) : new Thickness(4, 8, ScrollBarRoom, 4);
        bar.Children.Clear();
        if (pinned == null)
        {
            var close = new TextBlock { Text = "×", FontSize = 18, Foreground = colors.Quiet, Background = Brushes.Transparent, Padding = new Thickness(8, 0, 4, 2), Cursor = Cursors.Hand };
            close.MouseLeftButtonUp += (sender, args) => Dismiss();
            DockPanel.SetDock(close, Dock.Right);
            bar.Children.Add(close);
        }
        else
        {
            var onTop = new CheckBox { Content = texts.AlwaysOnTop, IsChecked = pinned.OnTop, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            onTop.Click += (sender, args) =>
            {
                pinned.OnTop = Topmost = onTop.IsChecked == true;
                pinnedChanged();
            };
            DockPanel.SetDock(onTop, Dock.Right);
            bar.Children.Add(onTop);
        }
        var names = new StackPanel { Orientation = Orientation.Horizontal };
        names.Children.Add(Tab(texts.SessionsTitle, together || !onHistory, !together, false));
        if (!together) names.Children.Add(Tab(texts.MenuHistory, onHistory, true, true));
        bar.Children.Add(names);
        sessionList.Visibility = together || !onHistory ? Visibility.Visible : Visibility.Collapsed;
        historyPart.Visibility = together || onHistory ? Visibility.Visible : Visibility.Collapsed;
        sessionsShown = null;
        historyShown = -1;
        Refresh();
    }

    public void Place()
    {
        if (pinned != null) return;
        var area = SystemParameters.WorkArea;
        MaxHeight = area.Height * ShareOfTheScreen;
        Left = area.Right - Gutter - widthBesideCards() - ActualWidth;
        Top = area.Bottom - Gutter - ActualHeight;
    }

    void Restore()
    {
        SettingsTheme.Paint(this, colors.Light, false);
        restored = true;
        var state = pinned.State;
        if (HasPlace())
        {
            var handle = new WindowInteropHelper(this).Handle;
            var saved = new[] { pinned.Left, pinned.Top, pinned.Width, pinned.Height };
            const int onceToReachTheMonitorAndOnceInItsScale = 2;
            for (var time = 0; time < onceToReachTheMonitorAndOnceInItsScale; time++) SetWindowPos(handle, IntPtr.Zero, saved[0], saved[1], saved[2], saved[3], NoZOrder | NoActivate);
        }
        WindowState = state;
    }

    bool HasPlace()
    {
        var place = new ScreenRect { Left = pinned.Left, Top = pinned.Top, Right = pinned.Left + pinned.Width, Bottom = pinned.Top + pinned.Height };
        return pinned.Width > 0 && pinned.Height > 0 && MonitorFromRect(ref place, 0) != IntPtr.Zero;
    }

    void Remember()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (!restored || closing) return;
        ScreenRect place;
        if (!IsIconic(handle) && !IsZoomed(handle) && GetWindowRect(handle, out place))
        {
            pinned.Left = place.Left;
            pinned.Top = place.Top;
            pinned.Width = place.Right - place.Left;
            pinned.Height = place.Bottom - place.Top;
        }
        pinned.State = WindowState;
        pinnedChanged();
    }

    FrameworkElement Tab(string name, bool chosen, bool underlined, bool leadsToHistory)
    {
        var word = new TextBlock { Text = name, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = chosen ? colors.Ink : colors.Quiet };
        var tab = new Border { BorderBrush = chosen && underlined ? colors.Accent : Brushes.Transparent, BorderThickness = new Thickness(0, 0, 0, 2), Padding = new Thickness(0, 0, 0, 3), Margin = new Thickness(0, 0, 18, 0), Background = Brushes.Transparent, Child = word };
        if (!underlined) return tab;
        tab.Cursor = Cursors.Hand;
        tab.MouseLeftButtonUp += (sender, args) => Show(leadsToHistory);
        return tab;
    }

    void Refresh()
    {
        var now = DateTime.Now;
        if (sessionList.Visibility == Visibility.Visible)
        {
            var rows = sessions(now);
            var scale = (pinned == null ? look.TextPercent : pinned.TextPercentFor(look)) / (double)Look.NormalText;
            var shown = SessionsPanel.Shown(rows, texts, now) + "\n" + SessionsPanel.Lasted(waited(now)) + "\n" + scale;
            if (shown != sessionsShown)
            {
                sessionsShown = shown;
                sessionList.Children.Clear();
                var next = Sessions.Next(rows);
                if (next != null)
                {
                    var go = new Button { Content = texts.GoToNext, FontSize = 12.5 * scale, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) };
                    go.SetResourceReference(StyleProperty, SettingsTheme.AccentButton);
                    go.Click += (sender, args) => Open(next);
                    sessionList.Children.Add(go);
                }
                foreach (var element in SessionsPanel.List(layout, rows, texts, now, colors, Open, pinned != null, scale)) sessionList.Children.Add(element);
                if (rows.Count == 0) sessionList.Children.Add(Note(texts.SessionsEmpty, scale));
                sessionList.Children.Add(new TextBlock { Text = string.Format(texts.TimeWaited, SessionsPanel.Lasted(waited(now))), FontSize = 12 * scale, Foreground = colors.Quiet, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 6, 4, 6) });
                if (layout == PanelLayout.Together) sessionList.Children.Add(new TextBlock { Text = texts.MenuHistory, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 10, 0, 10) });
            }
        }
        if (historyPart.Visibility == Visibility.Visible && historyShown != history.Changes)
        {
            filling = true;
            var chosen = projects.SelectedIndex > 0 ? (string)projects.SelectedItem : null;
            var names = new[] { texts.AllProjects }.Concat(history.Projects()).ToList();
            projects.ItemsSource = names;
            projects.SelectedIndex = Math.Max(0, chosen == null ? 0 : names.IndexOf(chosen));
            filling = false;
            filters.Visibility = history.NewestFirst.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            ShowCards();
        }
    }

    void ShowCards()
    {
        historyShown = history.Changes;
        var wanted = Enum.GetValues(typeof(NoticeKind)).Cast<NoticeKind>().Where(kind => kinds[(int)kind].IsChecked == true).ToList();
        var matching = history.Filtered(wanted, projects.SelectedIndex > 0 ? (string)projects.SelectedItem : null, search.Text);
        cards.Children.Clear();
        var cardLook = pinned == null ? look : pinned.HistoryLook(look);
        foreach (var notice in matching)
        {
            var clicked = notice;
            var card = new CardView(notice, texts, cardLook, colors.Light, false) { Margin = new Thickness(0, 0, 0, 8) };
            if (pinned != null) card.Width = double.NaN;
            if (notice.FromVsCode)
                card.Clicked += () =>
                {
                    onNotice(clicked);
                    Dismiss();
                };
            cards.Children.Add(card);
        }
        if (matching.Count == 0) cards.Children.Add(Note(history.NewestFirst.Count == 0 ? texts.HistoryEmpty : texts.HistoryNoMatch, 1));
    }

    TextBlock Note(string text, double scale)
    {
        return new TextBlock { Text = text, FontSize = 13 * scale, Foreground = colors.Quiet, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 4, 4, 12) };
    }

    void Open(SessionRow row)
    {
        onSession(row);
        Dismiss();
    }

    void Dismiss()
    {
        if (pinned == null && !closing) Close();
    }
}
