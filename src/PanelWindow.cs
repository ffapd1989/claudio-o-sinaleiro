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
using System.Windows.Shell;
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
    const double NarrowestPanel = 300;
    const double ShortestPanel = 140;
    const double ResizeEdge = 6;
    const int EnterSizeMove = 0x0231;
    const int ExitSizeMove = 0x0232;
    const string OpenAsWindowSymbol = "\uE718";
    const string BackToPanelSymbol = "\uE77A";
    static readonly FontFamily Symbols = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    const int NoZOrder = 0x0004;
    const int NoActivate = 0x0010;
    const string SearchSymbol = "\uE721";
    const string MinimizeSymbol = "\uE921";
    const string MaximizeSymbol = "\uE922";
    const string RestoreSymbol = "\uE923";
    const string CloseSymbol = "\uE8BB";
    const double TitleBarHeight = 32;
    const double BeyondTheScreenWhenMaximized = 8;
    const int CornerPreference = 33;
    const int RoundCorners = 2;
    const string TitleBarButton =
        "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
        "<Setter Property='Width' Value='46'/><Setter Property='Background' Value='Transparent'/><Setter Property='Foreground' Value='{0}'/>" +
        "<Setter Property='FontFamily' Value='Segoe Fluent Icons, Segoe MDL2 Assets'/><Setter Property='FontSize' Value='10'/><Setter Property='IsTabStop' Value='False'/>" +
        "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Background='{{TemplateBinding Background}}'>" +
        "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate></Setter.Value></Setter>" +
        "<Style.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Background' Value='{1}'/><Setter Property='Foreground' Value='{2}'/></Trigger></Style.Triggers></Style>";
    static readonly Color CloseHover = Color.FromRgb(0xC4, 0x2B, 0x1C);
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
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

    readonly Func<DateTime, IList<SessionRow>> sessions;
    readonly Func<DateTime, TimeSpan> waited;
    readonly NoticeHistory history;
    readonly Texts texts;
    readonly Look look;
    readonly PanelLayout layout;
    readonly Func<double> widthBesideCards;
    readonly Action<Notice> onNotice;
    readonly Action<SessionRow> onSession;
    readonly WindowPlace place;
    readonly PinnedPanel pinned;
    readonly Action placeChanged;
    readonly Action toggleMode;
    readonly PanelColors colors;
    readonly DockPanel bar = new DockPanel { Background = Brushes.Transparent };
    readonly StackPanel list = new StackPanel();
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
    bool freed;
    bool filling;
    string sessionsShown;
    int historyShown = -1;

    public PanelWindow(Func<DateTime, IList<SessionRow>> sessions, Func<DateTime, TimeSpan> waited, NoticeHistory history, Texts texts, Look look, PanelLayout layout, bool onHistory, Func<double> widthBesideCards, Action<Notice> onNotice, Action<SessionRow> onSession, WindowPlace place, PinnedPanel pinned, Action placeChanged, Action toggleMode)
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
        this.place = place;
        this.pinned = pinned;
        this.placeChanged = placeChanged;
        this.toggleMode = toggleMode;
        colors = new PanelColors(look.IsLight());
        if (pinned == null)
        {
            Title = texts.SessionsTitle;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            MinWidth = NarrowestPanel;
            MinHeight = ShortestPanel;
            freed = HasPlace();
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), ResizeBorderThickness = new Thickness(ResizeEdge), UseAeroCaptionButtons = false });
            SourceInitialized += (sender, args) =>
            {
                Restore();
                HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(FollowTheUser);
            };
        }
        else
        {
            Title = Texts.Name;
            Background = colors.Back;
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
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = TitleBarHeight, GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), ResizeBorderThickness = new Thickness(ResizeEdge), UseAeroCaptionButtons = false });
            SourceInitialized += (sender, args) =>
            {
                var round = RoundCorners;
                DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, CornerPreference, ref round, sizeof(int));
            };
            SourceInitialized += (sender, args) => Restore();
            LocationChanged += (sender, args) => Remember();
            SizeChanged += (sender, args) => Remember();
            StateChanged += (sender, args) => Remember();
        }
        FontFamily = look.TextFont;
        Foreground = colors.Ink;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(SettingsTheme.Styles));
        Paint();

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
        var symbol = new TextBlock { Text = SearchSymbol, FontFamily = Symbols, FontSize = 13, Foreground = colors.Quiet, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 8, 0) };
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

        LayOut();
        list.Children.Add(sessionList);
        list.Children.Add(historyPart);
        var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), XamlReader.Parse(ThinScrollBar));
        var layers = new DockPanel();
        RenderOptions.SetClearTypeHint(layers, ClearTypeHint.Enabled);
        layers.Children.Add(bar);
        layers.Children.Add(scroll);
        var frame = new Border
        {
            CornerRadius = new CornerRadius(pinned == null ? 16 : 0),
            BorderThickness = new Thickness(pinned == null ? 1 : 0),
            Background = colors.Back,
            BorderBrush = colors.Edge,
            Padding = new Thickness(Inset, pinned == null ? Inset : 4, Inset - ScrollBarRoom, Inset - 4),
            Child = layers,
        };
        if (pinned == null) Content = frame;
        else
        {
            var whole = new DockPanel();
            var titleBar = TitleBar(whole);
            DockPanel.SetDock(titleBar, Dock.Top);
            whole.Children.Add(titleBar);
            whole.Children.Add(frame);
            Content = whole;
        }
        MouseLeftButtonDown += (sender, args) =>
        {
            if (pinned != null || (args.OriginalSource != bar && args.OriginalSource != frame)) return;
            if (args.ClickCount == 1) DragMove();
            else if (args.OriginalSource == bar) BackToTheCorner();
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
        var mode = new Button { Content = pinned == null ? OpenAsWindowSymbol : BackToPanelSymbol, FontFamily = Symbols, FontSize = 13, Padding = new Thickness(7, 4, 7, 4), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = pinned == null ? texts.OpenInWindowMode : texts.LeaveWindowMode };
        AutomationProperties.SetName(mode, (string)mode.ToolTip);
        mode.Click += (sender, args) => toggleMode();
        DockPanel.SetDock(mode, Dock.Right);
        bar.Children.Add(mode);
        if (pinned != null)
        {
            var onTop = new CheckBox { Content = texts.AlwaysOnTop, IsChecked = pinned.OnTop, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            onTop.Click += (sender, args) =>
            {
                pinned.OnTop = Topmost = onTop.IsChecked == true;
                placeChanged();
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

    public void GivePlaceTo(WindowPlace target)
    {
        Measure(target);
    }

    public void Place()
    {
        if (pinned != null || freed) return;
        var area = SystemParameters.WorkArea;
        MaxHeight = area.Height * ShareOfTheScreen;
        Left = area.Right - Gutter - widthBesideCards() - ActualWidth;
        Top = area.Bottom - Gutter - ActualHeight;
    }

    FrameworkElement TitleBar(FrameworkElement whole)
    {
        var strip = new DockPanel { Height = TitleBarHeight };
        Func<string, string, bool, Action, Button> button = (symbol, name, closes, clicked) =>
        {
            var hover = closes ? CloseHover : ((SolidColorBrush)colors.Edge).Color;
            var style = string.Format(TitleBarButton, ((SolidColorBrush)colors.Ink).Color, hover, closes ? Colors.White : ((SolidColorBrush)colors.Ink).Color);
            var made = new Button { Content = symbol, ToolTip = name, Style = (Style)XamlReader.Parse(style) };
            AutomationProperties.SetName(made, name);
            WindowChrome.SetIsHitTestVisibleInChrome(made, true);
            made.Click += (sender, args) => clicked();
            DockPanel.SetDock(made, Dock.Right);
            strip.Children.Add(made);
            return made;
        };
        button(CloseSymbol, texts.WindowClose, true, () => SystemCommands.CloseWindow(this));
        var size = button(MaximizeSymbol, texts.WindowMaximize, false, () =>
        {
            if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
            else SystemCommands.MaximizeWindow(this);
        });
        button(MinimizeSymbol, texts.WindowMinimize, false, () => SystemCommands.MinimizeWindow(this));
        StateChanged += (sender, args) =>
        {
            var maximized = WindowState == WindowState.Maximized;
            size.Content = maximized ? RestoreSymbol : MaximizeSymbol;
            size.ToolTip = maximized ? texts.WindowRestore : texts.WindowMaximize;
            AutomationProperties.SetName(size, (string)size.ToolTip);
            whole.Margin = new Thickness(maximized ? BeyondTheScreenWhenMaximized : 0);
        };
        var picture = new Image { Source = SettingsWindow.LargestIcon(), Width = 16, Height = 16, Margin = new Thickness(Inset, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
        strip.Children.Add(picture);
        strip.Children.Add(new TextBlock { Text = Texts.Name, FontSize = 12.5, Foreground = colors.Quiet, VerticalAlignment = VerticalAlignment.Center });
        return strip;
    }

    void Paint()
    {
        SettingsTheme.Paint(this, colors.Light, false);
        Resources[SettingsTheme.Accent] = colors.Accent;
        Resources[SettingsTheme.AccentInk] = colors.AccentInk;
    }

    void Restore()
    {
        Paint();
        restored = true;
        var state = pinned == null ? WindowState.Normal : pinned.State;
        if (HasPlace())
        {
            var handle = new WindowInteropHelper(this).Handle;
            var saved = new[] { place.Left, place.Top, place.Width, place.Height };
            const int onceToReachTheMonitorAndOnceInItsScale = 2;
            for (var time = 0; time < onceToReachTheMonitorAndOnceInItsScale; time++) SetWindowPos(handle, IntPtr.Zero, saved[0], saved[1], saved[2], saved[3], NoZOrder | NoActivate);
        }
        WindowState = state;
    }

    bool HasPlace()
    {
        var saved = new ScreenRect { Left = place.Left, Top = place.Top, Right = place.Left + place.Width, Bottom = place.Top + place.Height };
        return place.Width > 0 && place.Height > 0 && MonitorFromRect(ref saved, 0) != IntPtr.Zero;
    }

    void LayOut()
    {
        list.Width = pinned != null || freed ? double.NaN : look.Width + ScrollBarRoom;
        if (pinned != null) return;
        SizeToContent = freed ? SizeToContent.Manual : SizeToContent.WidthAndHeight;
        if (freed) MaxHeight = double.PositiveInfinity;
    }

    IntPtr FollowTheUser(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == EnterSizeMove && !freed)
        {
            freed = true;
            LayOut();
            ShowCards();
        }
        if (message == ExitSizeMove) Remember();
        return IntPtr.Zero;
    }

    void BackToTheCorner()
    {
        freed = false;
        place.Width = 0;
        place.Height = 0;
        LayOut();
        ShowCards();
        Place();
        placeChanged();
    }

    void Measure(WindowPlace target)
    {
        var handle = new WindowInteropHelper(this).Handle;
        ScreenRect at;
        if (IsIconic(handle) || IsZoomed(handle) || !GetWindowRect(handle, out at)) return;
        target.Left = at.Left;
        target.Top = at.Top;
        target.Width = at.Right - at.Left;
        target.Height = at.Bottom - at.Top;
    }

    void Remember()
    {
        if (!restored || closing) return;
        Measure(place);
        if (pinned != null) pinned.State = WindowState;
        placeChanged();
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
            if (pinned != null || freed) card.Width = double.NaN;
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
