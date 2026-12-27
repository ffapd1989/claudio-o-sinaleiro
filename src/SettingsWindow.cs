using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

public sealed class SettingsWindow : Window
{
    public const int SectionCount = 5;
    public const int AboutSection = 4;
    public const int ConnectionSection = 2;
    public const int LookSection = 1;
    const double ChoiceWidth = 220;
    const double ValueWidth = 84;
    const double ValueGap = 12;
    const double SliderWidth = 164;
    const double NavigationWidth = 216;
    static readonly TimeSpan SliderRest = TimeSpan.FromMilliseconds(400);
    internal static readonly FontFamily TextFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
    internal static readonly FontFamily TitleFont = new FontFamily("Segoe UI Variable Display, Segoe UI");
    static readonly FontFamily SymbolFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    static readonly string[] SectionSymbols = { "\uEA8F", "\uE790", "\uE71B", "\uE713", "\uE946" };
    internal static readonly Color PermissionColor = Color.FromRgb(0xFA, 0xCC, 0x15);
    static readonly Color QuestionColor = Color.FromRgb(0xF9, 0x73, 0x16);
    internal static readonly Color DoneColor = Color.FromRgb(0x22, 0xC5, 0x5E);
    internal static readonly Color FailureColor = Color.FromRgb(0xEF, 0x44, 0x44);

    readonly UserSettings settings;
    readonly string path;
    readonly Func<Texts> texts;
    readonly Action changed;
    readonly Action<bool> preview;
    readonly DispatcherTimer saveWhenSliderRests = new DispatcherTimer { Interval = SliderRest };
    readonly Func<Connection> connection;
    readonly Action<Action<string>> test;
    readonly string standaloneExe;
    readonly Updater updater;
    readonly InstalledUpdate installed;
    readonly Action uninstall;
    readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    readonly List<ConnectionPanel> connectionPanels = new List<ConnectionPanel>();
    readonly TitleBar titleBar;
    int section;
    bool volumeMoved;
    string updateState;
    TextBlock updateText;
    Button updateButton;
    TextBlock checkText;
    Button checkButton;

    public SettingsWindow(UserSettings settings, string path, Func<Texts> texts, Action changed, Action<bool> preview, Func<Connection> connection, Action<Action<string>> test, string standaloneExe, Updater updater, InstalledUpdate installed, Action uninstall)
    {
        this.settings = settings;
        this.path = path;
        this.texts = texts;
        this.changed = changed;
        this.preview = preview;
        this.connection = connection;
        this.test = test;
        this.standaloneExe = standaloneExe;
        this.updater = updater;
        this.installed = installed;
        this.uninstall = uninstall;
        Title = Texts.Name;
        Width = 820;
        Height = Math.Min(620, SystemParameters.WorkArea.Height - 48);
        MinWidth = 640;
        MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = TextFont;
        FontSize = 14;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        UseLayoutRounding = true;
        using (var stream = TrayIcon.OpenIcon()) Icon = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        SettingsTheme.Apply(this);
        titleBar = new TitleBar(this);
        Build();
        clock.Tick += (sender, args) =>
        {
            foreach (var panel in connectionPanels) panel.Refresh();
            ShowUpdate();
        };
        clock.Start();
        saveWhenSliderRests.Tick += (sender, args) =>
        {
            SaveSlider();
            if (volumeMoved) PlayFirstSound();
            volumeMoved = false;
        };
        Closed += (sender, args) =>
        {
            clock.Stop();
            if (saveWhenSliderRests.IsEnabled) SaveSlider();
            preview(false);
        };
    }

    public void Build()
    {
        var current = texts();
        connectionPanels.Clear();
        var names = new[] { current.SectionNotices, current.SectionLook, current.SectionConnection, current.SectionGeneral, current.SectionAbout };
        var bodies = new[] { Notices(current), LookSettings(current), Connection(current), General(current), About(current) };
        ShowUpdate();

        var title = new TextBlock { FontFamily = TitleFont, FontSize = 26, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 18) };
        var body = new ContentControl { Focusable = false };
        var page = new StackPanel { Margin = new Thickness(28, 22, 28, 28) };
        page.Children.Add(title);
        page.Children.Add(body);
        var scroll = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

        var navigation = new ListBox { Margin = new Thickness(10, 18, 6, 10) };
        navigation.SetResourceReference(StyleProperty, SettingsTheme.Navigation);
        AutomationProperties.SetName(navigation, Texts.Name);
        for (var index = 0; index < names.Length; index++)
        {
            var label = new StackPanel { Orientation = Orientation.Horizontal };
            label.Children.Add(new TextBlock { Text = SectionSymbols[index], FontFamily = SymbolFont, FontSize = 16, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 14, 0) });
            label.Children.Add(new TextBlock { Text = names[index], VerticalAlignment = VerticalAlignment.Center });
            var item = new ListBoxItem { Content = label };
            AutomationProperties.SetName(item, names[index]);
            navigation.Items.Add(item);
        }
        navigation.SelectionChanged += (sender, args) =>
        {
            if (navigation.SelectedIndex < 0) return;
            section = navigation.SelectedIndex;
            title.Text = names[section];
            body.Content = bodies[section];
            scroll.ScrollToTop();
            preview(section == LookSection);
        };
        navigation.SelectedIndex = section;

        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(NavigationWidth) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(scroll, 1);
        layout.Children.Add(navigation);
        layout.Children.Add(scroll);
        Content = titleBar.Over(layout, current);
    }

    public void ShowSection(int index)
    {
        section = index;
        Build();
    }

    FrameworkElement Notices(Texts current)
    {
        var kinds = new Grid { Margin = new Thickness(16, 12, 16, 14) };
        kinds.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var column = 1; column < 5; column++) kinds.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (var row = 0; row < 5; row++) kinds.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Place(kinds, Header(current.ColumnShow), 0, 1);
        Place(kinds, Header(current.ColumnSound), 0, 2);
        Place(kinds, Header(current.ColumnExpiry), 0, 4);
        AddKind(kinds, 1, NoticeKind.Permission, current.RowPermission, PermissionColor, current);
        AddKind(kinds, 2, NoticeKind.Question, current.RowQuestion, QuestionColor, current);
        AddKind(kinds, 3, NoticeKind.Done, current.RowDone, DoneColor, current);
        AddKind(kinds, 4, NoticeKind.Subagent, current.RowSubagent, Palette.Accent(NoticeKind.Subagent), current);
        var volume = SliderFor(0, UserSettings.LoudestVolume, UserSettings.VolumeStep, settings.Volume, value => { settings.Volume = value; volumeMoved = true; }, value => value + "%");
        return Card(kinds, Row(current.Volume, volume));
    }

    FrameworkElement LookSettings(Texts current)
    {
        var look = settings.Look;
        var glow = new CheckBox { IsChecked = look.Glow };
        glow.Click += (sender, args) => { look.Glow = glow.IsChecked == true; Save(); };
        var panel = new StackPanel();
        panel.Children.Add(Card(
            Row(current.Theme, Choices(current.ThemeNames, (int)look.Theme, index => look.Theme = (Theme)index)),
            Row(current.Highlight, Choices(current.HighlightNames, (int)look.Highlight, index => look.Highlight = (Highlight)index)),
            Row(current.Glow, glow),
            Row(current.Icon, Choices(current.IconNames, (int)look.Icon, index => look.Icon = (IconSize)index)),
            Row(current.Font, Choices(Look.Fonts, Array.IndexOf(Look.Fonts, look.Font), index => look.Font = Look.Fonts[index])),
            Row(current.TextSize, SliderFor(Look.NormalText, Look.LargestText, Look.TextStep, look.TextPercent, value => look.TextPercent = value, value => value + "%")),
            Row(current.Lines, Choices(Enumerable.Range(1, Look.MostLines).Select(lines => lines.ToString()).ToList(), look.Lines - 1, index => look.Lines = index + 1)),
            Row(current.Width, SliderFor(Look.NarrowestWidth, Look.WidestWidth, Look.WidthStep, look.Width, value => look.Width = value, value => value + " px")),
            Row(current.MinimumHeight, SliderFor(Look.AutomaticHeight, Look.TallestMinimum, Look.HeightStep, look.MinimumHeight, value => look.MinimumHeight = value, value => value == Look.AutomaticHeight ? current.HeightAutomatic : value + " px"))));
        panel.Children.Add(Quiet(new TextBlock { Text = current.LookNote, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 12, 0, 0) }));
        var pinned = settings.Pinned;
        var ownText = new CheckBox { IsChecked = pinned.OwnText };
        ownText.Click += (sender, args) =>
        {
            pinned.OwnText = ownText.IsChecked == true;
            if (pinned.OwnText) pinned.TextPercent = look.TextPercent;
            Save();
            Dispatcher.BeginInvoke(new Action(Build));
        };
        var pinnedRows = new List<FrameworkElement> { Row(current.CustomizePinned, ownText) };
        if (pinned.OwnText)
        {
            var historyToo = new CheckBox { IsChecked = pinned.HistoryToo };
            historyToo.Click += (sender, args) => { pinned.HistoryToo = historyToo.IsChecked == true; Save(); };
            pinnedRows.Add(Row(current.PinnedTextSize, SliderFor(Look.NormalText, Look.LargestText, Look.TextStep, pinned.TextPercent, value => pinned.TextPercent = value, value => value + "%")));
            pinnedRows.Add(Row(current.PinnedHistoryToo, historyToo));
        }
        var pinnedCard = Card(pinnedRows.ToArray());
        pinnedCard.Margin = new Thickness(0, 20, 0, 0);
        panel.Children.Add(pinnedCard);
        return panel;
    }

    FrameworkElement Connection(Texts current)
    {
        var status = new ConnectionPanel(texts, connection);
        connectionPanels.Add(status);
        status.Margin = new Thickness(16, 14, 16, 16);
        var testing = TestBlock(current, test);
        testing.Margin = new Thickness(16, 12, 16, 14);
        var panel = new StackPanel();
        panel.Children.Add(Card(status));
        var apart = Card(testing);
        apart.Margin = new Thickness(0, 12, 0, 0);
        panel.Children.Add(apart);
        return panel;
    }

    internal static FrameworkElement TestBlock(Texts current, Action<Action<string>> test)
    {
        var result = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
        var button = new Button { Content = current.TestButton, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0) };
        AutomationProperties.SetLiveSetting(result, AutomationLiveSetting.Polite);
        button.Click += (sender, args) =>
        {
            button.IsEnabled = false;
            test(error =>
            {
                button.IsEnabled = true;
                result.Text = error ?? current.TestArrived;
                result.Visibility = Visibility.Visible;
            });
        };
        var block = new StackPanel();
        block.Children.Add(new TextBlock { Text = current.TestHint, TextWrapping = TextWrapping.Wrap });
        block.Children.Add(button);
        block.Children.Add(result);
        return block;
    }

    FrameworkElement General(Texts current)
    {
        var languages = new[] { current.LanguageAutomatic }.Concat(Texts.LanguageNames).ToList();
        var language = new ComboBox { ItemsSource = languages, SelectedIndex = settings.Language.HasValue ? (int)settings.Language.Value + 1 : 0, Width = ChoiceWidth };
        language.SelectionChanged += (sender, args) =>
        {
            settings.Language = language.SelectedIndex == 0 ? (Locale?)null : (Locale)(language.SelectedIndex - 1);
            Save();
            Dispatcher.BeginInvoke(new Action(Build));
        };
        var pinned = new CheckBox { IsChecked = settings.Pinned.On };
        pinned.Click += (sender, args) =>
        {
            settings.Pinned.On = pinned.IsChecked == true;
            settings.Pinned.Closed = false;
            Save();
        };
        var rows = new List<FrameworkElement> { Row(current.Language, language), Row(current.PanelLayout, Choices(current.PanelLayoutNames, (int)settings.Panel, index => settings.Panel = (PanelLayout)index)), Row(current.PinnedPanelRow, pinned), Row(current.IconClick, Choices(new[] { current.SessionsTitle, current.MenuHistory }, settings.IconOpensHistory ? 1 : 0, index => settings.IconOpensHistory = index == 1)) };
        if (standaloneExe != null)
        {
            var autostart = new CheckBox { IsChecked = Autostart.IsOn(standaloneExe) };
            autostart.Click += (sender, args) =>
            {
                Autostart.Set(standaloneExe, autostart.IsChecked == true);
                autostart.IsChecked = Autostart.IsOn(standaloneExe);
            };
            rows.Add(Row(current.StartWithWindows, autostart));
        }
        var taskbar = new Button { Content = current.TaskbarSettings };
        taskbar.Click += (sender, args) => Process.Start(Texts.TaskbarPage);
        rows.Add(Row(current.KeepIcon, taskbar));
        var remove = new Button { Content = current.Uninstall, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(16, 12, 16, 12) };
        remove.SetResourceReference(ForegroundProperty, SettingsTheme.Danger);
        remove.Click += (sender, args) => Uninstall();
        var panel = new StackPanel();
        panel.Children.Add(Card(rows.ToArray()));
        var apart = Card(remove);
        apart.Margin = new Thickness(0, 28, 0, 0);
        panel.Children.Add(apart);
        return panel;
    }

    FrameworkElement About(Texts current)
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        var image = new Image { Source = LargestIcon(), Width = 64, Height = 64, Margin = new Thickness(0, 0, 0, 8) };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        panel.Children.Add(image);
        panel.Children.Add(Centered(new TextBlock { Text = Texts.Name, FontFamily = TitleFont, FontSize = 22, FontWeight = FontWeights.SemiBold }));
        panel.Children.Add(Centered(Quiet(new TextBlock { Text = current.AnswersTo, Margin = new Thickness(0, 2, 0, 0) })));
        panel.Children.Add(Centered(Quiet(new TextBlock { Text = string.Format(current.Version, Versions.Build()), Margin = new Thickness(0, 2, 0, 0) })));
        checkText = Quiet(new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 420, Margin = new Thickness(0, 10, 0, 0) });
        AutomationProperties.SetLiveSetting(checkText, AutomationLiveSetting.Polite);
        checkButton = new Button { Content = current.CheckForUpdates, Margin = new Thickness(0, 8, 0, 0) };
        checkButton.Click += (sender, args) =>
        {
            if (installed != null) installed.Check(DateTime.Now);
            else updater.Check(ShowUpdate);
            ShowUpdate();
        };
        if (standaloneExe == null) panel.Children.Add(Centered(Quiet(new TextBlock { Text = current.UpdatesByItself, Margin = new Thickness(0, 10, 0, 0) })));
        panel.Children.Add(Centered(checkText));
        panel.Children.Add(Centered(checkButton));
        updateText = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 420, Margin = new Thickness(0, 10, 0, 0) };
        updateButton = new Button { Content = current.UpdateNow, Margin = new Thickness(0, 8, 0, 0) };
        updateButton.SetResourceReference(StyleProperty, SettingsTheme.AccentButton);
        updateButton.Click += (sender, args) =>
        {
            updateState = texts().UpdateDownloading;
            ShowUpdate();
            updater.Install(error =>
            {
                updateState = error == null ? texts().UpdateReady : string.Format(texts().UpdateFailed, error);
                ShowUpdate();
            });
        };
        panel.Children.Add(Centered(updateText));
        panel.Children.Add(Centered(updateButton));
        panel.Children.Add(Centered(new TextBlock { Text = current.AboutPhrase, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = 420, Margin = new Thickness(0, 14, 0, 0) }));
        panel.Children.Add(Centered(new TextBlock(Link(Texts.Repository, Texts.Repository.Substring("https://".Length))) { Margin = new Thickness(0, 12, 0, 0) }));
        var author = new TextBlock { Margin = new Thickness(0, 14, 0, 18) };
        author.Inlines.Add(new Run(string.Format(current.MadeBy, Texts.Author) + " · "));
        author.Inlines.Add(Link("https://" + Texts.AuthorSite, Texts.AuthorSite));
        panel.Children.Add(Centered(author));
        panel.Children.Add(Centered(Skyline.Drawing(current.MadeIn)));
        return panel;
    }

    internal static Border Card(params FrameworkElement[] rows)
    {
        var stack = new StackPanel();
        foreach (var row in rows)
        {
            if (stack.Children.Count > 0)
            {
                var divider = new Border { Height = 1 };
                divider.SetResourceReference(Border.BackgroundProperty, SettingsTheme.Divider);
                stack.Children.Add(divider);
            }
            stack.Children.Add(row);
        }
        var card = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Child = stack, SnapsToDevicePixels = true };
        card.SetResourceReference(Border.BackgroundProperty, SettingsTheme.Card);
        card.SetResourceReference(Border.BorderBrushProperty, SettingsTheme.CardBorder);
        return card;
    }

    static FrameworkElement Row(string name, FrameworkElement control)
    {
        var label = new TextBlock { Text = name, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        var holder = control as Panel;
        var named = holder == null ? control : holder.Children.OfType<Slider>().First();
        AutomationProperties.SetLabeledBy(named, label);
        AutomationProperties.SetName(named, name);
        control.VerticalAlignment = VerticalAlignment.Center;
        var row = new Grid { Margin = new Thickness(16, 8, 16, 8), MinHeight = 34 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(control, 1);
        row.Children.Add(label);
        row.Children.Add(control);
        return row;
    }

    internal static TextBlock Quiet(TextBlock text)
    {
        text.SetResourceReference(TextBlock.ForegroundProperty, SettingsTheme.QuietInk);
        return text;
    }

    ComboBox Choices(IList<string> names, int selected, Action<int> choose)
    {
        var list = new ComboBox { ItemsSource = names, SelectedIndex = selected, Width = ChoiceWidth };
        list.SelectionChanged += (sender, args) =>
        {
            choose(list.SelectedIndex);
            Save();
        };
        return list;
    }

    FrameworkElement SliderFor(int least, int most, int step, int value, Action<int> choose, Func<int, string> describe)
    {
        var slider = new Slider { Minimum = least, Maximum = most, TickFrequency = step, SmallChange = step, LargeChange = step * 2, IsSnapToTickEnabled = true, Value = value, Width = SliderWidth, Margin = new Thickness(ValueGap, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var shown = Quiet(new TextBlock { Text = describe(value), VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right, Width = ValueWidth });
        slider.ValueChanged += (sender, args) =>
        {
            var chosen = (int)Math.Round(args.NewValue);
            choose(chosen);
            shown.Text = describe(chosen);
            changed();
            saveWhenSliderRests.Stop();
            saveWhenSliderRests.Start();
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(shown);
        row.Children.Add(slider);
        return row;
    }

    void SaveSlider()
    {
        saveWhenSliderRests.Stop();
        settings.Save(path);
    }

    void PlayFirstSound()
    {
        var kinds = new[] { settings.Permission, settings.Question, settings.Done };
        Sounds.Play(kinds.Select(kind => kind.Sound).FirstOrDefault(sound => sound != Sound.None), settings.Volume);
    }

    void Uninstall()
    {
        var current = texts();
        if (MessageBox.Show(this, current.UninstallConfirm, Texts.Name, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            ClaudeHooks.RemoveFile(ClaudeHooks.SettingsPath());
        }
        catch (FormatException)
        {
            MessageBox.Show(this, current.HooksUnreadable, Texts.Name);
        }
        catch (System.IO.IOException error)
        {
            MessageBox.Show(this, string.Format(current.HooksFailed, error.Message), Texts.Name);
        }
        catch (UnauthorizedAccessException error)
        {
            MessageBox.Show(this, string.Format(current.HooksFailed, error.Message), Texts.Name);
        }
        uninstall();
    }

    void ShowUpdate()
    {
        if (updateText == null) return;
        var current = texts();
        var found = updater != null && updater.Available != null;
        updateText.Visibility = Shown(found);
        updateButton.Visibility = Shown(found && updateState == null);
        if (found) updateText.Text = updateState ?? string.Format(current.UpdateAvailable, updater.Available);
        var asks = updater != null && !found;
        checkButton.Visibility = Shown(asks || installed != null);
        checkButton.IsEnabled = installed != null ? !installed.Checking(DateTime.Now) : asks && !updater.Checking;
        checkText.Text = installed != null ? installed.Status(current, DateTime.Now) : !asks ? "" : updater.Checking ? current.UpdateChecking : updater.CheckFailed ? string.Format(current.UpdateCheckFailed, updater.CheckError ?? current.UpdateUnexpected) : updater.Checked == null ? "" : string.Format(current.UpToDate, Age.Since(updater.Checked.Value, DateTime.Now, current));
        checkText.Visibility = Shown(checkText.Text.Length > 0);
    }

    static Visibility Shown(bool visible)
    {
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    static FrameworkElement Centered(FrameworkElement element)
    {
        element.HorizontalAlignment = HorizontalAlignment.Center;
        return element;
    }

    static Hyperlink Link(string address, string text)
    {
        var link = new Hyperlink(new Run(text)) { NavigateUri = new Uri(address) };
        link.RequestNavigate += (sender, args) => Process.Start(args.Uri.AbsoluteUri);
        return link;
    }

    internal static BitmapSource LargestIcon()
    {
        using (var stream = TrayIcon.OpenIcon())
        {
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            return decoder.Frames.OrderByDescending(frame => frame.PixelWidth).First();
        }
    }

    void AddKind(Grid grid, int row, NoticeKind kind, string name, Color accent, Texts current)
    {
        var kindSettings = settings.Of(kind);
        var label = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = new SolidColorBrush(accent), Margin = new Thickness(0, 0, 10, 0) });
        label.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold });
        Place(grid, label, row, 0);

        var show = new CheckBox { IsChecked = kindSettings.Show, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(show, name + ", " + current.ColumnShow);
        show.Click += (sender, args) => { kindSettings.Show = show.IsChecked == true; Save(); };
        Place(grid, show, row, 1);

        var sounds = Enum.GetValues(typeof(Sound)).Cast<Sound>().ToList();
        var sound = new ComboBox { ItemsSource = sounds.Select(item => current.SoundNames[(int)item]).ToList(), SelectedIndex = sounds.IndexOf(kindSettings.Sound), Width = 132 };
        AutomationProperties.SetName(sound, name + ", " + current.ColumnSound);
        sound.SelectionChanged += (sender, args) =>
        {
            kindSettings.Sound = sounds[sound.SelectedIndex];
            Sounds.Play(kindSettings.Sound, settings.Volume);
            Save();
        };
        Place(grid, sound, row, 2);

        var play = new Button { Content = current.Play };
        AutomationProperties.SetName(play, name + ", " + current.Play);
        play.Click += (sender, args) => Sounds.Play(kindSettings.Sound, settings.Volume);
        Place(grid, play, row, 3);

        var options = UserSettings.ExpiryOptions.ToList();
        var expiry = new ComboBox { ItemsSource = options.Select(option => ExpiryName(option, current)).ToList(), SelectedIndex = options.IndexOf(kindSettings.Expiry), Width = 112 };
        AutomationProperties.SetName(expiry, name + ", " + current.ColumnExpiry);
        expiry.SelectionChanged += (sender, args) =>
        {
            kindSettings.Expiry = options[expiry.SelectedIndex];
            Save();
        };
        Place(grid, expiry, row, 4);
    }

    static string ExpiryName(TimeSpan? option, Texts current)
    {
        if (option == null) return current.Never;
        return option.Value.TotalSeconds < 60 ? option.Value.TotalSeconds + " s" : option.Value.TotalMinutes + " min";
    }

    void Save()
    {
        settings.Save(path);
        changed();
    }

    static TextBlock Header(string text)
    {
        return Quiet(new TextBlock { Text = text, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Center });
    }

    static void Place(Grid grid, UIElement element, int row, int column)
    {
        var framed = element as FrameworkElement;
        if (framed != null) framed.Margin = new Thickness(column == 0 ? 0 : 10, row == 0 ? 0 : 8, framed.Margin.Right, 0);
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }
}
